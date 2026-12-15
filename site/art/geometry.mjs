import * as T from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

export const TAU = Math.PI * 2;
export function seeded(seed = 1924) {
  let state = seed >>> 0;
  return () => { state = (Math.imul(state, 1664525) + 1013904223) >>> 0; return state / 4294967296; };
}

export function sweep(points, radius = .1, segments = 32, sides = 8) {
  const curve = new T.CatmullRomCurve3(points.map(p => new T.Vector3(...p)));
  if (typeof radius === 'number') return new T.TubeGeometry(curve, segments, radius, sides, false);
  const frames = curve.computeFrenetFrames(segments, false), vertices = [], uv = [], indices = [];
  for (let i = 0; i <= segments; i++) {
    const t = i / segments, p = curve.getPointAt(t), r = radius(t);
    for (let j = 0; j <= sides; j++) {
      const angle = j / sides * TAU;
      const v = p.clone().addScaledVector(frames.normals[i], r * Math.cos(angle)).addScaledVector(frames.binormals[i], r * Math.sin(angle));
      vertices.push(v.x, v.y, v.z); uv.push(j / sides, t);
      if (i < segments && j < sides) {
        const a = i * (sides + 1) + j, b = a + sides + 1;
        indices.push(a, a + 1, b, a + 1, b + 1, b);
      }
    }
  }
  const geometry = new T.BufferGeometry();
  geometry.setAttribute('position', new T.Float32BufferAttribute(vertices, 3));
  geometry.setAttribute('uv', new T.Float32BufferAttribute(uv, 2));
  geometry.setIndex(indices); geometry.computeVertexNormals(); return geometry;
}

export function roofPoint(u, v, width, depth, rise, side) {
  const x = (u - .5) * width;
  return new T.Vector3(x, rise * (1 - v) ** 1.65 + .38 * Math.min(1, width / 6) * Math.abs(2 * u - 1) ** 6 * v ** 2, side * v * depth / 2);
}

export function roofSurface(width, depth, rise, side, columns = 30, rows = 12) {
  const vertices = [], uv = [], indices = [];
  for (let j = 0; j <= rows; j++) for (let i = 0; i <= columns; i++) {
    const p = roofPoint(i / columns, j / rows, width, depth, rise, side);
    vertices.push(p.x, p.y, p.z); uv.push(i / columns * width / 3, j / rows * depth / 3);
    if (i < columns && j < rows) {
      const a = j * (columns + 1) + i, b = a + columns + 1;
      if (side > 0) indices.push(a, b, a + 1, a + 1, b, b + 1);
      else indices.push(a, a + 1, b, a + 1, b + 1, b);
    }
  }
  const geometry = new T.BufferGeometry();
  geometry.setAttribute('position', new T.Float32BufferAttribute(vertices, 3));
  geometry.setAttribute('uv', new T.Float32BufferAttribute(uv, 2)); geometry.setIndex(indices);
  geometry.computeVertexNormals(); return geometry;
}

export function archShape(width, height, inset = 0) {
  const w = width / 2 - inset, h = height - inset;
  const shape = new T.Shape(); shape.moveTo(-w, inset); shape.lineTo(w, inset); shape.lineTo(w, h - w);
  shape.absarc(0, h - w, w, 0, Math.PI, false); shape.lineTo(-w, inset); return shape;
}

