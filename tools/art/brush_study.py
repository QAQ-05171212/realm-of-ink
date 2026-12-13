"""Generate an original Y-up brush mesh in metres, with a separate UV seam."""
import argparse
from collections import Counter
from math import cos, isfinite, sin, sqrt, tau
from pathlib import Path


MATERIALS = {
    "Bristle": (0.18, 0.13, 0.105),
    "Lacquer": (0.08, 0.28, 0.22),
    "Bronze": (0.62, 0.45, 0.23),
    "Vermilion": (0.58, 0.18, 0.12),
    "Jade": (0.31, 0.52, 0.40),
}

# Ring height and radius in metres; the last field colors the following strip.
PROFILE = [
    (0.000, 0.0008, "Bristle"), (0.019, 0.0060, "Bristle"),
    (0.052, 0.0140, "Bristle"), (0.091, 0.0220, "Bristle"),
    (0.126, 0.0250, "Bristle"), (0.154, 0.0200, "Bristle"),
    (0.166, 0.0185, "Bronze"), (0.169, 0.0220, "Bronze"),
    (0.177, 0.0220, "Vermilion"), (0.183, 0.0190, "Vermilion"),
    (0.208, 0.0190, "Bronze"), (0.211, 0.0210, "Bronze"),
    (0.218, 0.0210, "Bronze"), (0.223, 0.0165, "Lacquer"),
    (0.252, 0.0155, "Lacquer"), (0.410, 0.0128, "Lacquer"),
    (0.580, 0.0135, "Lacquer"), (0.654, 0.0140, "Bronze"),
    (0.660, 0.0165, "Bronze"), (0.668, 0.0165, "Vermilion"),
    (0.684, 0.0155, "Vermilion"), (0.688, 0.0180, "Bronze"),
    (0.692, 0.0180, "Jade"), (0.705, 0.0200, "Jade"),
    (0.720, 0.0185, "Jade"), (0.736, 0.0120, "Jade"),
    (0.741, 0.0040, "Jade"),
]


def brush(segments, length):
    vertices, uv, triangles = [], [], []
    scale = length / PROFILE[-1][0]
    uv_stride = segments + 1
    for y, radius, material in PROFILE:
        bend = 0.004 * max(0.0, 1 - y / 0.166) ** 2
        for j in range(segments):
            a = tau * j / segments
            grooves = 1 + 0.035 * cos(7 * a + 16 * y) if material == "Bristle" else 1
            vertices.append(((bend + radius * grooves * cos(a)) * scale, y * scale,
                             radius * grooves * sin(a) * scale))
        uv.extend((j / segments, y / PROFILE[-1][0]) for j in range(uv_stride))

    for ring, (_, _, material) in enumerate(PROFILE[:-1]):
        for j in range(segments):
            next_j = (j + 1) % segments
            lower = ring * segments
            upper = lower + segments
            lower_uv = ring * uv_stride
            upper_uv = lower_uv + uv_stride
            a = (lower + j, lower_uv + j)
            b = (upper + j, upper_uv + j)
            c = (upper + next_j, upper_uv + j + 1)
            d = (lower + next_j, lower_uv + j + 1)
            triangles.extend(((material, (a, b, c)), (material, (a, c, d))))

    for ring in (0, len(PROFILE) - 1):
        y, _, material = PROFILE[ring]
        center = (len(vertices), len(uv))
        vertices.append((0.004 * scale if ring == 0 else 0, y * scale, 0))
        uv.append((0.5, 0.5))
        for j in range(segments):
            angle = tau * j / segments
            uv.append((0.5 + 0.45 * cos(angle), 0.5 + 0.45 * sin(angle)))
        for j in range(segments):
            k = (j + 1) % segments
            a = (ring * segments + j, center[1] + 1 + j)
            b = (ring * segments + k, center[1] + 1 + k)
            triangles.append((material, (center, a, b) if ring == 0 else (center, b, a)))

    normals = [[0.0, 0.0, 0.0] for _ in vertices]
    edges = Counter()
    volume = 0.0
    for _, face in triangles:
        ids = [v for v, _ in face]
        a, b, c = [vertices[v] for v in ids]
        ab = [b[i] - a[i] for i in range(3)]
        ac = [c[i] - a[i] for i in range(3)]
        normal = (ab[1]*ac[2] - ab[2]*ac[1], ab[2]*ac[0] - ab[0]*ac[2], ab[0]*ac[1] - ab[1]*ac[0])
        if not any(normal):
            raise ValueError("Degenerate triangle")
        volume += sum(a[i] * normal[i] for i in range(3)) / 6
        for vertex in ids:
            for i in range(3):
                normals[vertex][i] += normal[i]
        edges.update(tuple(sorted((ids[j], ids[(j + 1) % 3]))) for j in range(3))

    if volume <= 0 or any(count != 2 for count in edges.values()):
        raise ValueError("Expected a closed mesh with outward winding")
    for n in normals:
        size = sqrt(sum(component * component for component in n))
        for i in range(3):
            n[i] /= size
    return vertices, uv, normals, triangles


def export_obj(path, mesh):
    vertices, uv, normals, triangles = mesh
    path.parent.mkdir(parents=True, exist_ok=True)
    mtl = path.with_suffix(".mtl")
    material_blocks = [
        f"newmtl {name}\nKd {rgb[0]} {rgb[1]} {rgb[2]}\nKa 0.16 0.16 0.16"
        for name, rgb in MATERIALS.items()
    ]
    mtl.write_text("\n\n".join(material_blocks) + "\n", encoding="ascii", newline="\n")
    with path.open("w", encoding="ascii", newline="\n") as stream:
        stream.write(f"# Realm of Ink brush study, Y up, metres\nmtllib {mtl.name}\no BrushStudy\n")
        stream.writelines(f"v {x:.8f} {y:.8f} {z:.8f}\n" for x, y, z in vertices)
        stream.writelines(f"vt {u:.8f} {v:.8f}\n" for u, v in uv)
        stream.writelines(f"vn {x:.8f} {y:.8f} {z:.8f}\n" for x, y, z in normals)
        last = None
        for material, face in triangles:
            if material != last:
                stream.write(f"usemtl {material}\n")
                last = material
            stream.write("f " + " ".join(f"{v+1}/{t+1}/{v+1}" for v, t in face) + "\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--segments", type=int, default=32)
    parser.add_argument("--length", type=float, default=PROFILE[-1][0])
    parser.add_argument("--output", type=Path, default=Path("artifacts/art/brush-study.obj"))
    args = parser.parse_args()
    if not 16 <= args.segments <= 128 or not isfinite(args.length) or not 0.1 <= args.length <= 2:
        parser.error("Use 16–128 segments and a length of 0.1–2 metres.")
    mesh = brush(args.segments, args.length)
    export_obj(args.output, mesh)
    print(f"{len(mesh[0])} vertices, {len(mesh[3])} triangles, {len(MATERIALS)} materials, {args.length:g} m tall")


if __name__ == "__main__":
    main()
