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
    parser.add_argument("--aapt", type=Path, help="SDK aapt executable to verify both landscape orientations")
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
