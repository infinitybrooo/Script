"""Scan the compiled assemblies included in the public configuration."""
from pathlib import Path
import sys

for pattern in sys.argv[1:]:
    path = Path(pattern)
    assembly = path.read_bytes()
    for marker in (
        "maintenance-session.json", "--verify-maintenance-qa", "qa:maintenance",
        "--local-maintenance", "qa:local-admin", "InfinityScriptLocalMaintenance",
        "LoadMaintenanceSession", "VerifyMaintenanceAccount", "qaEndpoint",
    ):
        if marker.encode() in assembly or marker.encode("utf-16-le") in assembly:
            raise SystemExit(f"{path.name}: found QA symbol {marker}")
    print(f"{path.name}: QA symbols absent")
