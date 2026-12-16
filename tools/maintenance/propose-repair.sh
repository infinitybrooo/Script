#!/usr/bin/env bash
set -euo pipefail
[[ "$FAILED_RUN" =~ ^[0-9]+$ && "$FAILED_SHA" =~ ^[a-f0-9]{40}$ ]]
branch="codex/repair-$FAILED_RUN"
head=$(gh api "repos/$GITHUB_REPOSITORY/git/ref/heads/main" --jq .object.sha)
if [[ "$head" != "$FAILED_SHA" ]]; then
  echo '::warning::main avanzÃ³ desde la regresiÃ³n. Se conserva el diagnÃ³stico para revisiÃ³n.'
  exit 0
fi
patch="$RUNNER_TEMP/repair/candidate.patch"
python tools/maintenance/check-repair.py "$patch"
git apply --check "$patch"
git checkout -b "$branch"
git apply --index "$patch"
git -c user.name='Infinity Maintenance' -c user.email='infinity-maintenance@users.noreply.github.com' commit -m "Repair CI regression ($FAILED_RUN)"
gh auth setup-git
git push origin "HEAD:refs/heads/$branch"
gh workflow run infinity-script-maintenance.yml --repo "$GITHUB_REPOSITORY" --ref "$branch"

run=''
for delay in 2 4 8 12 20; do
  sleep "$delay"
  run=$(gh run list --repo "$GITHUB_REPOSITORY" --branch "$branch" --event workflow_dispatch \
    --workflow infinity-script-maintenance.yml --json databaseId,headSha --jq "map(select(.headSha == \"$(git rev-parse HEAD)\")) | first | .databaseId // empty")
  [[ -z "$run" ]] || break
done
if [[ -z "$run" ]]; then
  echo '::error::No se encontrÃ³ el CI del parche.'
  exit 1
fi
gh run watch "$run" --repo "$GITHUB_REPOSITORY" --exit-status
body="$RUNNER_TEMP/repair-pr.md"
{
  echo "Incidente alojado: https://github.com/$GITHUB_REPOSITORY/actions/runs/$FAILED_RUN"
  echo "VerificaciÃ³n Windows, Android, servidor y MCP: https://github.com/$GITHUB_REPOSITORY/actions/runs/$run"
  echo
  head -c 8000 "$RUNNER_TEMP/repair/diagnosis.md"
} > "$body"
gh pr create --repo "$GITHUB_REPOSITORY" --draft --base main --head "$branch" \
  --title "ReparaciÃ³n de mantenimiento ($FAILED_RUN)" --body-file "$body"
