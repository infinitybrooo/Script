#!/usr/bin/env bash
set -euo pipefail
[[ "${RUNNER_ENVIRONMENT:-}" == github-hosted && "${RUNNER_OS:-}" == Linux ]]
df -h "$RUNNER_TEMP"
# These preinstalled toolchains are unused by this ephemeral MAUI and emulator job.
sudo rm -rf -- /usr/share/swift /opt/ghc /opt/hostedtoolcache/CodeQL
df -h "$RUNNER_TEMP"
