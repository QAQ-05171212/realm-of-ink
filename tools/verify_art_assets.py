"""Validate delivered OBJ data and its manifest, independently of the model generator."""
import hashlib
import argparse
import json
import math
import struct
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
FOLDER = ROOT / 'code/Assets/RealmOfInk/Art/Kangleyuan'


def verify(reproduce=None):
    manifest = json.loads((FOLDER / 'model-manifest.json').read_text(encoding='utf-8'))
    checks = []
    for record in manifest['models']:
        path = FOLDER / record['file']
        data = path.read_bytes()
        assert hashlib.sha256(data).hexdigest() == record['sha256'], path.name
        assert len(data) == record['bytes'], path.name
        positions, normals, uv, faces = [], [], [], []
        for line in data.decode('utf-8').splitlines():
            fields = line.split()
            if not fields:
                continue
            if fields[0] == 'v': positions.append(tuple(map(float, fields[1:])))
            elif fields[0] == 'vn': normals.append(tuple(map(float, fields[1:])))
            elif fields[0] == 'vt': uv.append(tuple(map(float, fields[1:])))
            elif fields[0] == 'f': faces.append([tuple(map(int, token.split('/'))) for token in fields[1:]])
        assert len(positions) == record['vertices']
        assert len(faces) == record['triangles']
        assert all(len(p) == 3 and all(map(math.isfinite, p)) for p in positions)
        assert all(abs(math.sqrt(sum(v*v for v in n))-1) < 2e-5 for n in normals)
        assert all(len(t) == 2 and all(map(math.isfinite, t)) for t in uv)
        for face in faces:
            assert len(face) == 3
            for vertex in face:
                assert len(vertex) == 3
                assert 1 <= vertex[0] <= len(positions)
                assert 1 <= vertex[1] <= len(uv)
                assert 1 <= vertex[2] <= len(normals)
        bounds = [[min(v[i] for v in positions) for i in range(3)], [max(v[i] for v in positions) for i in range(3)]]
        for actual, label in zip(bounds, ['min', 'max']):
            assert all(abs(a-b) < 2e-5 for a, b in zip(actual, record['bounds'][label]))
        checks.append({'file': path.name, 'vertices': len(positions), 'triangles': len(faces), 'valid': True})
    for line in (FOLDER / 'Kangleyuan.mtl').read_text(encoding='utf-8').splitlines():
        fields = line.split()
        if fields and fields[0] in ['map_Kd', 'map_d', 'map_Bump']:
            texture = FOLDER / fields[-1]
            data = texture.read_bytes()
            assert data[:8] == b'\x89PNG\r\n\x1a\n'
            assert struct.unpack_from('>II', data, 16) == (512, 512)
    if reproduce:
        for record in manifest['models']:
            assert (FOLDER / record['file']).read_bytes() == (reproduce / record['file']).read_bytes(), record['file']
        for name in ['Kangleyuan.mtl', 'model-manifest.json','Resources/Kangyuan.bytes']:
            assert (FOLDER / name).read_bytes() == (reproduce / name).read_bytes(), name
    print(json.dumps({'models': checks, 'textures': len(list((FOLDER / 'Textures').glob('*.png')))}, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--reproduce', type=Path)
    verify(parser.parse_args().reproduce)
