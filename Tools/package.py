"""Create local, portable Tidebreak folders and ZIPs without the Unity editor or its caches."""
import argparse
import hashlib
from pathlib import Path
import plistlib
import shutil
import stat
import struct
import tempfile
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

from web import export

REPO = Path(__file__).resolve().parents[1]
VERSION = "1.13.0"
MAC_NAME = "Tidebreak-macOS-Universal"
WINDOWS_NAME = "Tidebreak-Windows-x64"


def executable(path):
    """zipfile on Windows would otherwise discard the execute bit required by macOS."""
    return "MacOS" in path.parts or path.suffix in (".dylib", ".bundle", ".exe", ".sh") or path.name == "mono"


def validate_bundle(app):
    """Check a dual-architecture binary and property list without invoking a Mac executable."""
    contents = app / "Contents"
    props = plistlib.loads((contents / "Info.plist").read_bytes())
    binary = contents / "MacOS" / props["CFBundleExecutable"]
    with binary.open("rb") as stream:
        magic, count = struct.unpack(">II", stream.read(8))
        if magic not in (0xcafebabe, 0xcafebabf) or count != 2:
            raise ValueError("A universal macOS Player is required")
        size = 20 if magic == 0xcafebabe else 32
        cpu = {struct.unpack(">I", stream.read(size)[:4])[0] for _ in range(count)}
    if cpu != {0x01000007, 0x0100000c}:
        raise ValueError("Missing Intel x64 or Apple silicon code")
    if not props.get("NSLocalNetworkUsageDescription"):
        raise ValueError("The network purpose message was not included")
    if not (contents / "Resources/Data/Managed/Tidebreak.dll").is_file():
        raise ValueError("Missing Tidebreak scenes or runtime")
    if props.get("CFBundleShortVersionString") != VERSION:
        raise ValueError("Unexpected macOS version")
    resources = plistlib.loads((contents / "_CodeSignature/CodeResources").read_bytes())
    checked = 0
    native = 1
    for path, item in resources["files2"].items():
        file = contents / path
        if not file.is_file() or contents.resolve() not in file.resolve().parents:
            raise ValueError("Missing app resource " + path)
        if "hash2" in item:
            if hash_file(file) != item["hash2"].hex():
                raise ValueError("Changed app resource " + path)
            checked += 1
        if "cdhash" in item:
            with file.open("rb") as stream:
                magic, count = struct.unpack(">II", stream.read(8))
                if magic not in (0xcafebabe, 0xcafebabf) or count != 2:
                    raise ValueError("Missing native slice " + path)
                size = 20 if magic == 0xcafebabe else 32
                parts = {struct.unpack(">I", stream.read(size)[:4])[0] for _ in range(count)}
                if parts != cpu:
                    raise ValueError("Wrong embedded architecture " + path)
                native += 1
    print("Mac bundle", props["CFBundleIdentifier"], "Intel x64 + arm64", props["LSMinimumSystemVersion"])
    print("Mac resources verified", checked, "universal executables", native)
    return binary.relative_to(app)


def portable_windows(player, output):
    """Collect only known Player components, leaving Unity's developer backup outside the archive."""
    if (player / "Tidebreak.exe").read_bytes()[:2] != b"MZ":
        raise ValueError("Expected a Windows executable")
    for name in ("Tidebreak.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe",
                 "dstorage.dll", "dstoragecore.dll", "AMDUnityPlugin.dll", "NVUnityPlugin.dll",
                 "nvngx_dlss.dll", "D3D12", "MonoBleedingEdge", "Tidebreak_Data"):
        source = player / name
        if source.is_dir():
            shutil.copytree(source, output / name)
        elif source.is_file():
            shutil.copyfile(source, output / name)
        elif name in ("Tidebreak.exe", "UnityPlayer.dll", "MonoBleedingEdge", "Tidebreak_Data"):
            raise FileNotFoundError(source)
    if not (output / "Tidebreak_Data/Managed/Tidebreak.dll").is_file():
        raise ValueError("Missing Windows runtime")


