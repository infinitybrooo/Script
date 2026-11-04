"""Prepare private Wrangler input; never print credentials or include them in Git."""
import base64
import json
import os
from pathlib import Path
import secrets
import sys

root = Path(__file__).resolve().parents[1]
config = json.loads((root / "wrangler.jsonc").read_text(encoding="utf-8"))
client = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))["web"]
expected = "https://infinity-script-api-staging.ramonhern11.workers.dev/v1/drive/oauth/callback"
if config["name"] != "infinity-script-api-staging" or client.get("client_id") != config["vars"]["DRIVE_WEB_CLIENT_ID"] or client.get("redirect_uris") != [expected] or not client.get("client_secret"):
    raise SystemExit("Configuración no coincidente; no se prepararon secretos.")
destination = root / ".wrangler" / "drive-secrets.local.json"
previous = json.loads(destination.read_text(encoding="utf-8")) if destination.exists() else {}
token_key = previous.get("DRIVE_TOKEN_KEY") or base64.b64encode(secrets.token_bytes(32)).decode("ascii")
if len(base64.b64decode(token_key, validate=True)) != 32:
    raise SystemExit("La clave existente no es válida. Se conserva sin cambios.")
destination.parent.mkdir(parents=True, exist_ok=True)
temporary = destination.with_suffix(".tmp")
temporary.write_text(json.dumps({"DRIVE_CLIENT_SECRET": client["client_secret"], "DRIVE_TOKEN_KEY": token_key}), encoding="utf-8")
os.replace(temporary, destination)
print("Configuración privada preparada para el backend. Ningún valor de credencial se muestra.")
