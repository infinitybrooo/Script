"""Validate a generated diff in a trusted job before applying or publishing it."""
import re
import subprocess
import sys

patch = sys.argv[1]
stats = subprocess.check_output(["git", "apply", "--numstat", "-z", patch]).split(b"\x00")
test = False
paths = 0
lines = 0
for item in filter(None, stats):
    match = re.fullmatch(rb"(\d+)\t(\d+)\t([a-zA-Z0-9_/.-]+)", item)
    if not match:
        raise SystemExit("El parche contiene binarios, renombres o rutas incompatibles.")
    added, removed, raw_path = match.groups()
    path = raw_path.decode()
    pieces = path.lower().split("/")
    if any(part in {"", ".", ".."} for part in pieces):
        raise SystemExit("Ruta no válida en el parche.")
    if not re.fullmatch(r"(?:app/.+\.cs|backend/(?:src|tests)/.+\.(?:ts|mjs))", path):
        raise SystemExit("El parche incluye archivos fuera del alcance.")
    if re.search(r"auth|security|session|account|permission|administrat|release|maintenance|update|\.d\.ts", path, re.I):
        raise SystemExit("El parche requiere revisión humana de un control protegido.")
    test |= (path.startswith(("app/Tests/", "app/Client.Tests/", "backend/tests/")) and int(added) > 0)
    paths += 1
    lines += int(added) + int(removed)

if not test or not 1 <= paths <= 12 or lines > 600:
    raise SystemExit("El parche supera el alcance permitido o carece de una prueba de regresión.")
for line in open(patch, "rb"):
    if line.startswith((b"new file mode ", b"old mode ", b"new mode ", b"deleted file mode ")):
        if not line.rstrip().endswith(b"100644"):
            raise SystemExit("El parche intenta cambiar el tipo o modo de un archivo.")
