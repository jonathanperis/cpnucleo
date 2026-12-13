import { createHash } from 'node:crypto';
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parse } from 'parse5';
import {
  CSP_MANIFEST_FILE,
  DEFAULT_IDENTITY_API_BASE_URL,
  DEFAULT_WEBAPI_BASE_URL,
  buildContentSecurityPolicy,
  buildSecurityHeaders,
  readCspManifest,
  serviceOrigin,
  validateCspManifest,
} from './csp-runtime.mjs';

// Build-time Content-Security-Policy inputs.
//
// The WebClient is a static Astro build: service URLs are baked into the JavaScript from
// PUBLIC_* values at build time, and Astro may inline small scripts into the HTML. The build
// therefore emits dist/csp-manifest.json with the service origins the bundle will call and the
// SHA-256 hashes of every inline script, and the preview server derives its policy from it.

export {
  CSP_MANIFEST_FILE,
  DEFAULT_IDENTITY_API_BASE_URL,
  DEFAULT_WEBAPI_BASE_URL,
  buildContentSecurityPolicy,
  buildSecurityHeaders,
  readCspManifest,
  serviceOrigin,
  validateCspManifest,
};

export const connectSourcesFromEnv = (env = {}) => [...new Set([
  env.PUBLIC_WEBAPI_BASE_URL || DEFAULT_WEBAPI_BASE_URL,
  env.PUBLIC_IDENTITY_API_BASE_URL || DEFAULT_IDENTITY_API_BASE_URL,
].map(serviceOrigin))];

// The sign-in form posts to the identity server (a browser form post, so its cookie is
// first-party there); no other cross-origin form target is allowed.
export const formActionsFromEnv = (env = {}) => [serviceOrigin(env.PUBLIC_IDENTITY_API_BASE_URL || DEFAULT_IDENTITY_API_BASE_URL)];

const collectInlineScripts = (node, scripts) => {
  if (node.nodeName === 'script') {
    const hasSrc = Array.isArray(node.attrs) && node.attrs.some((attr) => attr.name === 'src');
    if (!hasSrc) {
      const text = (node.childNodes ?? [])
        .filter((child) => child.nodeName === '#text')
        .map((child) => child.value ?? '')
        .join('');
      scripts.push(text);
    }
    return;
  }
  for (const child of node.childNodes ?? []) {
    collectInlineScripts(child, scripts);
  }
};

/** Returns the text of every inline (non-src) script element, parsed via HTML5 rules. */
export const extractInlineScripts = (html) => {
  const scripts = [];
  collectInlineScripts(parse(html), scripts);
  return scripts;
};

export const hashInlineScript = (content) =>
  `'sha256-${createHash('sha256').update(content, 'utf8').digest('base64')}'`;

export const listHtmlFiles = (directory) => readdirSync(directory, { withFileTypes: true, recursive: true })
  .filter((entry) => entry.isFile() && entry.name.endsWith('.html'))
  .map((entry) => join(entry.parentPath, entry.name))
  .sort();

export const buildCspManifest = ({ htmlDocuments, env }) => ({
  connectSrc: connectSourcesFromEnv(env),
  formAction: formActionsFromEnv(env),
  scriptHashes: [...new Set(htmlDocuments.flatMap(extractInlineScripts).map(hashInlineScript))].sort(),
});

export const writeCspManifest = (outDir, env) => {
  const htmlDocuments = listHtmlFiles(outDir).map((path) => readFileSync(path, 'utf8'));
  const manifest = buildCspManifest({ htmlDocuments, env });
  writeFileSync(join(outDir, CSP_MANIFEST_FILE), `${JSON.stringify(manifest, null, 2)}\n`);
  return manifest;
};

/** Astro integration: emits dist/csp-manifest.json after every static build. */
export const cspManifestIntegration = ({ env }) => ({
  name: 'cpnucleo-csp-manifest',
  hooks: {
    'astro:build:done': ({ dir, logger }) => {
      const manifest = writeCspManifest(fileURLToPath(dir), env);
      logger.info(`CSP manifest: connect-src ${manifest.connectSrc.join(' ')}; form-action ${manifest.formAction.join(' ')}; ${manifest.scriptHashes.length} inline script hash(es).`);
    },
  },
});
