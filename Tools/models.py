"""Convert ModelExport's six sampled Unity rigs to self-contained, animated glTF 2.0 files."""
import argparse
import json
import struct
from pathlib import Path

import numpy as np

VERTEX = np.dtype([("p", "<f4", 3), ("n", "<f4", 3), ("c", "u1", 4)])
# Vertex alpha identifies finishes in Lacquer.shader. It is not an opacity channel.
FINISHES = {
    0: ("Rubber", .02, .72), 26: ("Carbon", .24, .34), 60: ("Titanium", .78, .26),
    88: ("Ceramic", .16, .25), 115: ("Lacquer", .21, .2), 151: ("Pilot visor", .48, .13),
    180: ("Instrument glass", .34, .17), 222: ("Jet core", .13, .28), 245: ("LED", .05, .33),
}


def linear(rgb):
    """Map paint samples to the linear primaries used by glTF vertex colours."""
    v = rgb.astype(np.float32) / 255
    return np.where(v <= .04045, v / 12.92, ((v + .055) / 1.055) ** 2.4)


def padded(data, pad=b"\0"):
    return data + pad * (-len(data) % 4)


class Model:
    def __init__(self, name):
        self.binary = bytearray()
        self.materials = {}
        self.clip = dict(name="Flight check", samplers=[], channels=[])
        self.doc = dict(asset=dict(version="2.0", generator="Tidebreak"),
                        scene=0, scenes=[dict(name=name, nodes=[])], meshes=[], nodes=[],
                        materials=[], animations=[self.clip], bufferViews=[], accessors=[])

    def accessor(self, data, kind, target=None, bounds=False):
        """Give each typed array one aligned buffer view, including each animation channel."""
        if not data.size or not np.isfinite(data).all():
            raise ValueError("Empty or non-finite accessor")
        views, accessors = self.doc["bufferViews"], self.doc["accessors"]
        view = dict(buffer=0, byteOffset=len(self.binary), byteLength=data.nbytes)
        if target:
            view["target"] = target
        fmt = {"<u2": 5123, "<u4": 5125, "<f4": 5126}[data.dtype.str]
        item = dict(bufferView=len(views), componentType=fmt, count=len(data), type=kind)
        if bounds:
            item.update(min=np.atleast_1d(data.min(axis=0)).tolist(),
                        max=np.atleast_1d(data.max(axis=0)).tolist())
        self.binary.extend(padded(data.tobytes()))
        views.append(view)
        accessors.append(item)
        return len(accessors) - 1

    def material(self, flag, tint, canopy):
        key = (int(flag), tint, canopy)
        if key not in self.materials:
            name, metal, rough = FINISHES[flag]
            pbr = dict(metallicFactor=metal, roughnessFactor=rough)
            mat = dict(name=name, pbrMetallicRoughness=pbr, doubleSided=True)
            if canopy:
                mat.update(name="Laminated canopy", alphaMode="BLEND", doubleSided=False)
                pbr.update(baseColorFactor=[.18, .45, .68, .44], metallicFactor=.09)
            elif tint:
                mat.update(emissiveFactor=linear(np.array(tint)).tolist())
            self.materials[key] = len(self.doc["materials"])
            self.doc["materials"].append(mat)
        return self.materials[key]

    def mesh(self, name, vertices, faces):
        """Mirror the forward axis and reverse winding together. Split by finish and LED tint."""
        if faces.max() >= len(vertices):
            raise ValueError(f"Bad face in {name}")
        vertices["p"][:, 2] *= -1
        normals = vertices["n"]
        normals[:, 2] *= -1
        normals /= np.linalg.norm(normals, axis=1, keepdims=True)
        colors = vertices["c"]
        flags = colors[faces, 3]
        if np.any(flags[:, 1:] != flags[:, :1]):
            raise ValueError(f"Mixed materials within a triangle in {name}")
        tags = colors[faces[:, 0]].copy()
        tags[flags[:, 0] < 222, :3] = 0
        primitives = []
        for tag in np.unique(tags, axis=0):
            flag = int(tag[3])
            tint = tuple(map(int, tag[:3])) if flag >= 222 else ()
            canopy = name == "Laminated canopy"
            group = faces[np.all(tags == tag, axis=1)][:, [0, 2, 1]]
            ix, local = np.unique(group.ravel(), return_inverse=True)
            attrs = dict(POSITION=self.accessor(vertices["p"][ix], "VEC3", 34962, True),
                         NORMAL=self.accessor(normals[ix], "VEC3", 34962))
            if not canopy:
                attrs["COLOR_0"] = self.accessor(linear(colors[ix, :3]), "VEC3", 34962)
            indices = local.astype("<u2" if len(ix) <= 65_535 else "<u4")
            primitives.append(dict(attributes=attrs, material=self.material(flag, tint, canopy),
                                   indices=self.accessor(indices, "SCALAR", 34963)))
        j = len(self.doc["nodes"])
        self.doc["scenes"][0]["nodes"].append(j)
        self.doc["nodes"].append(dict(mesh=j, name=f"{j:02d} {name}"))
        self.doc["meshes"].append(dict(name=name, primitives=primitives))

    def animate(self, poses, seconds):
        """Use sampled transforms in the same common space as the original rig pivots."""
        time = self.accessor(np.linspace(0, seconds, len(poses), dtype="<f4"), "SCALAR", bounds=True)
        poses[:, :, [2, 3, 4]] *= -1
        q = poses[:, :, 3:7]
        q /= np.linalg.norm(q, axis=2, keepdims=True)
        for a, b in zip(q, q[1:]):
            b[np.sum(a*b, axis=1) < 0] *= -1
        for j, node in enumerate(self.doc["nodes"]):
            for k, end, name in ((0, 3, "translation"), (3, 7, "rotation"), (7, 10, "scale")):
                samples = poses[:, j, k:end]
                node[name] = samples[0].tolist()
                if np.allclose(samples, samples[0], atol=1e-6):
                    continue
                values = self.accessor(samples, "VEC4" if k == 3 else "VEC3")
                index = len(self.clip["samplers"])
                self.clip["samplers"].append(dict(input=time, output=values, interpolation="LINEAR"))
                self.clip["channels"].append(dict(sampler=index, target=dict(node=j, path=name)))

    def save(self, target):
        self.doc["buffers"] = [dict(byteLength=len(self.binary))]
        meta = padded(json.dumps(self.doc, separators=(",", ":"), allow_nan=False).encode(), b" ")
        with target.open("xb") as f:
            f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(meta) + len(self.binary)))
            for tag, content in ((b"JSON", meta), (b"BIN\0", self.binary)):
                f.write(struct.pack("<I4s", len(content), tag))
                f.write(content)


