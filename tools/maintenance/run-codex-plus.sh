#!/usr/bin/env bash
set -euo pipefail
umask 077

if [[ ${RUNNER_ENVIRONMENT:-} != self-hosted || $EUID == 0 ]]; then
  echo '::error::El reparador necesita su runner privado sin privilegios.'
  exit 1
fi

unset OPENAI_API_KEY CODEX_API_KEY CODEX_ACCESS_TOKEN
export CODEX_HOME="$HOME/.codex"
if [[ ! -d "$CODEX_HOME" || -L "$CODEX_HOME" || ! -O "$CODEX_HOME" ]]; then
  echo '::error::Configura primero el perfil privado de Codex del runner.'
  exit 1
fi
chmod 700 "$CODEX_HOME"
exec 9>"$CODEX_HOME/infinity-repair.lock"
flock -w 30 9 || { echo '::error::La sesión de Codex está ocupada.'; exit 1; }

auth="$CODEX_HOME/auth.json"
if [[ ! -f "$auth" || -L "$auth" || ! -O "$auth" ]] ||
  ! jq -e '.auth_mode == "chatgpt" and (.tokens.refresh_token | type == "string" and length > 0)' "$auth" >/dev/null 2>&1; then
  echo '::error::El reparador necesita volver a iniciar sesión en ChatGPT.'
  exit 1
fi
chmod 600 "$auth"

policy=(
  -c 'forced_login_method="chatgpt"'
  -c 'web_search="disabled"'
  -c 'allow_login_shell=false'
  -c 'shell_environment_policy.inherit="core"'
  -c 'shell_environment_policy.ignore_default_excludes=false'
  -c 'default_permissions="infinity-repair"'
  -c 'permissions.infinity-repair.extends=":workspace"'
  -c 'permissions.infinity-repair.filesystem.":root"="deny"'
  -c 'permissions.infinity-repair.filesystem.":minimal"="read"'
  -c 'permissions.infinity-repair.filesystem."~/.codex"="deny"'
  -c 'permissions.infinity-repair.network.enabled=false'
)

if ! codex "${policy[@]}" sandbox linux --permission-profile infinity-repair -- \
  bash -c 'test -r "$1" && ! test -r "$2"' bash "$PWD/tools/maintenance/repair-prompt.md" "$auth"; then
  echo '::error::El aislamiento de Codex no superó la comprobación del runner.'
  exit 1
fi

if ! codex "${policy[@]}" -a never exec --ephemeral --output-last-message repair-output/diagnosis.md - \
  < tools/maintenance/repair-prompt.md > "$RUNNER_TEMP/infinity-codex.log" 2>&1; then
  echo '::error::Codex no completó la reparación. Revisa el cupo de Plus y la sesión del runner.'
  exit 1
fi
