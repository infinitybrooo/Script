"""Inspect an APK without extracting files or modifying the package (Python stdlib)."""
import argparse
import hashlib
import json
import struct
import subprocess
import zipfile
from pathlib import Path


def inspect(apk, build_tools):
    badging = subprocess.run([str(build_tools / "aapt.exe"), "dump", "badging", str(apk)],
                             capture_output=True, text=True, check=True).stdout
    alignment = subprocess.run([str(build_tools / "zipalign.exe"), "-c", "-P", "16", "4", str(apk)],
                               capture_output=True, text=True)
    libraries = []
    with zipfile.ZipFile(apk) as archive:
        for name in archive.namelist():
            if not name.startswith("lib/") or not name.endswith(".so"):
                continue
            data = archive.read(name)
            if data[:6] != b"\x7fELF\x02\x01":
                raise ValueError(f"Expected a little-endian ELF64 library: {name}")
            phoff = struct.unpack_from("<Q", data, 32)[0]
            entry_size, count = struct.unpack_from("<HH", data, 54)
            segments = []
            for index in range(count):
                entry = phoff + index * entry_size
                if struct.unpack_from("<I", data, entry)[0] == 1:  # PT_LOAD
                    offset, address = struct.unpack_from("<QQ", data, entry + 8)
                    boundary = struct.unpack_from("<Q", data, entry + 48)[0]
                    segments.append({"alignment": boundary, "offset": offset, "address": address,
                                     "supports16KB": boundary >= 16384 and (address - offset) % 16384 == 0})
            libraries.append({"path": name, "segments": segments,
                              "supports16KB": bool(segments) and all(s["supports16KB"] for s in segments)})
    return {"apk": str(apk), "sha256": hashlib.sha256(apk.read_bytes()).hexdigest(),
            "packageFacts": [line for line in badging.splitlines() if line.startswith(
                ("package:", "sdkVersion:", "targetSdkVersion:", "native-code:", "supports-screens:", "uses-feature:"))],
            "zip16KB": alignment.returncode == 0,
            "elf16KB": bool(libraries) and all(lib["supports16KB"] for lib in libraries),
            "nativeLibraries": libraries}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    parser.add_argument("--build-tools", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    result = inspect(args.apk.resolve(), args.build_tools.resolve())
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({key: value for key, value in result.items() if key != "nativeLibraries"}, ensure_ascii=False))
    if not result["zip16KB"] or not result["elf16KB"]:
        raise SystemExit(1)
