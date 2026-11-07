"""Exercise responsive layouts on an already installed, signed APK in an emulator.

Does not erase app data, authenticate users or contact release/storage administration.
Restores display overrides/font scale even on failure. Keeps screenshots and XML.
"""
import argparse
import json
import os
import re
import subprocess
import time
import xml.etree.ElementTree as ET
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--serial", required=True)
parser.add_argument("--output", required=True, type=Path)
parser.add_argument("--expected-text", help="Optional local QA paragraph that must survive reopening and resizing")
parser.add_argument("--compact-only", action="store_true", help="Retest the narrow layout after a compact-toolbar-only change")
parser.add_argument("--create-fixture", action="store_true", help="Create a new local QA action paragraph through the UI (emulator only)")
parser.add_argument("--keep-running", action="store_true", help="Use the running library after a separately verified cold launch")
args = parser.parse_args()
if not re.fullmatch(r"emulator-\d+", args.serial):
    raise SystemExit("Only emulator serials are allowed.")
args.output.mkdir(parents=True, exist_ok=True)
ADB = str(Path(os.environ["LOCALAPPDATA"]) / "Android/Sdk/platform-tools/adb.exe")
PACKAGE = "studio.infinitybrothers.script"


def adb(*command):
    return subprocess.run([ADB, "-s", args.serial, *command], capture_output=True,
                          timeout=45, check=True).stdout.decode("utf-8", errors="replace").strip()


def snapshot(name, required, capture=True):
    for attempt in range(12):
        result = adb("shell", "uiautomator", "dump", "/sdcard/ibs-compat.xml")
        if "dumped to" in result:
            raw = adb("shell", "cat", "/sdcard/ibs-compat.xml")
            root = ET.fromstring(raw)
            if "isn't responding" in raw:
                raise RuntimeError("Android/system ANR visible; test is not a pass")
            if all(value in raw for value in required):
                if capture:
                    (args.output / (name + ".xml")).write_text(raw, encoding="utf-8")
                    adb("shell", "screencap", "-p", "/sdcard/ibs-compat.png")
                    adb("pull", "/sdcard/ibs-compat.png", str(args.output / (name + ".png")))
                return root
        time.sleep(1)
    if 'raw' in locals():
        (args.output / (name + "-failed.xml")).write_text(raw, encoding="utf-8")
    raise RuntimeError(f"UI not ready: {name}: {required}")


