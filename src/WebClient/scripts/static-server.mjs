import { createReadStream, existsSync, statSync } from 'node:fs';
import { extname, join, normalize, sep } from 'node:path';
import { CSP_MANIFEST_FILE } from './csp-runtime.mjs';

export const contentTypes = {
  '.css': 'text/css; charset=utf-8',
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.svg': 'image/svg+xml',
  '.webp': 'image/webp',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.woff': 'font/woff',
  '.woff2': 'font/woff2',
};

const noopTelemetry = {
  startHttpRequestSpan: () => undefined,
  recordHttpRequest: () => undefined,
  recordHttpError: () => undefined,
};

const allowedMethods = new Set(['GET', 'HEAD']);

export const resolveStaticPath = (root, urlPath) => {
  const decoded = decodeURIComponent(urlPath.split('?')[0] ?? '/');
  if (decoded.includes('\0')) throw new URIError('Null byte in request path.');
  const safe = normalize(decoded).replace(/^(\.\.[/\\])+/, '');
  const requested = join(root, safe);
  if (requested !== root && !requested.startsWith(`${root}${sep}`)) return join(root, 'index.html');
  if (existsSync(requested) && statSync(requested).isDirectory()) return join(requested, 'index.html');
  // Unknown paths stay unknown (the handler answers 404) instead of masquerading as the home page.
  return requested;
};

/**
 * @typedef {object} StaticHandlerOptions
 * @property {string} root Absolute path of the Astro build output.
 * @property {Record<string, string>} securityHeaders Headers added to every response.
 * @property {{ startHttpRequestSpan: Function, recordHttpRequest: Function, recordHttpError: Function }} [telemetry]
 * @property {(path: string) => import('node:stream').Readable} [openFile]
 */

/**
 * Static file handler used by the preview server. `openFile` is injectable so tests can prove
 * that a read failure after the status line was sent destroys the response instead of trying to
 * write a second set of headers.
 * @param {StaticHandlerOptions} options
 * @returns {(request: import('node:http').IncomingMessage, response: import('node:http').ServerResponse) => void}
 */
export const createStaticHandler = ({ root, securityHeaders, telemetry = noopTelemetry, openFile = createReadStream }) => {
  const cspManifestPath = join(root, CSP_MANIFEST_FILE);

  return (request, response) => {
    const startTime = process.hrtime.bigint();
    const span = telemetry.startHttpRequestSpan(request);
    const method = (request.method ?? 'GET').toUpperCase();
    const isHead = method === 'HEAD';
    let finalized = false;
    const finalize = (record) => {
      if (finalized) return;
      finalized = true;
      record();
    };
    const sendText = (status, body, extraHeaders = {}) => {
      response.writeHead(status, { ...securityHeaders, ...extraHeaders, 'Content-Type': 'text/plain; charset=utf-8' });
      response.end(isHead ? undefined : body);
    };
    const fail = (error, status = 500, body = 'internal server error') => {
      finalize(() => telemetry.recordHttpError(request, error, span));
      if (response.headersSent) {
        response.destroy(error);
        return;
      }
      sendText(status, body);
    };

    response.on('finish', () => finalize(() => telemetry.recordHttpRequest(request, response, startTime, span)));
    response.on('error', (error) => finalize(() => telemetry.recordHttpError(request, error, span)));
    response.on('close', () => finalize(() => {
      if (response.writableFinished) {
        telemetry.recordHttpRequest(request, response, startTime, span);
        return;
      }

      telemetry.recordHttpError(request, new Error('response closed before finish'), span);
    }));

    try {
      if (!allowedMethods.has(method)) {
        sendText(405, 'method not allowed', { Allow: 'GET, HEAD' });
        return;
      }

      const pathname = (request.url ?? '/').split('?')[0] || '/';
      if (pathname === '/healthz') {
        sendText(200, 'ok');
        return;
      }

      let filePath;
      try {
        filePath = resolveStaticPath(root, request.url ?? '/');
      } catch (error) {
        if (error instanceof URIError) {
          fail(error, 400, 'bad request');
          return;
        }
        throw error;
      }
      if (filePath === cspManifestPath || !existsSync(filePath) || statSync(filePath).isDirectory()) {
        sendText(404, 'not found');
        return;
      }

      const extension = extname(filePath);
      response.writeHead(200, {
        ...securityHeaders,
        'Content-Type': contentTypes[extension] ?? 'application/octet-stream',
        // Only Astro's content-hashed bundles are immutable; HTML, the CSP manifest and public files
        // keep their names across releases and must revalidate.
        'Cache-Control': filePath.startsWith(`${root}${sep}_astro${sep}`) ? 'public, max-age=31536000, immutable' : 'no-cache',
      });
      if (isHead) {
        response.end();
        return;
      }
      openFile(filePath)
        .on('error', (error) => fail(error))
        .pipe(response);
    } catch (error) {
      fail(error);
    }
  };
};
