#!/usr/bin/env bash
# Starts one service of the disposable lab stack (compose.lab.yaml) and verifies
# it. Shared by the PR build check and the release pipeline (amd64 and arm64) so
# every image is held to the same container checks.
#
# Usage:
#   scripts/ci-container-test.sh <WebApi|IdentityApi|GrpcServer|WebClient> [--prebuilt|--local-prebuilt] [--restore-check]
#
#   --prebuilt        Run already-published images without building (pulls from
#                     registry). Requires CPNUCLEO_*_IMAGE variables.
#   --local-prebuilt  Run locally loaded images without building or pulling.
#   --restore-check   WebApi only: also prove a logical dump restores (lab-restore.sh).
#
# Optional: CPNUCLEO_EXPECTED_ARCH=amd64|arm64 asserts the architecture of every
# pulled application image, so an arm64 job cannot silently test amd64 images.
# Only loopback lab URLs are used; this never touches production.
set -Eeuo pipefail

usage() {
  sed -n '2,17p' "$0" >&2
  exit 2
}

[[ $# -ge 1 ]] || usage
service="$1"
shift

mode=build
pull_policy=always
restore_check=false
for arg in "$@"; do
  case "${arg}" in
    --prebuilt) mode=prebuilt; pull_policy=always ;;
    --local-prebuilt) mode=prebuilt; pull_policy=never ;;
    --restore-check) restore_check=true ;;
    *) usage ;;
  esac
done

case "${service}" in
  WebApi) compose_service=webapi port=5100 route=readyz image_var=CPNUCLEO_WEB_API_IMAGE ;;
  IdentityApi) compose_service=identity port=5200 route=readyz image_var=CPNUCLEO_IDENTITY_API_IMAGE ;;
  GrpcServer) compose_service=grpc port=5301 route=readyz image_var=CPNUCLEO_GRPC_SERVER_IMAGE ;;
  WebClient) compose_service=webclient port=5400 route=healthz image_var=CPNUCLEO_WEB_CLIENT_IMAGE ;;
  *) echo "Unknown service '${service}'." >&2; usage ;;
esac

compose=(docker compose -f compose.lab.yaml --profile full)
if [[ "${mode}" == prebuilt ]]; then
  : "${CPNUCLEO_WEB_API_IMAGE:?--prebuilt requires CPNUCLEO_WEB_API_IMAGE (used by the migrator)}"
  : "${!image_var:?--prebuilt requires ${image_var}}"
  up_args=(--no-build --pull "${pull_policy}")
else
  up_args=(--build)
fi

dump_diagnostics() {
  echo "::group::compose ps and logs" >&2
  "${compose[@]}" ps -a >&2 || true
  "${compose[@]}" logs --no-color --tail=200 >&2 || true
  echo "::endgroup::" >&2
}
trap dump_diagnostics ERR

# Polls instead of sleeping a fixed time: 30 attempts x 5 s covers cold starts.
wait_for_ok() {
  local name="$1" url="$2" status
  for attempt in {1..30}; do
    status=$(curl -sS -o /dev/null -w "%{http_code}" --max-time 10 "${url}") || status=000
    echo "${name} attempt ${attempt}: HTTP ${status}"
    if [[ "${status}" == 200 ]]; then
      echo "${name} passed with HTTP ${status}."
      return 0
    fi
    sleep 5
  done
  echo "${name} did not return HTTP 200 after 30 attempts: ${url}" >&2
  return 1
}

assert_architecture() {
  local image="$1" actual
  [[ -n "${CPNUCLEO_EXPECTED_ARCH:-}" ]] || return 0
  actual=$(docker image inspect --format '{{.Architecture}}' "${image}")
  if [[ "${actual}" != "${CPNUCLEO_EXPECTED_ARCH}" ]]; then
    echo "${image} is ${actual}; expected ${CPNUCLEO_EXPECTED_ARCH}." >&2
    return 1
  fi
  echo "${image} architecture: ${actual}"
}

verify_webclient_routes() {
  local route headers_file body_file status
  headers_file=$(mktemp)
  body_file=$(mktemp)
  trap 'rm -f "${headers_file}" "${body_file}"' RETURN

  for route in "/" "/login/"; do
    status=$(curl -sS -D "${headers_file}" -o "${body_file}" -w "%{http_code}" --max-time 10 "http://localhost:5400${route}")
    if [[ "${status}" != 200 ]]; then
      echo "WebClient ${route} returned HTTP ${status}; expected 200." >&2
      return 1
    fi
    if ! grep -qi '^Content-Security-Policy:' "${headers_file}"; then
      echo "WebClient ${route} is missing Content-Security-Policy header." >&2
      return 1
    fi
    if ! grep -qi '<html' "${body_file}"; then
      echo "WebClient ${route} did not return HTML markup." >&2
      return 1
    fi
    echo "WebClient ${route} passed: HTTP 200 with Content-Security-Policy."
  done
}

verify_grpc_http2() {
  local output http_version http_code
  output=$(curl -sS --http2-prior-knowledge -o /dev/null -w "%{http_version}\t%{http_code}" --max-time 10 \
    -X POST -H "Content-Type: application/grpc" \
    "http://localhost:5300/GrpcServer.Contracts.Commands.Project.ListProjectsCommand/")
  IFS=$'\t' read -r http_version http_code <<< "${output}"
  if [[ "${http_version}" != 2* ]]; then
    echo "GrpcServer port 5300 did not negotiate HTTP/2 (got version '${http_version}', status '${http_code}')." >&2
    return 1
  fi
  if [[ "${http_code}" != 401 && "${http_code}" != 200 ]]; then
    echo "GrpcServer port 5300 returned unexpected HTTP status ${http_code}." >&2
    return 1
  fi
  echo "GrpcServer HTTP/2 probe passed: HTTP/${http_version} status=${http_code}."
}

if [[ "${pull_policy}" == never && "${service}" != WebClient ]]; then
  "${compose[@]}" pull db
fi
"${compose[@]}" up "${up_args[@]}" -d "${compose_service}"
if [[ "${mode}" == prebuilt ]]; then
  assert_architecture "${!image_var}"
  if [[ "${service}" != WebClient ]]; then
    # The API services start only after the WebApi-image migrator succeeds.
    assert_architecture "${CPNUCLEO_WEB_API_IMAGE}"
  fi
fi
wait_for_ok "${service} /${route}" "http://localhost:${port}/${route}"

if [[ "${service}" == WebClient ]]; then
  verify_webclient_routes
elif [[ "${service}" == GrpcServer ]]; then
  verify_grpc_http2
elif [[ "${service}" == WebApi ]]; then
  "${compose[@]}" up "${up_args[@]}" -d identity
  if [[ "${mode}" == prebuilt ]]; then
    assert_architecture "${CPNUCLEO_IDENTITY_API_IMAGE:?--prebuilt WebApi checks also need CPNUCLEO_IDENTITY_API_IMAGE}"
  fi
  "${compose[@]}" run --rm seed
  wait_for_ok "IdentityApi /readyz" "http://localhost:5200/readyz"
  node scripts/smoke-lab.mjs
  if [[ "${restore_check}" == true ]]; then
    bash scripts/lab-restore.sh
  fi
fi

echo "Container checks passed for ${service} (${mode})."
