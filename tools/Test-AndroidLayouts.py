"""Check an installed Android QA build on a dedicated emulator, or run --self-test."""
import argparse
import os
import re
import struct
import subprocess
import tempfile
import time
from argparse import Namespace
import xml.etree.ElementTree as ET
from pathlib import Path

QA = "studio.infinitybrothers.script.qa"
HOME = ("ibs_home", "ibs_navigation", "ibs_nav_home", "ibs_nav_studio", "ibs_nav_account")
PROJECT = ("ibs_project_people", "ibs_project_search", "ibs_project_refresh")
SCENARIOS = {
    "signed-out": HOME,
    "visual-home": (*HOME, "ibs_continue"),
    "visual-library": ("ibs_library",),
    "visual-characters": ("ibs_characters",),
    "scene-reviews": ("ibs_reviews",),
    "workflow-board": ("ibs_board",),
    "visual-editor": ("ibs_editor",),
    "production-catalog": ("ibs_library",),
    "visual-dialog": ("ibs_dialog_actions",),
}


# Width and height in dp; the landscape size only runs the dialog with its keyboard.
SIZES = ((320, 640, "320dp"), (360, 640, "360dp"), (800, 1280, "800dp"), (1067, 800, "1067dp"),
         (640, 320, "land320dp"))
LANDSCAPE = ("land320dp",)
LANDSCAPE_SCENARIOS = ("visual-dialog",)


def identifier(node):
    return node.get("resource-id", "").split(":id/")[-1]


# Published packages have no ibs_ identifiers; find the same controls by what the person sees.
VISIBLE = {
    "ibs_home": ("text", "Tu estudio de historias"),
    "ibs_nav_home": ("content-desc", "Inicio"),
    "ibs_nav_studio": ("content-desc", "Producciones del estudio"),
    "ibs_nav_account": ("content-desc", "Cuenta"),
    "ibs_account": ("text", "Mi cuenta"),
}


def require(root, package, name):
    if not package.endswith(".qa") and (name in VISIBLE or name == "ibs_navigation"):
        if name == "ibs_navigation":
            button = require(root, package, "ibs_nav_home")
            return next(p for p in root.iter("node") if button in list(p))
        attribute, value = VISIBLE[name]
        matches = [n for n in root.iter("node") if n.get("package") == package and n.get(attribute) == value
                   and (not name.startswith("ibs_nav_") or n.get("clickable") == "true")]
        if len(matches) != 1:
            raise ValueError(f"{name} ({value}): expected one node, found {len(matches)}")
        return matches[0]
    matches = [n for n in root.iter("node") if n.get("package") == package and identifier(n) == name]
    if len(matches) != 1:
        raise ValueError(f"{name}: expected one node, found {len(matches)}")
    return matches[0]


def bounds(node):
    match = re.fullmatch(r"\[(-?\d+),(-?\d+)\]\[(-?\d+),(-?\d+)\]", node.get("bounds", ""))
    if not match:
        raise ValueError("Invalid bounds: " + identifier(node))
    return tuple(map(int, match.groups()))


def geometry(root, package, width, height, density):
    findings = []

    def visit(node, clip, scroll_x=False, scroll_y=False, dialog=False):
        key = identifier(node)
        dialog |= key in ("ibs_dialog_actions", "ibs_dialog_field")
        left, top, right, bottom = clip
        x, y, r, b = bounds(node)
        w, h = (r - x) * 160 / density, (b - y) * 160 / density
        if node.get("package") == package and node.get("enabled") != "false" and (
                any(node.get(k) == "true" for k in ("clickable", "long-clickable", "checkable"))
                or key == "ibs_dialog_field"):
            label = f"{key or node.get('class')} {node.get('bounds')} {w:g}x{h:g} dp"
            # A control scrolled out of its list is reported with an empty box; that is not a defect.
            outside = (((w <= 0 or h <= 0) and not (scroll_x or scroll_y)) or
                       ((x < left or r > right) and not scroll_x) or
                       ((y < top or b > bottom) and not scroll_y))
            if key == "ibs_dialog_field" and 0 < h < 48 and not outside and not scroll_y:
                findings.append(f"FAILED collapsed {label}")
            if outside:
                findings.append(f"FAILED outside {label}")
            if min(w, h) < 48 and not (min(w, h) <= 0 and (scroll_x or scroll_y)):
                status = "KNOWN A-05" if key == "ibs_avatar" else "SMALL"
                findings.append(f"{status} {label}")
        if node.get("scrollable") == "true":
            if "Horizontal" in node.get("class", ""):
                scroll_x |= r > x and min(right, r) > max(left, x)
            else:
                scroll_y |= b > y and min(bottom, b) > max(top, y)
        for child in node.findall("node"):
            visit(child, (max(x, left), max(y, top), min(r, right), min(b, bottom)),
                  scroll_x, scroll_y, dialog)

    for node in root.findall("node"):
        visit(node, (0, 0, width, height))
    return findings


