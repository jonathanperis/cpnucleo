import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { createServer, request as httpRequest, type Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { Readable } from 'node:stream';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { createStaticHandler, resolveStaticPath } from './static-server.mjs';

type StaticHandlerOptions = Parameters<typeof createStaticHandler>[0];

const securityHeaders = { 'Content-Security-Policy': "default-src 'self'", 'X-Frame-Options': 'DENY' };
let server: Server | undefined;
let root = '';

const start = async (options: Omit<Partial<StaticHandlerOptions>, 'root' | 'securityHeaders'> = {}) => {
  root = mkdtempSync(join(tmpdir(), 'cpnucleo-static-'));
  writeFileSync(join(root, 'index.html'), '<!doctype html><title>home</title>');
  writeFileSync(join(root, 'app.js'), 'console.log(1)');
  writeFileSync(join(root, 'csp-manifest.json'), '{"connectSrc":[]}');
  mkdirSync(join(root, '_astro'));
  writeFileSync(join(root, '_astro', 'bundle.abc123.js'), 'console.log(2)');
  server = createServer(createStaticHandler({ root, securityHeaders, ...options }));
  await new Promise<void>(resolve => server!.listen(0, '127.0.0.1', resolve));
  return `http://127.0.0.1:${(server.address() as AddressInfo).port}`;
};

const request = (url: string, method = 'GET') => new Promise<{ status?: number; headers: Record<string, unknown>; body: string }>((resolve, reject) => {
  const req = httpRequest(url, { method }, response => {
    let body = '';
    response.setEncoding('utf8');
    response.on('data', chunk => { body += chunk; });
    response.on('end', () => resolve({ status: response.statusCode, headers: response.headers, body }));
    response.on('error', reject);
    response.on('aborted', () => reject(new Error('aborted')));
  });
  req.on('error', reject);
  req.end();
});

afterEach(async () => {
  await new Promise<void>(resolve => (server ? server.close(() => resolve()) : resolve()));
  server = undefined;
  if (root) rmSync(root, { recursive: true, force: true });
});

describe('preview static handler', () => {
  it('serves files and the health endpoint with the security headers', async () => {
    const base = await start();
    const health = await request(`${base}/healthz`);
    expect(health).toMatchObject({ status: 200, body: 'ok' });
    expect(health.headers['content-security-policy']).toBe("default-src 'self'");
    expect(await request(`${base}/healthz?probe=1`)).toMatchObject({ status: 200, body: 'ok' });
    // Only content-hashed Astro bundles are immutable; stable names must revalidate.
    const bundle = await request(`${base}/_astro/bundle.abc123.js`);
    expect(bundle.status).toBe(200);
    expect(bundle.headers['cache-control']).toContain('immutable');
    const publicFile = await request(`${base}/app.js`);
    expect(publicFile.status).toBe(200);
    expect(publicFile.headers['cache-control']).toBe('no-cache');
    expect((await request(`${base}/`)).body).toContain('home');
    // Unknown routes are 404s, not the home page served with 200.
    expect((await request(`${base}/projects/`)).status).toBe(404);
  });

  it('destroys the response instead of rewriting headers when the file stream fails mid-response', async () => {
    const recordHttpError = vi.fn();
    const failingStream = () => new Readable({ read() { this.destroy(new Error('disk read failed')); } });
    const base = await start({
      openFile: failingStream,
      telemetry: { startHttpRequestSpan: () => undefined, recordHttpRequest: () => undefined, recordHttpError },
    });
    const uncaught = vi.fn();
    process.on('uncaughtException', uncaught);
    try {
      await expect(request(`${base}/app.js`)).rejects.toThrow();
    } finally {
      process.off('uncaughtException', uncaught);
    }
    expect(uncaught).not.toHaveBeenCalled();
    expect(recordHttpError).toHaveBeenCalledWith(expect.anything(), expect.objectContaining({ message: 'disk read failed' }), undefined);
    // The server keeps serving after the failure.
    expect((await request(`${base}/healthz`)).status).toBe(200);
  });

  it('rejects malformed escapes, null bytes, non-GET/HEAD methods, and hides csp-manifest.json', async () => {
    const base = await start();
    expect((await request(`${base}/%E0%A4%A`)).status).toBe(400);
    expect((await request(`${base}/%00`)).status).toBe(400);
    expect((await request(`${base}/index.html%00.js`)).status).toBe(400);
    expect((await request(`${base}/csp-manifest.json`)).status).toBe(404);
    expect(await request(`${base}/app.js`, 'HEAD')).toMatchObject({ status: 200, body: '' });
    const post = await request(`${base}/app.js`, 'POST');
    expect(post.status).toBe(405);
    expect(post.headers.allow).toBe('GET, HEAD');
    expect(resolveStaticPath(root, '/../../etc/passwd').startsWith(root)).toBe(true);
    expect((await request(`${base}/..%2F..%2Fetc%2Fpasswd`)).status).toBe(404);
  });
});
