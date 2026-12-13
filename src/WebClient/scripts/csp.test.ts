import { createHash } from 'node:crypto';
import { mkdtempSync, readFileSync, rmSync, mkdirSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  CSP_MANIFEST_FILE,
  buildContentSecurityPolicy,
  buildCspManifest,
  buildSecurityHeaders,
  DEFAULT_IDENTITY_API_BASE_URL,
  connectSourcesFromEnv,
  extractInlineScripts,
  formActionsFromEnv,
  hashInlineScript,
  listHtmlFiles,
  readCspManifest,
  validateCspManifest,
  writeCspManifest,
} from './csp.mjs';

const temporaryDirectories: string[] = [];
const temporaryDirectory = () => {
  const directory = mkdtempSync(join(tmpdir(), 'cpnucleo-csp-'));
  temporaryDirectories.push(directory);
  return directory;
};
afterEach(() => { for (const directory of temporaryDirectories.splice(0)) rmSync(directory, { recursive: true, force: true }); });

const directive = (policy: string, name: string) => policy.split('; ').find(part => part.startsWith(`${name} `)) ?? '';

describe('CSP manifest generation', () => {
  it('derives connect-src from the build-time service URLs for the lab and production', () => {
    expect(connectSourcesFromEnv({})).toEqual(['http://localhost:5100', 'http://localhost:5200']);
    expect(connectSourcesFromEnv({
      PUBLIC_WEBAPI_BASE_URL: 'https://api-cpnucleo.jonathanperis.dev/api',
      PUBLIC_IDENTITY_API_BASE_URL: 'https://identity-cpnucleo.jonathanperis.dev/api',
    })).toEqual(['https://api-cpnucleo.jonathanperis.dev', 'https://identity-cpnucleo.jonathanperis.dev']);
    expect(connectSourcesFromEnv({ PUBLIC_WEBAPI_BASE_URL: 'https://same.test/api', PUBLIC_IDENTITY_API_BASE_URL: 'https://same.test/identity' }))
      .toEqual(['https://same.test']);
    expect(() => connectSourcesFromEnv({ PUBLIC_WEBAPI_BASE_URL: 'javascript:alert(1)' })).toThrow(/http or https/);
  });

  it('uses the same default service URLs as the browser configuration', async () => {
    const publicEnv = import.meta.env as Record<string, string | undefined>;
    delete publicEnv.PUBLIC_WEBAPI_BASE_URL;
    delete publicEnv.PUBLIC_IDENTITY_API_BASE_URL;
    vi.resetModules();
    const { WEBAPI_BASE_URL, IDENTITY_API_BASE_URL } = await import('~/lib/config');
    expect(connectSourcesFromEnv({})).toEqual([new URL(WEBAPI_BASE_URL).origin, new URL(IDENTITY_API_BASE_URL).origin]);
  });

  it('handles edge-case script tags such as data-src and malformed end tags', () => {
    const inline = "\n  console.log('theme');\n";
    const html = `<head><script>${inline}</script><script type="module" src="/_astro/app.js"></script><script data-src="/not-external.js">run()</script></head>`;
    expect(extractInlineScripts(html)).toEqual([inline, 'run()']);
    // Browsers also end a script at an end tag carrying whitespace or junk before ">".
    expect(extractInlineScripts('<script>a()</script >b<script>c()</script\t\n bar>')).toEqual(['a()', 'c()']);
    expect(hashInlineScript(inline)).toBe(`'sha256-${createHash('sha256').update(inline).digest('base64')}'`);
    const manifest = buildCspManifest({ htmlDocuments: [html, html], env: {} });
    expect(manifest.scriptHashes).toHaveLength(2);
    expect(manifest.scriptHashes).toContain(hashInlineScript('run()'));
  });

  it('writes and reads a manifest for every HTML file in the build output', () => {
    const outDir = temporaryDirectory();
    mkdirSync(join(outDir, 'nested'));
    writeFileSync(join(outDir, 'index.html'), '<script>one()</script>');
    writeFileSync(join(outDir, 'nested', 'index.html'), '<script>two()</script>');
    expect(listHtmlFiles(outDir)).toHaveLength(2);
    const written = writeCspManifest(outDir, { PUBLIC_WEBAPI_BASE_URL: 'http://localhost:5100/api' });
    expect(JSON.parse(readFileSync(join(outDir, CSP_MANIFEST_FILE), 'utf8'))).toEqual(written);
    expect(readCspManifest(outDir)).toEqual(written);
    expect(written.scriptHashes).toEqual([hashInlineScript('one()'), hashInlineScript('two()')].sort());
  });

  it('fails clearly when the build has not produced a manifest', () => {
    expect(() => readCspManifest(temporaryDirectory())).toThrow(/bun run build/);
  });

  it('rejects manifests that would inject extra policy directives', () => {
    expect(() => validateCspManifest({ connectSrc: ["https://ok.test; script-src 'unsafe-inline'"], scriptHashes: [] })).toThrow();
    expect(() => validateCspManifest({ connectSrc: [], scriptHashes: ["'unsafe-inline'"] })).toThrow(/script hash/);
    expect(() => validateCspManifest({ connectSrc: 'https://ok.test', scriptHashes: [] })).toThrow();
  });
});