def keyboard(windows, input_method):
    """uiautomator omits the keyboard window: return its top, "fullscreen" (extract editor) or None."""
    if "mInputShown=true" not in input_method:
        return None
    if re.search(r"mFullscreenMode=true|mIsFullscreen=true", input_method):
        return "fullscreen"
    for top, bottom in re.findall(r"type=ime frame=\[\d+,(\d+)\]\[\d+,(\d+)\][^\n]*?visible=true", windows):
        if int(bottom) > int(top):
            return int(top)
    return None


def keyboard_findings(root, package, height, top):
    """Field and actions must sit above the keyboard; without one the check cannot be trusted."""
    if top is None:
        return ["keyboard not visible"]
    limit = min(top, height)
    findings = []
    for key in ("ibs_dialog_field", "ibs_dialog_actions"):
        x, y, r, b = bounds(require(root, package, key))
        if y < 0 or b > limit or b - y < 96:
            findings.append(f"hidden by keyboard {key} [{x},{y}][{r},{b}] keyboard top {top}")
    return findings


def self_test(fail, report):
    def sample(identifier="ibs_home", bounds="[0,0][96,96]", scroll="false"):
        return ET.fromstring(f"""<hierarchy><node bounds="[0,0][640,1280]"
            class="android.widget.ScrollView" scrollable="{scroll}">
            <node resource-id="{identifier}" content-desc="Cuenta" text="Nuevo"
            package="{QA}" clickable="true" enabled="true" bounds="{bounds}"/>
            </node></hierarchy>""")

    def inspect(root):
        return geometry(root, QA, 640, 1280, 320)

    require(sample(), QA, "ibs_missing" if fail else "ibs_home")
    assert not inspect(sample())
    assert inspect(sample(bounds="[-2,0][96,96]"))[0].startswith("FAILED")
    assert not inspect(sample(bounds="[0,1260][96,1356]", scroll="true"))
    assert inspect(sample(bounds="[620,0][716,96]", scroll="true"))[0].startswith("FAILED")
    assert not inspect(sample(bounds="[369,1276][600,1267]", scroll="true"))
    assert inspect(sample(bounds="[369,1276][600,1267]"))[0].startswith("FAILED")
    assert inspect(sample("ibs_avatar", "[0,0][80,80]"))[0].startswith("KNOWN A-05")
    assert inspect(sample("ibs_project_search", "[600,0][700,96]"))[0].startswith("FAILED")
    assert inspect(sample("ibs_dialog_field", "[0,0][100,0]"))[0].startswith("FAILED")
    assert inspect(sample(bounds="[0,0][95,96]"))[0].startswith("SMALL")
    def dialog(actions_bottom):
        return ET.fromstring(f"""<hierarchy><node package="{QA}" bounds="[0,0][640,640]">
            <node resource-id="{QA}:id/ibs_dialog_field" package="{QA}" bounds="[20,40][620,200]"/>
            <node resource-id="{QA}:id/ibs_dialog_actions" package="{QA}" bounds="[20,300][620,{actions_bottom}]"/>
            </node></hierarchy>""")

    frame = "InsetsSource id=3 type=ime frame=[0,400][640,640] visibleFrame=[0,400][640,640] visible=true"
    assert keyboard(frame, "mInputShown=true") == 400
    assert keyboard(frame, "mInputShown=false") is None
    assert keyboard("", "mInputShown=true mFullscreenMode=true") == "fullscreen"
    assert not keyboard_findings(dialog(400), QA, 640, 400)
    assert "hidden by keyboard" in keyboard_findings(dialog(460), QA, 640, 400)[0]
    assert keyboard_findings(dialog(380), QA, 640, None) == ["keyboard not visible"]
    original = {"size": "800x1600", "density": "reset", "font": "null"}
    calls = []

    def fake(*command):
        calls.append(command)
        if command[1:] == ("wm", "size", "800x1600"):
            raise RuntimeError("injected")
        return {"size": "Override size: 800x1600", "density": "Physical density: 300",
                "font_scale": "null"}.get(command[-1], "")

    logs = []
    restore(fake, original, logs.append)
    assert logs[0] == "FAILED restore injected"
    assert calls[1:3] == [("shell", "wm", "density", "reset"),
                          ("shell", "settings", "delete", "system", "font_scale")]
    report("PASS XML, geometry and restoration")
    for package in (QA, "studio.infinitybrothers.script"):
        simulate(package, None, report)
    lines = simulate(QA, "ibs_reviews", report, quiet=True)
    assert any(l.startswith("FAILED") and "scene-reviews" in l for l in lines), lines
    assert "PASS restored display" in lines


