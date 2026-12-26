"""Check the six exported GLBs for playable loops and byte-identical gallery payloads."""
import argparse
import base64
import gzip
import json
from pathlib import Path
import struct

import numpy as np


def require(valid, message):
    if not valid:
        raise ValueError(message)


def check(data):
    """Verify game-specific invariants beyond generic glTF structure."""
    magic, version, size, length, kind = struct.unpack_from("<4sIII4s", data)
    require((magic, version, size, kind) == (b"glTF", 2, len(data), b"JSON"), "Invalid container")
    body = 28 + length
    require(struct.unpack_from("<I4s", data, body-8) == (size-body, b"BIN\0"), "Invalid buffer")
    scene = json.loads(data[20:20+length])

    def array(i):
        acc = scene["accessors"][i]
        view = scene["bufferViews"][acc["bufferView"]]
        dtype = {5123: "<u2", 5125: "<u4", 5126: "<f4"}[acc["componentType"]]
        offset = body + view["byteOffset"]
        width = {"SCALAR": 1, "VEC3": 3, "VEC4": 4}[acc["type"]]
        buf = np.frombuffer(data, dtype, acc["count"] * width, offset)
        require(buf.nbytes == view["byteLength"] and np.isfinite(buf).all(), "Bad vertex or pose")
        return buf.reshape(-1, width)

    require(len(scene["nodes"]) == len(scene["meshes"]) == 16, "Missing rig geometry")
    require(sum(m.get("alphaMode") == "BLEND" for m in scene["materials"]) == 1, "Canopy material")
    faces = 0
    for mesh in scene["meshes"]:
        for primitive in mesh["primitives"]:
            ix = array(primitive["indices"]).reshape(-1, 3)
            pos = array(primitive["attributes"]["POSITION"])
            n = array(primitive["attributes"]["NORMAL"])
            require(len(pos) == len(n) and ix.max() < len(pos), "Mesh bounds")
            require(np.allclose(np.linalg.norm(n, axis=1), 1, atol=1e-5), "Non-unit normal")
            a, b, c = pos[ix].transpose(1, 0, 2)
            require((np.linalg.norm(np.cross(b-a, c-a), axis=1) > 1e-9).all(), "Collapsed triangle")
            faces += len(ix)
    animation, = scene["animations"]
    rotors, tabs, moving = [], [], set()
    for channel in animation["channels"]:
        sampler = animation["samplers"][channel["sampler"]]
        time, pose = array(sampler["input"]).ravel(), array(sampler["output"])
        node = scene["nodes"][channel["target"]["node"]]
        path = channel["target"]["path"]
        name = node["name"].split(" ", 1)[1]
        moving.add(name)
        require(len(time) == len(pose) == 49 and np.all(np.diff(time) > 0), "Sample clock")
        require(np.isclose(time[0], 0) and np.isclose(time[-1], 360 / 53), "Loop period")
        require(np.allclose(node[path], pose[0]), "Default pose discontinuity")
        if path == "rotation":
            require(np.allclose(np.linalg.norm(pose, axis=1), 1, atol=1e-5), "Quaternion norm")
            require(np.all((pose[1:]*pose[:-1]).sum(axis=1) > .99), "Rotation discontinuity")
            # One full turn changes the quaternion sign while leaving the physical pose unchanged.
            require(np.isclose(abs(pose[0] @ pose[-1]), 1), "Rotation seam")
            if name.startswith("Impeller"):
                rotors.append(np.unwrap(2*np.arctan2(pose[:, 2], pose[:, 3])))
            if name.startswith("Servo tab"):
                tabs.append(np.abs(pose[:, 0]))
        else:
            require(np.allclose(pose[0], pose[-1]), "Scale or translation seam")
    require({"Steering yoke", "Flight suit"} <= moving and any("Pilot /" in n for n in moving),
            "Missing pilot animation")
    require(len(rotors) == 2 and np.allclose(rotors[0], -rotors[1], atol=1e-5) and
            np.isclose(abs(rotors[0][-1]-rotors[0][0]), 2*np.pi), "Rotor direction or speed")
    require(len(tabs) == 2 and all(t.max() > .09 for t in tabs) and
            np.allclose(tabs[0], tabs[1][::-1], atol=1e-5), "Asymmetric trim actuation")
    return faces


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("models", type=Path)
    parser.add_argument("gallery", type=Path)
    args = parser.parse_args()
    source = args.gallery.read_text("utf-8")
    manifest, _ = json.JSONDecoder().raw_decode(source.split("const fleet = ", 1)[1])
    require(len(manifest) == len({boat["code"] for boat in manifest}) == 6, "Incomplete fleet")
    for boat in manifest:
        filename = f"TB-{boat['code']}-{boat['english']}.glb"
        require(Path(filename).name == filename and "/" not in filename and "\\" not in filename,
                "Unexpected GLB name")
        data = (args.models / filename).read_bytes()
        require(gzip.decompress(base64.b64decode(boat["payload"], validate=True)) == data,
                f"Stale gallery entry {filename}")
        print(filename, check(data), "triangles, rig loop and offline payload OK")


if __name__ == "__main__":
    main()