def archive(folder, executable_path=None):
    """Deterministic path order and permissions, with CRC verification on the result."""
    target = folder.with_suffix(".zip")
    with ZipFile(target, "x", ZIP_DEFLATED, compresslevel=6) as z:
        for source in sorted(folder.rglob("*")):
            if source.is_dir():
                continue
            rel = source.relative_to(folder.parent)
            if source.is_symlink() or source.suffix.lower() in (".log", ".pdb", ".tmp", ".ulf"):
                raise ValueError("Unexpected release file " + str(rel))
            info = ZipInfo(rel.as_posix())
            info.create_system = 3
            info.external_attr = (stat.S_IFREG | (0o755 if executable(rel) else 0o644)) << 16
            info.compress_type = ZIP_DEFLATED
            with source.open("rb") as src, z.open(info, "w") as dest:
                shutil.copyfileobj(src, dest, 1 << 20)
    with ZipFile(target) as z:
        bad = z.testzip()
        if bad:
            raise ValueError("Bad archive entry " + bad)
        if executable_path:
            item = z.getinfo(executable_path.relative_to(folder.parent).as_posix())
            if not (item.external_attr >> 16) & 0o111:
                raise ValueError("The Mac executable lost its execute bit")
    print(target.name, target.stat().st_size, "bytes, CRC pass")
    return target


def hash_file(path):
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def docs(folder):
    shutil.copytree(REPO / "ThirdParty", folder / "ThirdParty")
    for name in ("Play.md", "Play.en.md", "Graphics.md", "Graphics.en.md"):
        # Keep the player guides offline. Only links to source files need the public repository.
        text = (REPO / name).read_text(encoding="utf-8")
        for source in ("Assets/", "Tools/"):
            text = text.replace("](" + source, "](https://github.com/shi-zhe-lei/Tidebreak/blob/main/" + source)
        (folder / name).write_text(text, encoding="utf-8", newline="\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--web", type=Path, required=True, help="Uncompressed Unity Web output")
    parser.add_argument("--windows", type=Path, help="Directory containing Tidebreak.exe")
    parser.add_argument("--mac", type=Path, help="Universal Tidebreak.app")
    parser.add_argument("--android", type=Path, help="Signed ARM64 Android APK")
    parser.add_argument("--out", type=Path, required=True, help="New, empty destination")
    args = parser.parse_args()
    if args.out.exists() and any(args.out.iterdir()):
        raise FileExistsError("Use a fresh output directory")
    args.out.mkdir(parents=True, exist_ok=True)
    offline = args.out / "Tidebreak-Offline.html"
    artefacts = [offline]
    if args.android:
        from android import check
        check(args.android, VERSION)
        mobile = args.out / "Tidebreak-Android-arm64.apk"
        shutil.copyfile(args.android, mobile)
        artefacts.append(mobile)
    docs(args.out)
    with tempfile.TemporaryDirectory(prefix="tidebreak-") as scratch:
        web = Path(scratch) / "Web"
        export(args.web, web, offline)
        if args.windows:
            win = args.out / WINDOWS_NAME
            win.mkdir()
            portable_windows(args.windows, win)
            docs(win)
            shutil.copytree(web, win / "Web")
            artefacts.append(archive(win))
        if args.mac:
            binary = validate_bundle(args.mac)
            destination = Path(scratch) / MAC_NAME
            app = destination / "Tidebreak.app"
            shutil.copytree(args.mac, app)
            docs(destination)
            shutil.copytree(web, destination / "Web")
            packed = archive(destination, app / binary)
            local = args.out / packed.name
            shutil.copyfile(packed, local)
            artefacts.append(local)
    checksums = "".join(f"{hash_file(f)}  {f.name}\n" for f in artefacts)
    (args.out / "SHA256SUMS.txt").write_text(checksums, encoding="ascii")
    print("Tidebreak", VERSION, "packaging complete")


if __name__ == "__main__":
    main()