def fake_device(package, drop=None):
    """In-memory stand-in for adb: emulates wm, settings, launcher, uiautomator and screenshots."""
    state = {"size": None, "density": None, "font": None, "scenario": "signed-out", "screen": "main"}
    qa = package.endswith(".qa")

    def node(key, x, y, r, b, clickable=True, desc="", text="", children=""):
        if key == drop:
            return children
        ident = f' resource-id="{package}:id/{key}"' if qa and key else ""
        return (f'<node{ident} package="{package}" class="android.view.ViewGroup" text="{text}" '
                f'content-desc="{desc}" clickable="{str(clickable).lower()}" enabled="true" '
                f'bounds="[{x},{y}][{r},{b}]">{children}</node>')

    def xml():
        size = state["size"] or "1080x2400"
        width, height = map(int, size.split("x"))
        wide = width >= 1200
        if state["screen"] == "account":
            body = node("ibs_account", 0, 0, width, height, False, text="Mi cuenta")
        elif state["scenario"] in ("signed-out", "visual-home"):
            if wide:
                names = [(0, 140 * i, 196, 140 * i + 128) for i in range(3)]
            else:
                names = [(width * i // 3, height - 128, width * (i + 1) // 3, height) for i in range(3)]
            buttons = "".join(node(k, *box, desc=d, text=d) for k, box, d in zip(
                ("ibs_nav_home", "ibs_nav_studio", "ibs_nav_account"), names,
                ("Inicio", "Producciones del estudio", "Cuenta")))
            home = node("ibs_navigation", *(names[0][0], names[0][1], names[-1][2], names[-1][3]),
                        False, children=buttons)
            extra = node("ibs_continue", 300, 400, 600, 520) if state["scenario"] == "visual-home" else ""
            body = node("ibs_home", 0, 0, width, height, False, text="Tu estudio de historias",
                        children=extra) + home
        else:
            keys = SCENARIOS[state["scenario"]] + (PROJECT if state["scenario"] == "production-catalog" else ()) + (
                ("ibs_dialog_field",) if state["scenario"] == "visual-dialog" else ())
            body = "".join(node(k, 100, 100 + 140 * i, width - 100, 220 + 140 * i,
                                k not in ("ibs_dialog_actions", "ibs_library"))
                           for i, k in enumerate(keys))
        return (f'<hierarchy><node package="{package}" class="android.widget.ScrollView" scrollable="false" '
                f'bounds="[0,0][{width},{height}]">{body}</node></hierarchy>')

    def adb(*command):
        if command[0] == "exec-out":
            width, height = map(int, (state["size"] or "1080x2400").split("x"))
            return b"\x89PNG\r\n\x1a\n" + struct.pack(">I", 13) + b"IHDR" + struct.pack(">II", width, height)
        assert command[0] == "shell", command
        c = command[1:]
        if c[0] == "wm":
            kind, physical = c[1], {"size": "1080x2400", "density": "420"}[c[1]]
            if len(c) == 3:
                if c[2] == "reset":
                    state[kind] = None
                elif kind == "size" and not re.fullmatch(r"\d+x\d+", c[2]) or kind == "density" and not c[2].isdigit():
                    raise RuntimeError("bad wm argument " + c[2])
                else:
                    state[kind] = c[2]
            override = f"\nOverride {kind}: {state[kind]}" if state[kind] else ""
            return f"Physical {kind}: {physical}{override}"
        if c[:3] == ("settings", "get", "system"):
            return state["font"] or "null"
        if c[:3] == ("settings", "put", "system"):
            state["font"] = c[4]
        elif c[:3] == ("settings", "delete", "system"):
            state["font"] = "1.0"
        elif c[0] == "getprop":
            return "16"
        elif c[:3] == ("cmd", "package", "resolve-activity"):
            return f"priority=0\n{package}/crc64.MainActivity"
        elif c[:2] == ("am", "start"):
            state["screen"] = "main"
            state["keyboard"] = False
            state["scenario"] = c[c.index("--es") + 2] if "--es" in c else "signed-out"
            return "Status: ok"
        elif c[0] == "dumpsys":
            width, height = map(int, (state["size"] or "1080x2400").split("x"))
            shown = bool(state.get("keyboard"))
            if c[1] == "input_method":
                return f"mInputShown={str(shown).lower()}"
            return (f"InsetsSource id=3 type=ime frame=[0,{height * 3 // 5}][{width},{height}] "
                    f"visible={str(shown).lower()}")
        elif c[0] == "uiautomator":
            return "UI hierarchy dumped to: " + c[2]
        elif c[:2] == ("cat", "/sdcard/ibs-compat.xml"):
            return xml()
        elif c[:2] == ("input", "tap") and state["scenario"] == "visual-dialog":
            state["keyboard"] = True
        elif c[:2] == ("input", "tap"):
            state["screen"] = "account"
        elif c[:2] == ("input", "keyevent"):
            state["screen"] = "main"
        return ""

    return adb, state


def simulate(package, drop, report, quiet=False):
    """Run the whole size, text-size and scenario matrix against the fake device."""
    adb, state = fake_device(package, drop)
    with tempfile.TemporaryDirectory() as folder:
        args = Namespace(package=package, serial="emulator-5554", output=Path(folder), activity=None,
                         only=None, inject_failure=False)
        lines = []
        run(args, lines.append, adb, lambda seconds: None)
        qa = package.endswith(".qa")
        expected = set()
        for _, _, tag in SIZES:
            for percent in (100, 130, 200):
                for scenario in SCENARIOS if qa else ("signed-out",):
                    if tag in LANDSCAPE and scenario not in LANDSCAPE_SCENARIOS:
                        continue
                    expected.add(f"{tag}-{percent}-{scenario}")
                    if qa and scenario == "visual-dialog":
                        expected.add(f"{tag}-{percent}-{scenario}-keyboard")
                if tag not in LANDSCAPE:
                    expected |= {f"{tag}-{percent}-account", f"{tag}-{percent}-returned"}
        names = {f.stem for f in Path(folder).glob("*.png")}
        if not drop:
            assert not [l for l in lines if l.startswith("FAILED")], lines
            assert names == expected == {f.stem for f in Path(folder).glob("*.xml")}, sorted(expected ^ names)
        assert (state["size"], state["density"], state["font"]) in ((None, None, None), (None, None, "1.0")), state
        assert lines[-1] == "PASS restored display", lines
    if not quiet:
        report(f"PASS matrix simulation {package}: {len(expected)} captures, restored")
    return lines


def display(adb, effective=False):
    values = {}
    for kind, pattern in (("size", r"\d+x\d+"), ("density", r"\d+")):
        raw = adb("shell", "wm", kind)
        match = re.search(rf"Override {kind}:\s*({pattern})\b", raw)
        physical = re.search(rf"Physical {kind}:\s*({pattern})\b", raw)
        if not match and ("Override" in raw or not physical):
            raise ValueError(raw)
        values[kind] = match[1] if match else physical[1] if effective else "reset"
    values["font"] = adb("shell", "settings", "get", "system", "font_scale")
    if not re.fullmatch(r"null|\d+(?:\.\d+)?", values["font"]):
        raise ValueError("Invalid font scale")
    return values


def restore(adb, original, report):
    font = original["font"]
    for command in (("wm", "size", original["size"]), ("wm", "density", original["density"]),
                    ("settings", "delete", "system", "font_scale") if font == "null" else
                    ("settings", "put", "system", "font_scale", font)):
        try:
            adb("shell", *command)
        except Exception as error:
            report("FAILED restore " + str(error))
    # After "settings delete" Android reports its default 1.0 instead of null.
    def normal(values):
        return {**values, "font": "1.0" if values["font"] == "null" else values["font"]}

    if normal(display(adb)) != normal(original):
        raise RuntimeError("Display settings were not restored")
    report("PASS restored display")


def run(args, report, adb=None, sleep=time.sleep):
    package = args.package
    if adb is None:
        binary = Path(os.environ["LOCALAPPDATA"]) / "Android/Sdk/platform-tools/adb.exe"

        def adb(*command):
            data = subprocess.run([binary, "-s", args.serial, *command], check=True,
                                  capture_output=True, timeout=45).stdout
            return data if command[0] == "exec-out" else data.decode("utf-8").strip()

    activity = args.activity
    if not activity:
        resolved = adb("shell", "cmd", "package", "resolve-activity", "--brief", package)
        owner, activity = resolved.splitlines()[-1].split("/")
        if owner != package or not re.fullmatch(r"[\w.]+", activity):
            raise ValueError("Unexpected launcher: " + resolved)
    report(f"PASS {package}/{activity} {args.serial} Android " +
           adb("shell", "getprop", "ro.build.version.release"))
    original = display(adb)

    def snapshot(name, required):
        path = args.output / name
        raw = ""
        try:
            for attempt in range(10):
                sleep(1)
                try:
                    result = adb("shell", "uiautomator", "dump", "/sdcard/ibs-compat.xml")
                    if "dumped to" not in result:
                        raise ValueError(result)
                    raw = adb("shell", "cat", "/sdcard/ibs-compat.xml")
                    root = ET.fromstring(raw)
                    for key in required:
                        require(root, package, key)
                    break
                except (ValueError, ET.ParseError) as error:
                    if attempt == 9:
                        raise
                    if attempt == 3 and str(error).startswith("ibs_continue:"):
                        adb("shell", "input", "swipe", str(width//2), str(height*3//4),
                            str(width//2), str(height//3), "400")
        finally:
            path.with_suffix(".xml").write_text(raw, encoding="utf-8")
            png = adb("exec-out", "screencap", "-p")
            path.with_suffix(".png").write_bytes(png)
            if not png.startswith(b"\x89PNG") or struct.unpack(">II", png[16:24]) != (width, height):
                raise ValueError("Unexpected screenshot dimensions")
        findings = geometry(root, package, width, height, 320)
        if name.endswith("production-catalog"):
            expected = PROJECT
        elif name.endswith("visual-dialog"):
            expected = ("ibs_dialog_field",)
        else:
            expected = ()
        for key in expected:
            nodes = [n for n in root.iter("node") if identifier(n) == key and n.get("package") == package]
            if not nodes:
                findings.append(f"FAILED not visible: {key}")
            elif key in PROJECT and bounds(nodes[0])[2] == width:
                findings.append(f"FAILED at screen edge: {key}")
        for finding in findings:
            report(f"FAILED {name} {finding[7:]}" if finding.startswith("FAILED ") else f"PASS {name} {finding}")
        if "ibs_navigation" in required:
            x, y, r, b = bounds(require(root, package, "ibs_nav_home"))
            if (r >= width/3 if dp >= 600 else y <= height/2):
                raise ValueError("Unexpected navigation position")
        if not any(f.startswith("FAILED") for f in findings):
            report("PASS " + name)
        return root

    try:
        for dp, high, tag in SIZES:
            width, height = dp * 2, high * 2
            for percent in (100, 130, 200):
                prefix = f"{tag}-{percent}-"
                if args.only and not prefix.startswith(args.only):
                    continue
                size = f"{width}x{height}"
                adb("shell", "wm", "size", size)
                adb("shell", "wm", "density", "320")
                adb("shell", "settings", "put", "system", "font_scale", str(percent/100))
                sleep(2)
                actual = display(adb, effective=True)
                if actual["size"] != size or actual["density"] != "320" or float(actual["font"]) != percent/100:
                    raise ValueError(f"{prefix} unexpected settings {actual}")
                for scenario, required in SCENARIOS.items():
                    if args.inject_failure and scenario == "signed-out":
                        required = (*required, "ibs_injected")
                    if not package.endswith(".qa") and scenario != "signed-out":
                        continue
                    if tag in LANDSCAPE and scenario not in LANDSCAPE_SCENARIOS:
                        continue
                    name = prefix + scenario
                    try:
                        extra = ("--es", "ibs-qa-scenario", scenario) if package.endswith(".qa") else ()
                        adb("shell", "am", "force-stop", package)
                        result = adb("shell", "am", "start", "-W", "-n", package + "/" + activity, *extra)
                        if "Error" in result:
                            raise ValueError(result)
                        root = snapshot(name, required)
                        if scenario == "visual-dialog":
                            # A-03: with the keyboard open the field and the actions stay reachable.
                            for attempt in range(3):
                                x, y, r, b = bounds(require(root, package, "ibs_dialog_field"))
                                if r > x and b - y >= 96:
                                    break
                                # Short screens: the field starts below the fold; scroll the dialog to it.
                                top = bounds(require(root, package, "ibs_dialog_actions"))[1]
                                adb("shell", "input", "swipe", str(width//2), str(top-50),
                                    str(width//2), str(top//4), "600")
                                root = snapshot(name + "-scrolled", required)
                            x, y, r, b = bounds(require(root, package, "ibs_dialog_field"))
                            adb("shell", "input", "tap", str((x+r)//2), str((y+b)//2))
                            sleep(2)
                            top = keyboard(adb("shell", "dumpsys", "window"),
                                           adb("shell", "dumpsys", "input_method"))
                            if top == "fullscreen":
                                # Android edits in its own full screen; Back closes it and keeps the dialog.
                                report(f"PASS {name}-keyboard NOTE Android full screen keyboard editor")
                                adb("shell", "input", "keyevent", "4")
                                snapshot(name + "-keyboard", required)
                            else:
                                root = snapshot(name + "-keyboard", required)
                                for finding in keyboard_findings(root, package, height, top):
                                    report(f"FAILED {name}-keyboard {finding}")
                        if scenario == "signed-out":
                            name = prefix + "account"
                            target = require(root, package, "ibs_nav_account")
                            x, y, r, b = bounds(target)
                            if target.get("enabled") != "true" or r <= x or b <= y:
                                raise ValueError("Account unavailable")
                            adb("shell", "input", "tap", str((x+r)//2), str((y+b)//2))
                            snapshot(name, ("ibs_account",))
                            name = prefix + "returned"
                            adb("shell", "input", "keyevent", "4")
                            snapshot(name, HOME)
                    except Exception as error:
                        report(f"FAILED {name} {error}")
    finally:
        restore(adb, original, report)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--serial")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--package", default=QA, help="Non-QA packages only support normal launch and account")
    parser.add_argument("--activity", help="Activity class, defaults to the package launcher")
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--inject-failure", action="store_true",
                        help="Self-test: fail on purpose. Emulator: demand a missing identifier")
    parser.add_argument("--only", help="Only run sizes whose capture prefix starts with this, e.g. 320dp-100-")
    args = parser.parse_args()
    if not args.self_test:
        if not args.output or not re.fullmatch(r"emulator-\d+", args.serial or ""):
            parser.error("Provide --serial emulator-N and --output, or --self-test")
        if not re.fullmatch(r"\w+(?:\.\w+)+", args.package) or (
                args.activity and not re.fullmatch(r"[\w.]+", args.activity)):
            parser.error("Invalid package or activity")
    if args.output:
        args.output.mkdir(parents=True, exist_ok=True)
        checks = args.output / "checks.txt"
        checks.write_text("", encoding="utf-8")
    failed = False

    def report(line):
        nonlocal failed
        failed |= line.startswith("FAILED")
        line = " ".join(line.splitlines())
        if args.output:
            with checks.open("a", encoding="utf-8") as log:
                print(line, file=log)
        print(line, flush=True)

    try:
        if args.self_test:
            self_test(args.inject_failure, report)
        else:
            run(args, report)
    except (Exception, KeyboardInterrupt) as error:
        report(f"FAILED {type(error).__name__} {error}")
    return int(failed)


if __name__ == "__main__":
    raise SystemExit(main())
