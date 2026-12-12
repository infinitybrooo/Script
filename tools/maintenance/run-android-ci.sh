#!/usr/bin/env bash
set -euo pipefail
apk=$(find "$RUNNER_TEMP/android-qa" -maxdepth 1 -name '*-Signed.apk' -print -quit)
test -n "$apk"
args=()
if [[ "$ANDROID_API" == 29 ]]; then
  previous=$(find "$RUNNER_TEMP/android-previous" -maxdepth 1 -name '*-Signed.apk' -print -quit)
  test -n "$previous"
  args+=(--previous "$previous")
fi
python tools/maintenance/android-checks.py "$apk" "$RUNNER_TEMP/infinity-android" "${args[@]}"