describe('preview security headers', () => {
  const manifest = { connectSrc: ['http://localhost:5100', 'http://localhost:5200'], scriptHashes: [hashInlineScript('theme()')] };

  it('replaces unsafe-inline scripts with hashes and omits HSTS over plain HTTP by default', () => {
    const headers = buildSecurityHeaders(manifest) as Record<string, string>;
    const policy = headers['Content-Security-Policy'];
    expect(directive(policy, 'script-src')).toBe(`script-src 'self' ${hashInlineScript('theme()')}`);
    expect(directive(policy, 'script-src')).not.toContain('unsafe-inline');
    expect(directive(policy, 'connect-src')).toBe("connect-src 'self' http://localhost:5100 http://localhost:5200");
    expect(policy).toContain("frame-ancestors 'none'");
    expect(policy).toContain("default-src 'self'");
    expect(headers['Strict-Transport-Security']).toBeUndefined();
    expect(headers).toMatchObject({
      'X-Content-Type-Options': 'nosniff',
      'X-Frame-Options': 'DENY',
      'Referrer-Policy': 'strict-origin-when-cross-origin',
    });
    expect(buildSecurityHeaders(manifest, { hsts: true })['Strict-Transport-Security']).toBe('max-age=31536000; includeSubDomains');
  });

  it('keeps production hosts when the build targets production', () => {
    const policy = buildContentSecurityPolicy({ connectSrc: connectSourcesFromEnv({
      PUBLIC_WEBAPI_BASE_URL: 'https://api-cpnucleo.jonathanperis.dev/api',
      PUBLIC_IDENTITY_API_BASE_URL: 'https://identity-cpnucleo.jonathanperis.dev/api',
    }), scriptHashes: [] });
    expect(directive(policy, 'connect-src')).toBe("connect-src 'self' https://api-cpnucleo.jonathanperis.dev https://identity-cpnucleo.jonathanperis.dev");
  });

  it('lets forms post only to this origin and the identity server', () => {
    const env = { PUBLIC_IDENTITY_API_BASE_URL: 'https://identity-cpnucleo.jonathanperis.dev/api' };
    const policy = buildContentSecurityPolicy({ connectSrc: connectSourcesFromEnv(env), formAction: formActionsFromEnv(env), scriptHashes: [] });
    expect(directive(policy, 'form-action')).toBe("form-action 'self' https://identity-cpnucleo.jonathanperis.dev");
    expect(directive(buildContentSecurityPolicy({ connectSrc: [], scriptHashes: [] }), 'form-action')).toBe("form-action 'self'");
    expect(() => validateCspManifest({ connectSrc: [], formAction: ["https://ok.test; script-src *"], scriptHashes: [] })).toThrow(/form-action/);
  });

  it('covers every inline script in the generated Astro pages', () => {
    const outDir = resolve('dist');
    const built = readCspManifest(outDir);
    const inlineHashes = new Set(listHtmlFiles(outDir).flatMap(path => extractInlineScripts(readFileSync(path, 'utf8'))).map(hashInlineScript));
    expect(inlineHashes.size).toBeGreaterThan(0);
    expect(new Set(built.scriptHashes)).toEqual(inlineHashes);
    expect(built.connectSrc.length).toBeGreaterThan(0);
    expect(built.formAction).toEqual([new URL(DEFAULT_IDENTITY_API_BASE_URL).origin]);
  });
});
