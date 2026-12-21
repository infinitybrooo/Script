"""Measure actual compact MCP argument/response JSON from the local technical episode."""
import hashlib
import json
from pathlib import Path
import sys

import tiktoken

path = Path(sys.argv[1])
data = json.loads(path.read_bytes())
source = data["dryArgs"]["markdown"].encode()
sha = hashlib.sha256(source).hexdigest()
if sha != "cbc88e0c51ca2bcd8ae4bd1079ca28af957ad90760c55bd7b8bcb221579130f5":
    raise ValueError("Unexpected master")
if "markdown" in data["confirmation"] or data["receipt"]["sourceSha256"] != sha:
    raise ValueError("Confirmation did not reuse the master")


def compact(value):
    return json.dumps(value, ensure_ascii=False, separators=(",", ":"))


def measure(encoding):
    enc = tiktoken.get_encoding(encoding)

    def count(value):
        return len(enc.encode_ordinary(compact(value)))

    steps = {}
    for name, request, result in [
        ("script_outline", "indexArgs", "index"),
        ("import_script_markdown", "dryArgs", "reusable"),
        ("import_script_markdown", "confirmation", "receipt"),
    ]:
        sent = count({"name": name, "arguments": data[request]})
        received = count(data[result])
        steps[request] = dict(request=sent, response=received, total=sent + received)
    total = sum(step["total"] for step in steps.values())
    return dict(steps=steps, total=total, margin=25000 - total)


report = {"sourceSha256": sha, "bytes": len(source), "tiktoken": tiktoken.__version__,
          "scope": "Local workerd MCP payloads only, excluding model and transport overhead"}
for name in ["o200k_base", "cl100k_base"]:
    report[name] = measure(name)
print(json.dumps(report, indent=2))
if min(report[name]["margin"] for name in ["o200k_base", "cl100k_base"]) < 0:
    raise SystemExit("Token budget exceeded")
