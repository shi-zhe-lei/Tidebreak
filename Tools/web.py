"""Wrap one uncompressed Unity Web build for a LAN host and offline browsers."""
import argparse
import base64
import json
from pathlib import Path
import shutil

EXTENSIONS = ("loader.js", "framework.js", "wasm", "data")


def export(source, dest, offline):
    """Keep the LAN allowlist independent of the Unity build directory's name."""
    page = Path(__file__).with_name("web.html").read_text(encoding="utf-8")
    licences = Path(__file__).resolve().parents[1] / "ThirdParty"
    credits = "\n".join(p.read_text(encoding="utf-8") for p in sorted(licences.glob("*-OFL.txt")))
    page = page.replace("</body>", '<script type="text/plain" id="type-credits">\n' + credits + "\n</script>\n</body>")
    raw = source / "Build"
    loaders = list(raw.glob("*.loader.js"))
    if len(loaders) != 1:
        raise ValueError("Expected a single loader in Build")
    name = loaders[0].name.removesuffix(".loader.js")
    output = dest / "Build"
    output.mkdir(parents=True, exist_ok=True)
    data = []
    for ext in EXTENSIONS:
        path = raw / (name + "." + ext)
        target = output / ("Tidebreak." + ext)
        if path.resolve() != target.resolve():
            shutil.copyfile(path, target)
        if offline:
            data.append(base64.b64encode(target.read_bytes()).decode("ascii"))
    (dest / "index.html").write_text(page, encoding="utf-8")
    if offline:
        offline.parent.mkdir(parents=True, exist_ok=True)
        offline.write_text(page.replace("/*@PAYLOAD@*/null", json.dumps(data)), encoding="utf-8")
        print("Offline bytes", offline.stat().st_size)
    print("LAN files ready", len(EXTENSIONS) + 1)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("dest", type=Path)
    parser.add_argument("--offline", type=Path)
    args = parser.parse_args()
    export(args.source, args.dest, args.offline)
