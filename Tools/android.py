"""Stage a mobile-only Unity project and audit its ARM64 Player before distribution."""
import argparse
import json
from pathlib import Path
import re
import shutil
import subprocess
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
LIBS = "lib/arm64-v8a/"
METADATA = "assets/bin/Data/Managed/Metadata/global-metadata.dat"


def stage(destination):
    """Leave desktop build profiles, platform imports and optional plug-ins untouched."""
    destination = Path(destination).resolve()
    if ROOT == destination or ROOT in destination.parents or destination.exists():
        raise ValueError("Choose a new directory outside this project")
    destination.mkdir(parents=True)

    def omit(directory, files):
        rel = Path(directory).relative_to(ROOT).as_posix()
        if rel == "Assets/Plugins":
            return {"macOS", "macOS.meta"}
        if rel == "Assets/Tidebreak/Resources":
            return {"MetalInputs.shader", "MetalInputs.shader.meta"}
        return set()

    for name in ("Assets", "ProjectSettings", "Packages"):
        shutil.copytree(ROOT / name, destination / name, ignore=omit)
    for name in ("manifest.json", "packages-lock.json"):
        path = destination / "Packages" / name
        data = json.loads(path.read_text(encoding="utf-8"))
        for plugin in ("amd", "nvidia"):
            data["dependencies"].pop("com.unity.modules." + plugin, None)
        path.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print("Android project ready", destination)


def check_orientation(apk, aapt):
    """Inspect the final merged manifest. ActivityInfo.SCREEN_ORIENTATION_SENSOR_LANDSCAPE is 6."""
    output = subprocess.check_output([str(aapt), "dump", "xmltree", str(apk), "AndroidManifest.xml"])
    activity = next((body for body in re.split(rb"\n\s*E: activity\s+\(", output)
                     if b"com.unity3d.player.UnityPlayerGameActivity" in body), b"")
    orientation = re.search(rb"android:screenOrientation\([^)]*\)=\(type 0x10\)(0x[0-9a-fA-F]+)", activity)
    if not orientation or int(orientation.group(1), 16) != 6:
        raise ValueError("Expected sensorLandscape on the Unity game activity")
    print("Manifest OK, landscape in both directions")


def check_icons(apk, aapt):
    """Read the compiled application icon and every adaptive layer, independent of AAPT file renaming."""
    def dump(*args):
        return subprocess.check_output([str(aapt), "dump", *args]).decode("utf-8", "replace")

    resources = dump("--values", "resources", str(apk))
    if "mipmap/ic_launcher_foreground:" in resources:
        raise ValueError("Default launcher foreground still bundled")

    def entries(name):
        return re.findall(r"resource (0x[0-9a-f]+) [^:\s]+:" + re.escape(name) +
                          r": t=.*\n\s*\(string(?:8|16)\) \"([^\"]+)\"", resources)

    def vector(name):
        parts = entries("drawable/" + name)
        if len(parts) != 1:
            raise ValueError("Expected one density-independent " + name)
        ident, path = parts[0]
        body = dump("xmltree", str(apk), path)
        if "E: vector " not in body or "0x42d80000" not in body:
            raise ValueError("Expected a 108 dp vector layer")
        return ident, body

    sails, foreground = vector("tide_sails")
    sea, background = vector("tide_sea")
    paths = re.findall(r'android:pathData\([^)]*\)="([^"]+)"', foreground)
    if len(paths) != 4 or "0xffe1ff41" not in foreground or "0xff0d395a" not in background:
        raise ValueError("Incorrect sail or sea artwork")
    points = [(float(x), float(y)) for path in paths for x, y in re.findall(r"[ML]([\d.]+),([\d.]+)", path)]
    if len(points) < 12 or any((x - 54)**2 + (y - 54)**2 > 33**2 for x, y in points):
        raise ValueError("Sail tips outside the adaptive icon safe circle")

    manifest = dump("xmltree", str(apk), "AndroidManifest.xml")
    layers = set()
    for ident, path in entries("mipmap/app_icon"):
        if not re.search(r"android:icon\([^)]*\)=@" + ident, manifest):
            raise ValueError("App does not use the checked icon")
        body = dump("xmltree", str(apk), path)
        if "E: vector " in body:  # Optional fallback below API 26.
            continue
        def ref(layer):
            match = re.search(r"E: " + layer + r" .*\n\s*A: android:drawable\([^)]*\)=@(0x[0-9a-f]+)", body)
            return match[1] if match else None
        if ref("foreground") != sails or ref("background") != sea or ref("monochrome") not in (None, sails):
            raise ValueError("Adaptive icon layers are incorrect")
        layers.add(ref("monochrome") == sails)
    if layers != {True, False}:
        raise ValueError("Missing the standard or themed icon")
    print("Launcher OK, standard and themed masks, 66 dp safe circle")


def check(apk, version):
    """Check Player contents without extracting or executing any code from the package."""
    with ZipFile(apk) as package:
        failed = package.testzip()
        if failed:
            raise ValueError("APK CRC failure in " + failed)
        names = set(package.namelist())
        for required in ("AndroidManifest.xml", "classes.dex", METADATA, "assets/bin/Data/data.unity3d",
                         LIBS + "libil2cpp.so", LIBS + "libunity.so"):
            if required not in names:
                raise ValueError("Missing APK entry " + required)
        for entry in names:
            if (entry.startswith("lib/") and not entry.startswith(LIBS)) or entry.lower().endswith(
                    (".dll", ".dylib", ".pdb", ".bundle")) or any(
                        tag in entry.lower() for tag in ("nvidia", "dlss", "tidemetal", "metalfx")):
                raise ValueError("Unexpected platform payload " + entry)
        metadata = package.read(METADATA)
        for token in (b"AndroidGraphics", b"Tidebreak", version.encode("ascii")):
            if token not in metadata:
                raise ValueError("Missing mobile code or LAN version " + repr(token))
        for token in (b"MetalBridge", b"MetalPresentation", b"TideMetal", b"NVUnityPlugin",
                      b"WindowsDisplay", b"nvngx_dlss"):
            if token in metadata:
                raise ValueError("Desktop integration in Android code " + repr(token))
    print("Android ARM64", version, "IL2CPP, CRC and platform payload OK")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    action = parser.add_mutually_exclusive_group(required=True)
    action.add_argument("--stage", type=Path, help="New Android project directory")
    action.add_argument("--check", type=Path, help="APK built by Pipeline.BuildAndroid")
    parser.add_argument("--aapt", type=Path, help="SDK aapt executable to verify orientation and launcher icons")
    args = parser.parse_args()
    if args.aapt and not args.check:
        parser.error("--aapt requires --check")
    if args.stage:
        stage(args.stage)
    else:
        from package import VERSION
        check(args.check, VERSION)
        if args.aapt:
            check_orientation(args.check, args.aapt)
            check_icons(args.check, args.aapt)
