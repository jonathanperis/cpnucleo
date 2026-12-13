# Bugbot review rules

Report real bugs, security issues and regressions. Skip style nitpicks
and preference-only suggestions.

## Generated and vendored files

Do not comment on these paths; they are generated, vendored or lockfiles:

- `**/dist/**`
- `**/out/**`
- `**/.astro/**`
- `**/bin/**`
- `**/obj/**`
- `**/*.min.js`
- `**/bun.lock`
- `**/bun.lockb`
- `**/package-lock.json`
- `**/*.snap`

## Path-specific rules

### `**/*.cs`

Follow .NET 10 and repository architecture rules: check soft-delete and
`RelationshipIntegrity` assumptions, `ResourceAccess` enforcement,
`Send.*EnvelopeAsync` error responses, parameterized SQL, cancellation
propagation, `IDisposable`/`IAsyncDisposable`, and nullable annotations.

### `**/*.astro`

Ensure pages stay static `.astro` templates with zero client UI framework
dependencies, render API/dynamic data safely (escaping JSON-LD `<` as
`\u003c`), and preserve keyboard accessibility, semantic landmarks, and
focus management.

### `**/*.ts`, `**/*.mjs`

Check native DOM rendering (`textContent`/`replaceChildren` instead of
HTML interpolation), `AbortController` cancellation on async fetches,
session/token handling, CSP origin constraints, and explicit error paths.

### `**/*.sh`

Require `set -Eeuo pipefail`, quote variable expansions, guard missing
directories/secrets before executing commands, protect secret-bearing
files with `umask 077` / `0600` cleanup, and avoid unquoted option splitting.

### `**/*.py`

Check path traversal/URL validation, regex anchoring, deterministic output,
bare `except` clauses, and mutable default arguments.

### `.github/workflows/**/*.yml`

Flag any user-controlled input interpolated directly in `run:` blocks
(workflow injection risk); prefer `env:` + quoting. Require immutable
digest/commit pins for third-party actions and images, explicit
permissions, `timeout-minutes`, and concurrency guards.
