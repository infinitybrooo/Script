#!/usr/bin/env bash
set -euo pipefail
apk=$(find "$RUNNER_TEMP/android-qa" -maxdepth 1 -name '*-Signed.apk' -print -quit)
test -n "$apk"
session="$RUNNER_TEMP/android-session.json"
trap 'rm -f -- "$session"' EXIT
journey="$RUNNER_TEMP/windows-qa-evidence/verify-maintenance-qa/journey.json"
if [[ -f "$journey" ]]; then
  export INFINITY_QA_JOURNEY="$journey"
fi
node tools/maintenance/qa-cloud.mjs session "$session"
python tools/maintenance/android-checks.py "$apk" "$RUNNER_TEMP/android-qa-evidence" --session "$session"
