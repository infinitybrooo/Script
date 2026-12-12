"""Exercise the MAUI package on a dedicated CI emulator and retain evidence."""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import time
import xml.etree.ElementTree as ET


def adb(*args, check=True, data=None):
    return subprocess.run(
        ["adb", "-s", SERIAL, *args], input=data, capture_output=True, timeout=95, check=check
    ).stdout


def tree():
    adb("shell", "uiautomator", "dump", "/data/local/tmp/infinity-ui.xml")
    return adb("exec-out", "cat", "/data/local/tmp/infinity-ui.xml")


def element(label, timeout=35, attribute=None):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        try:
            for node in ET.fromstring(tree()).iter("node"):
                values = (node.get(attribute),) if attribute else (node.get("text"), node.get("content-desc"))
                if label in values:
                    return node
        except (ET.ParseError, subprocess.CalledProcessError):
            pass
        time.sleep(1)
    raise RuntimeError(f"No se encontró el control {label!r}")


def tap(node):
    left, top, right, bottom = map(int, re.findall(r"\d+", node.attrib["bounds"]))
    adb("shell", "input", "tap", str((left + right) // 2), str((top + bottom) // 2))


def capture(label):
    (REPORT / f"{label}.png").write_bytes(adb("exec-out", "screencap", "-p", check=False))
    try:
        (REPORT / f"{label}.xml").write_bytes(tree())
    except subprocess.SubprocessError:
        pass


def foreground(remote=False):
    component = adb("shell", "cmd", "package", "resolve-activity", "--brief", PACKAGE).decode().splitlines()[-1]
    if not component.startswith(PACKAGE + "/"):
        raise RuntimeError("No se encontró la actividad de arranque")
    args = ["shell", "am", "start", "-W", "-n", component]
    if remote:
        args.extend(["--es", "ibs-qa-scenario", "maintenance-qa"])
    result = adb(*args)
    if b"Error" in result:
        raise RuntimeError("No se pudo arrancar la actividad MAUI")


def remote_session(path):
    # adb run-as writes through stdin, keeping the session out of arguments and logs.
    adb("exec-in", "run-as", PACKAGE, "sh", "-c", "'cat > files/maintenance-session.json'",
        data=Path(path).read_bytes())
    Path(path).unlink()
    foreground(remote=True)
    deadline = time.monotonic() + 45
    while time.monotonic() < deadline:
        result = adb("exec-out", "run-as", PACKAGE, "cat", "files/maintenance-result.json", check=False)
        if result.startswith(b"{"):
            if not json.loads(result)["passed"]:
                raise RuntimeError("Falló el inicio de sesión QA")
            (REPORT / "remote-session.json").write_bytes(result)
            capture("remote")
            return
        time.sleep(1)
    raise RuntimeError("El cliente Android no informó el resultado de la sesión QA")


def local(previous):
    if previous:
        adb("install", "-r", previous)
        foreground()
        element("Nuevo guion")
        adb("shell", "am", "force-stop", PACKAGE)
    adb("install", "-r", ARGS.apk)
    foreground()
    element("Nuevo guion")
    capture("library")
    tap(element("Nuevo guion"))
    title = element("android.widget.EditText", attribute="class")
    tap(title)
    adb("shell", "input", "text", "Mantenimiento%sQA")
    tap(element("Crear"))
    element("Añadir bloque")
    tap(element("android.widget.EditText", attribute="class"))
    adb("shell", "input", "text", "Bloque%sde%sQA")
    element("Bloque de QA")
    adb("shell", "input", "keyevent", "KEYCODE_BACK")
    capture("editor")
    try:
        adb("shell", "input", "keyevent", "KEYCODE_HOME")
        adb("shell", "svc", "wifi", "disable")
        adb("shell", "svc", "data", "disable")
        foreground()
        element("Añadir bloque")
        adb("shell", "settings", "put", "system", "accelerometer_rotation", "0")
        adb("shell", "settings", "put", "system", "user_rotation", "1")
        element("Añadir bloque")
        capture("offline-rotated")
    finally:
        adb("shell", "settings", "put", "system", "user_rotation", "0", check=False)
        adb("shell", "svc", "data", "enable", check=False)
        adb("shell", "svc", "wifi", "enable", check=False)
    element("Añadir bloque")
    adb("shell", "am", "force-stop", PACKAGE)
    foreground()
    element("Mantenimiento QA")
    tap(element("Continuar escribiendo"))
    element("Bloque de QA")


parser = argparse.ArgumentParser()
parser.add_argument("apk")
parser.add_argument("evidence")
parser.add_argument("--previous")
parser.add_argument("--session")
ARGS = parser.parse_args()
PACKAGE = "studio.infinitybrothers.script.qa"
SERIAL = os.environ.get("ANDROID_SERIAL", "emulator-5554")
if not re.fullmatch(r"emulator-\d+", SERIAL) or adb("shell", "getprop", "ro.kernel.qemu").strip() != b"1":
    raise RuntimeError("La prueba Android solo admite emuladores")
REPORT = Path(ARGS.evidence)
REPORT.mkdir(parents=True, exist_ok=True)
adb("logcat", "-c")
try:
    if ARGS.session:
        adb("install", "-r", ARGS.apk)
        remote_session(ARGS.session)
    else:
        local(ARGS.previous)
    crashes = adb("logcat", "-d", "-b", "crash")
    if PACKAGE.encode() in crashes:
        raise RuntimeError("Android registró un cierre inesperado de Infinity Script QA")
    (REPORT / "result.json").write_text(json.dumps({"passed": True, "api": adb("shell", "getprop", "ro.build.version.sdk").decode().strip()}))
except Exception:
    capture("failure")
    raise
finally:
    (REPORT / "logcat.txt").write_bytes(adb("logcat", "-d", "-t", "2500", check=False))
