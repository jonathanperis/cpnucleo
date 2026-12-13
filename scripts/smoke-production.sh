#!/usr/bin/env bash
set -euo pipefail

allow_defaults=false
for arg in "$@"; do
  case "${arg}" in
    --allow-defaults) allow_defaults=true ;;
    *)
      echo "Usage: $0 [--allow-defaults]" >&2
      exit 2
      ;;
  esac
done

workdir="$(mktemp -d)"
trap 'rm -rf "${workdir}"' EXIT

check_url() {
  local name="$1"
  local url="$2"
  local allowed_codes="${3:-200}"
  local follow_redirects="${4:-false}"
  local -a curl_opts=(--connect-timeout 5 --max-time 10 -sS)

  if [[ -z "${url}" ]]; then
    echo "${name} smoke failed: URL is empty" >&2
    return 1
  fi

  if [[ "${follow_redirects}" == true ]]; then
    curl_opts+=(-L --max-redirs 5)
  fi

  for attempt in {1..10}; do
    code="$(curl "${curl_opts[@]}" -o "${workdir}/smoke-body" -w "%{http_code}" "${url}" || true)"
    if [[ ",${allowed_codes}," == *",${code},"* ]]; then
      echo "${name} smoke passed: HTTP ${code}"
      return 0
    fi

    echo "${name} smoke attempt ${attempt} got HTTP ${code}; retrying..."
    sleep 5
  done

  echo "${name} smoke failed for ${url}" >&2
  if [[ -s "${workdir}/smoke-body" ]]; then
    echo "Last response body preview:" >&2
    head -c 500 "${workdir}/smoke-body" >&2 || true
    echo >&2
  fi
  return 1
}

resolve_url() {
  local var_name="$1"
  local fallback="$2"
  local current="${!var_name:-}"

  if [[ -n "${current}" ]]; then
    printf '%s' "${current}"
    return 0
  fi

  if [[ "${allow_defaults}" == true ]]; then
    echo "WARNING: ${var_name} is unset; falling back to default ${fallback}" >&2
    printf '%s' "${fallback}"
    return 0
  fi

  echo "Missing required smoke URL environment variable: ${var_name} (pass --allow-defaults to use default jonathanperis.dev URLs)." >&2
  return 1
}

CPNUCLEO_WEB_URL="$(resolve_url CPNUCLEO_WEB_URL "https://app-cpnucleo.jonathanperis.dev/")"
CPNUCLEO_API_URL="$(resolve_url CPNUCLEO_API_URL "https://api-cpnucleo.jonathanperis.dev")"
CPNUCLEO_IDENTITY_URL="$(resolve_url CPNUCLEO_IDENTITY_URL "https://identity-cpnucleo.jonathanperis.dev")"
CPNUCLEO_GRPC_HEALTH_URL="$(resolve_url CPNUCLEO_GRPC_HEALTH_URL "https://grpc-cpnucleo.jonathanperis.dev/healthz")"

check_url "WebClient" "${CPNUCLEO_WEB_URL:-}" "200" "true"
check_url "WebApi health" "${CPNUCLEO_API_URL%/}/healthz" "200"
check_url "WebApi readiness" "${CPNUCLEO_API_URL%/}/readyz" "200"
check_url "IdentityApi health" "${CPNUCLEO_IDENTITY_URL%/}/healthz" "200"
check_url "IdentityApi readiness" "${CPNUCLEO_IDENTITY_URL%/}/readyz" "200"
check_url "IdentityApi OpenID discovery" "${CPNUCLEO_IDENTITY_URL%/}/.well-known/openid-configuration" "200"
check_url "IdentityApi signing keys" "${CPNUCLEO_IDENTITY_URL%/}/.well-known/openid-configuration/jwks" "200"
check_url "Grpc health" "${CPNUCLEO_GRPC_HEALTH_URL}" "200"

echo "Production smoke tests completed successfully."