export function kit(materials, name) {
  const root = new T.Group(); root.name = name;
  const staticParts = new Map(), instances = new Map();
  const cube = new T.BoxGeometry(1, 1, 1), sphere = new T.SphereGeometry(1, 16, 12), quaternion = new T.Quaternion();
  const matrix = new T.Matrix4(), position = new T.Vector3(), scale = new T.Vector3();
  function transform(x, y, z, sx, sy, sz, rx, ry, rz) {
    quaternion.setFromEuler(new T.Euler(rx, ry, rz)); position.set(x, y, z); scale.set(sx, sy, sz);
    return matrix.compose(position, quaternion, scale);
  }
  function mesh(geometry, material, x = 0, y = 0, z = 0, sx = 1, sy = 1, sz = 1, rx = 0, ry = 0, rz = 0, instance = false) {
    const mat = typeof material === 'string' ? materials[material] : material;
    if (!mat) throw new Error('Unknown art material ' + material);
    const m = transform(x, y, z, sx, sy, sz, rx, ry, rz).clone();
    if (instance) {
      const key = geometry.uuid + mat.uuid;
      if (!instances.has(key)) instances.set(key, { geometry, material: mat, matrices: [] });
      instances.get(key).matrices.push(m);
    } else {
      const g = geometry.index ? geometry.toNonIndexed() : geometry.clone();
      if (geometry === cube) {
        const p = g.getAttribute('position'), normal = g.getAttribute('normal'), uv = g.getAttribute('uv');
        for (let i = 0; i < p.count; i++) {
          const nx = Math.abs(normal.getX(i)), ny = Math.abs(normal.getY(i));
          uv.setXY(i, (nx > .5 ? p.getZ(i) * sz : p.getX(i) * sx) / 3, (ny > .5 ? p.getZ(i) * sz : p.getY(i) * sy) / 3);
        }
      }
      g.applyMatrix4(m);
      // Export, merge and shader inputs share the position / normal / UV contract.
      for (const attribute of Object.keys(g.attributes)) if (!['position', 'normal', 'uv'].includes(attribute)) g.deleteAttribute(attribute);
      if (!g.getAttribute('uv')) g.setAttribute('uv', new T.Float32BufferAttribute(new Float32Array(g.getAttribute('position').count * 2), 2));
      if (!staticParts.has(mat)) staticParts.set(mat, []); staticParts.get(mat).push(g);
    }
    return root;
  }
  const box = (mat, x, y, z, w, h, d, ry = 0, rx = 0, rz = 0) => mesh(cube, mat, x, y, z, w, h, d, rx, ry, rz);
  const orb = (mat, x, y, z, w, h = w, d = w) => mesh(sphere, mat, x, y, z, w, h, d);
  const path = (mat, points, radius, segments = 24, sides = 8) => mesh(sweep(points, radius, segments, sides), mat);
  function finish() {
    for (const [material, geometries] of staticParts) {
      const g = mergeGeometries(geometries); if (!g) throw new Error('Art geometry merge failed');
      const object = new T.Mesh(g, material); object.name = name + '_' + material.name;
      object.castShadow = object.receiveShadow = true; root.add(object); geometries.forEach(p => p.dispose());
    }
    for (const { geometry, material, matrices } of instances.values()) {
      const object = new T.InstancedMesh(geometry, material, matrices.length); object.name = name + '_' + material.name + '_instances';
      matrices.forEach((m, i) => object.setMatrixAt(i, m)); object.castShadow = object.receiveShadow = true;
      object.computeBoundingSphere(); root.add(object);
    }
    staticParts.clear(); instances.clear(); return root;
  }
  return { root, mesh, box, orb, path, finish };
}

export function stats(root) {
  let triangles = 0, vertices = 0, meshes = 0, instances = 0, invalid = 0;
  const bounds = new T.Box3().setFromObject(root);
  root.traverse(object => {
    if (!object.isMesh) return;
    meshes++; const count = object.isInstancedMesh ? object.count : 1; instances += count;
    const g = object.geometry, p = g.getAttribute('position'), n = g.getAttribute('normal');
    vertices += p.count * count; triangles += (g.index ? g.index.count : p.count) / 3 * count;
    for (let i = 0; i < p.count; i++) if (![p.getX(i), p.getY(i), p.getZ(i), n?.getX(i), n?.getY(i), n?.getZ(i)].every(Number.isFinite)) invalid++;
  });
  return { name: root.name, vertices, triangles, meshes, instances, invalid, bounds: { min: bounds.min.toArray(), max: bounds.max.toArray() } };
}