def tap(root, value, field="text"):
    matches = [el for el in root.iter("node") if el.get(field) == value]
    if len(matches) != 1:
        raise RuntimeError(f"Expected one control: {value}; found {len(matches)}")
    bounds = list(map(int, re.findall(r"\d+", matches[0].get("bounds", ""))))
    if len(bounds) != 4 or bounds[3] <= bounds[1] or not matches[0].get("enabled") == "true":
        raise RuntimeError("Control not usable: " + value)
    adb("shell", "input", "tap", str((bounds[0] + bounds[2]) // 2), str((bounds[1] + bounds[3]) // 2))
    time.sleep(.6)


def override(kind):
    value = adb("shell", "wm", kind)
    match = re.search(r"Override (?:size|density): (\S+)", value)
    return match[1] if match else "reset"


def type_fixture(value, name):
    # Wait for the actual field, rather than sending Back while injected key events
    # are still being processed by a cold software-rendered emulator/keyboard.
    for position in range(0, len(value), 8):
        adb("shell", "input", "text", value[position:position + 8].replace(" ", "%s"))
        snapshot(name + "-typing", [value[:position + 8]], capture=False)


original = {"size": override("size"), "density": override("density"),
            "font": adb("shell", "settings", "get", "system", "font_scale")}
results = {"serial": args.serial, "android": adb("shell", "getprop", "ro.build.version.release"),
           "abi": adb("shell", "getprop", "ro.product.cpu.abi"),
           "pageSize": adb("shell", "getconf", "PAGE_SIZE"), "scenarios": []}
activity = adb("shell", "cmd", "package", "resolve-activity", "--brief", PACKAGE).splitlines()[-1]

try:
    adb("shell", "settings", "put", "system", "font_scale", "1.0")
    # Establish the phone layout first. Later sizes change while the app stays alive.
    adb("shell", "wm", "size", "720x1280")
    adb("shell", "wm", "density", "320")
    if not args.keep_running:
        adb("shell", "am", "force-stop", PACKAGE)
        adb("shell", "am", "start", "-W", "-n", activity)
    root = snapshot("initial-home", ["Tu biblioteca"])
    if args.create_fixture:
        args.expected_text = args.expected_text or "PRUEBA COMPATIBILIDAD 2023 - BORRADOR LOCAL"
        if not re.fullmatch(r"[A-Za-z0-9 .:_-]+", args.expected_text):
            raise ValueError("The emulator fixture takes literal ASCII text only")
        tap(root, "Nuevo guion")
        root = snapshot("fixture-title", ["Crear"])
        tap(root, "android.widget.EditText", "class")
        type_fixture("Compatibilidad QA", "fixture-title")
        root = snapshot("fixture-create", ["Crear", "Compatibilidad QA"])
        tap(root, "Crear")
        root = snapshot("fixture-empty-editor", ["Biblioteca", "Herramientas del guion"])
        tap(root, "android.widget.EditText", "class")
        type_fixture(args.expected_text, "fixture-body")
        adb("shell", "input", "keyevent", "4")
        root = snapshot("fixture-saved-editor", [args.expected_text, "Guardado en este dispositivo"])
        tap(root, "Biblioteca", "content-desc")
        snapshot("fixture-saved-home", ["Tu biblioteca", "Continuar escribiendo"])
        adb("shell", "am", "force-stop", PACKAGE)
        adb("shell", "am", "start", "-W", "-n", activity)
        snapshot("fixture-restarted", ["Tu biblioteca", "Continuar escribiendo"])
        results["createdLocalFixture"] = True
    scenarios = [
        ("phone360", "720x1280", "320", "1.0"),
        ("tablet800", "1600x2560", "320", "1.0"),
        ("landscape1280", "2560x1600", "320", "1.0"),
        ("compact320-font130", "640x1280", "320", "1.3"),
    ]
    if args.compact_only:
        scenarios = scenarios[-1:]
    for name, size, density, font in scenarios:
        adb("shell", "wm", "size", size)
        adb("shell", "wm", "density", density)
        adb("shell", "settings", "put", "system", "font_scale", font)
        time.sleep(2)
        root = snapshot(name + "-home", ["Tu biblioteca", "Iniciar sesión"])
        nav = [el for el in root.iter("node") if el.get("text") == "Inicio"]
        bounds = list(map(int, re.findall(r"\d+", nav[0].get("bounds", ""))))
        width, height = map(int, size.split("x"))
        rail = width / (int(density) / 160) >= 600
        if rail:
            assert bounds[2] < width / 3, "Tablet navigation did not become a rail"
        else:
            assert bounds[1] > height / 2, "Phone navigation did not return to the bottom"
        tap(root, "Iniciar sesión", "content-desc")
        root = snapshot(name + "-account", ["Iniciar con Google"])
        tap(root, "Volver", "content-desc")
        root = snapshot(name + "-returned", ["Tu biblioteca"])
        has_editor = any(el.get("text") == "Continuar escribiendo" for el in root.iter("node"))
        if args.expected_text and not has_editor:
            raise RuntimeError("The requested local QA document is not available to reopen")
        if has_editor:
            tap(root, "Continuar escribiendo")
            root = snapshot(name + "-editor", ["Herramientas del guion", "Guardado en este dispositivo"])
            if args.expected_text:
                assert args.expected_text in ET.tostring(root, encoding="unicode"), "Saved paragraph missing"
            if name == "compact320-font130":
                assert any(el.get("class") in ("android.widget.ImageButton", "android.widget.ImageView")
                           and el.get("content-desc") == "Herramientas"
                           for el in root.iter("node")), "Compact tools button missing"
            tap(root, "Herramientas" if name == "compact320-font130" else "Herramientas del guion", "content-desc")
            root = snapshot(name + "-tools", ["Tipo de bloque"])
            if not any(el.get("text") == "Cortes y transiciones" for el in root.iter("node")):
                adb("shell", "input", "swipe", str(width // 2), str(height * 3 // 4),
                    str(width // 2), str(height // 3), "400")
                root = snapshot(name + "-tools-scrolled", ["Cortes y transiciones"])
            tap(root, "Volver", "content-desc")
            root = snapshot(name + "-editor-return", ["Biblioteca"])
            tap(root, "Biblioteca", "content-desc")
            snapshot(name + "-saved", ["Tu biblioteca"])
        results["scenarios"].append({"name": name, "size": size, "density": density,
                                     "fontScale": font, "rail": rail, "editorTested": has_editor,
                                     "result": "PASS"})
        print(name + ": PASS", flush=True)
    # Returning from a child page must also pick up a changed window width.
    root = snapshot("account-resize-before", ["Tu biblioteca", "Iniciar sesión"])
    tap(root, "Iniciar sesión", "content-desc")
    snapshot("account-resize-open", ["Iniciar con Google"])
    adb("shell", "wm", "size", "1600x2560")
    root = snapshot("account-resize-tablet", ["Iniciar con Google"])
    tap(root, "Volver", "content-desc")
    root = snapshot("account-resize-return", ["Tu biblioteca"])
    nav = next(el for el in root.iter("node") if el.get("text") == "Inicio")
    bounds = list(map(int, re.findall(r"\d+", nav.get("bounds", ""))))
    assert bounds[2] < 1600 / 3, "Home did not adapt after returning from account"
    results["returnAfterResize"] = "PASS"
    print("returnAfterResize: PASS", flush=True)
except Exception as error:
    results["error"] = str(error)
    raise
finally:
    for kind in ("size", "density"):
        adb("shell", "wm", kind, original[kind])
    if original["font"] == "null":
        adb("shell", "settings", "delete", "system", "font_scale")
    else:
        adb("shell", "settings", "put", "system", "font_scale", original["font"])
    (args.output / "result.json").write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8")