def convert(source, folder):
    """Read the versioned stream from ModelExport.Dump, rejecting partial captures."""
    model = Model(source.stem)
    count = 0
    with source.open("rb") as f:
        magic, nodes, frames, duration = struct.unpack("<IIIf", f.read(16))
        if magic != 0x54423131 or not nodes or frames < 2 or not duration > 0:
            raise ValueError("Invalid rig header")
        for _ in range(nodes):
            name = f.read(struct.unpack("<I", f.read(4))[0]).decode()
            v, i = struct.unpack("<II", f.read(8))
            vertices = np.fromfile(f, VERTEX, v)
            faces = np.fromfile(f, "<u4", i).reshape(-1, 3)
            model.mesh(name, vertices, faces)
            count += len(faces)
        model.animate(np.fromfile(f, "<f4").reshape(frames, nodes, 10), duration)
    target = folder / (source.stem + ".glb")
    model.save(target)
    print(target.name, nodes, "meshes", count, "triangles", len(model.clip["channels"]), "channels")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("raw", type=Path)
    parser.add_argument("out", type=Path)
    args = parser.parse_args()
    sources = sorted(args.raw.glob("TB-*.meshdata"))
    if len(sources) != 6:
        parser.error("Expected all six rig samples")
    args.out.mkdir(parents=True, exist_ok=True)
    for raw in sources:
        convert(raw, args.out)
