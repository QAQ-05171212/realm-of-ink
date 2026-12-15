import * as T from 'three';
import { kit, roofPoint, roofSurface, archShape, seeded, TAU } from './geometry.mjs';
import { leafGeometry, calligraphy } from './materials.mjs';

const tile = new T.CylinderGeometry(.115, .115, 1, 7, 1, true, 0, Math.PI);
tile.rotateX(Math.PI / 2);
tile.name = 'CeramicRoofTile';
const column = new T.CylinderGeometry(.13, .18, 1, 12);
const leaf = leafGeometry();

export function roof(k, x, y, z, width, depth, rise, angle = 0, tiled = true) {
  const c = Math.cos(angle), s = Math.sin(angle);
  const point = p => [x + p.x * c + p.z * s, y + p.y, z - p.x * s + p.z * c];
  for (const side of [-1, 1]) {
    k.mesh(roofSurface(width, depth, rise, side), 'jade', x, y, z, 1, 1, 1, 0, angle);
    const eave = Array.from({length:21}, (_, i) => point(roofPoint(i / 20, 1, width, depth, rise, side)));
    k.path('gold', eave, .055, 28, 6);
    if (tiled) {
      const columns = Math.ceil(width / .38), rows = Math.ceil(depth / .95);
      for (let u = 0; u <= columns; u++) for (let v = 0; v < rows; v++) {
        const p = roofPoint(u / columns, (v + .5) / rows, width, depth, rise, side), pos = point(p);
        const p1 = roofPoint(u / columns, Math.min(1, (v + 1) / rows), width, depth, rise, side);
        const p0 = roofPoint(u / columns, v / rows, width, depth, rise, side);
        const slope = Math.atan2(p1.y - p0.y, side * (p1.z - p0.z));
        // Tiles share a mesh and receive their curved roof transforms through instancing.
        const m = new T.Matrix4().makeRotationY(angle).multiply(new T.Matrix4().makeRotationX(-side * slope));
        const rotation = new T.Euler().setFromRotationMatrix(m);
        k.mesh(tile, 'jade', pos[0], pos[1] + .05, pos[2], 1, 1, depth / (2 * rows) + .05, rotation.x, rotation.y, rotation.z, true);
      }
    }
  }
  const ridge = [-.5, -.32, 0, .32, .5].map(u => point(new T.Vector3(u * width, rise + .06 + .34 * Math.min(1, width / 6) * Math.abs(u * 2) ** 5, 0)));
  k.path('gold', ridge, .1, 30, 8);
  for (const side of [-1, 1]) {
    const end = new T.Vector3(side * width / 2, rise + .1 + .3 * Math.min(1, width / 6), 0), p = point(end);
    const finial = .06 * Math.min(2, width / 3);
    k.orb('gold', p[0], p[1] + finial, p[2], finial, finial * 1.5, finial);
  }
}

function windowArch(k, x, y, z, width = .82, height = 1.75) {
  const outer = archShape(width + .21, height + .12), inner = archShape(width, height, .04);
  // Window recesses, stone surrounds and timber mullions remain separate material surfaces.
  k.mesh(new T.ExtrudeGeometry(outer, {depth:.14,bevelEnabled:false,curveSegments:10}), 'stone', x, y, z - .08);
  k.mesh(new T.ShapeGeometry(inner, 10), 'window', x, y + .025, z - .105, 1, 1, 1, 0, Math.PI);
  k.box('wood', x, y + height * .45, z - .135, .055, height * .9, .045);
  k.box('wood', x, y + height * .4, z - .14, width, .045, .05);
  k.box('stone', x, y - .035, z - .02, width + .3, .13, .29);
}

export function buildHuaishi(materials, { signage = true } = {}) {
  const k = kit(materials, 'HuaishiHall');
  k.box('stone', 0, .25, 0, 29.5, .5, 11.4);
  for (let i = 0; i < 5; i++) k.box('stone', 0, .055 + i * .075, -6.1 + i * .3, 10.5 - i * .08, .11 + i * .15, .7);
  for (const side of [-1, 1]) {
    const x = side * 7.3;
    k.box('brick', x, 5.7, 0, 4.4, 10.8, 6.8);
    k.box('stone', x, .78, 0, 4.75, .85, 7.1);
    for (const height of [2.7, 5.75, 8.6, 10.9]) k.box('stone', x, height, 0, 4.6, .17, 7);
    for (const dx of [-1.95, 1.95]) {
      k.box('brick', x + dx, 5.3, -3.55, .38, 9.9, .55);
      k.box('stone', x + dx, 9.9, -3.58, .5, .2, .64);
      k.mesh(new T.ConeGeometry(.3, .72, 4), 'stone', x + dx, 10.4, -3.58, 1, 1, 1, 0, Math.PI / 4);
    }
    for (let floor = 0; floor < 3; floor++) for (const dx of [-.91, .91]) windowArch(k, x + dx, 1.08 + floor * 2.92, -3.43, .85, 1.95);
    roof(k, x, 11.1, 0, 5.65, 8.25, 2.4);
    const wingX = side * 12.1;
    k.box('brick', wingX, 2.8, .65, 5.3, 5, 7.9);
    k.box('stone', wingX, .75, .65, 5.6, .45, 8.2);
    for (let floor = 0; floor < 2; floor++) for (const dx of [-1.62, 0, 1.62]) windowArch(k, wingX + dx, 1 + floor * 2.3, -3.33, 1, 1.65);
    roof(k, wingX, 5.35, .65, 6.3, 9.5, 2.3);
  }
  k.box('brick', 0, 4.2, 1.4, 10.4, 7.8, 6.3);
  roof(k, 0, 8.15, 1.4, 11.8, 8.3, 2.4);
  k.box('wood', 0, 2.35, -1.81, 3, 3.6, .21);
  for (const x of [-1.08, -.36, .36, 1.08]) {
    k.box('gold', x, 2.35, -1.95, .055, 3.36, .07);
    for (let y = 1; y < 4; y += .44) k.box('gold', x, y, -1.99, .64, .034, .07);
  }
  k.box('stone', 0, 5.65, -3.3, 10.5, .35, 2.7);
  for (const x of [-4.45, -2.2, 2.2, 4.45]) {
    k.mesh(column, 'stone', x, 3.1, -4.15, 1.1, 5, 1.1);
    k.box('stone', x, .67, -4.15, .65, .3, .65); k.box('stone', x, 5.45, -4.15, .68, .25, .68);
    k.box('brick', x, 6.16, -3.5, .36, .6, 1.8);
  }
  for (const x of [-3.7, -1.85, 0, 1.85, 3.7]) windowArch(k, x, 6.38, -1.81, 1.05, 1.3);
  roof(k, 0, 5.87, -3.5, 11.25, 3.85, 1.25);
  for (const side of [-1, 1]) for (let i = 0; i < 12; i++) {
    const x = side * (5.2 + i * .77); k.mesh(column, 'stone', x, 1.1, -5.35, .4, 1.1, .4);
  }
  for (const side of [-1, 1]) k.box('stone', side * 9.2, 1.72, -5.35, 8.2, .13, .26);
  const root = k.finish();
  if (signage) {
    const sign = new T.Mesh(new T.PlaneGeometry(3.5, .88), calligraphy('怀 士 堂', {size:132}));
    sign.rotation.y = Math.PI; sign.position.set(0, 5.6, -4.88); root.add(sign);
    const plaque = new T.Mesh(new T.PlaneGeometry(1.9, .44), calligraphy('康 樂 園', {size:120}));
    plaque.rotation.y = Math.PI; plaque.position.set(0, 7.22, -2.04); root.add(plaque);
  }
  root.userData.art = { units:'meters', reference:'https://wgb.sysu.edu.cn/article/194', interpretation:'Original architectural interpretation; dimensions adapted for gameplay.' };
  return root;
}

export function buildGate(materials, label = '学 · 思 · 行') {
  const k = kit(materials, 'KangleyuanGate');
  for (const side of [-1, 1]) {
    const x = side * 2.4;
    k.box('stone', x, .32, 0, .9, .64, 1); k.box('brick', x, 2.27, 0, .58, 3.5, .7);
    k.box('stone', x, 3.5, 0, .8, .2, .9);
    k.box('brick', side * 6, 1.1, .1, 6.5, 2.2, .5);
    k.box('stone', side * 6, .2, -.05, 6.7, .4, .8);
    roof(k, side * 6, 2.25, .1, 6.9, 1.15, .26, 0, false);
    for (let i = 0; i < 6; i++) {
      const px = side * (3.3 + i * 1.1); windowArch(k, px, .82, -.22, .55, 1);
    }
  }
  k.box('wood', 0, 3.75, 0, 5.7, .42, .7);
  for (const x of [-2, -1.33, -.66, 0, .66, 1.33, 2]) k.box('gold', x, 4.1, 0, .14, .24, 1.2, 0, 0, Math.PI / 7);
  roof(k, 0, 4.08, 0, 6.65, 2.5, 1.2);
  const root = k.finish();
  const plaque = new T.Mesh(new T.PlaneGeometry(2.8, .66), calligraphy(label)); plaque.rotation.y = Math.PI; plaque.position.set(0, 3.72, -.42); root.add(plaque);
  return root;
}

export function buildPavilion(materials) {
  const k = kit(materials, 'GardenPavilion'), n = 8;
  for (let i = 0; i < 3; i++) k.mesh(new T.CylinderGeometry(3.5 - i * .16, 3.5 - i * .16, .18, n), 'stone', 0, .09 + i * .18, 0, 1, 1, 1, 0, Math.PI / 8);
  for (let i = 0; i < n; i++) {
    const a = TAU * (i + .5) / n, x = Math.sin(a) * 2.65, z = Math.cos(a) * 2.65;
    k.mesh(column, 'red', x, 2.15, z, 1, 3.2, 1); k.orb('gold', x, 3.7, z, .2, .12, .2);
    if (i !== 3) k.box('wood', x, .95, z, 2.1, .15, .3, a + Math.PI / 2);
  }
  const vertices = [], uv = [], indices = [], rows = 12;
  for (let j = 0; j <= rows; j++) for (let i = 0; i <= n; i++) {
    const v = j / rows, a = i / n * TAU + Math.PI / 8, r = .08 + 3.8 * v;
    vertices.push(Math.sin(a) * r, 5.7 - 1.7 * v ** .52 + .35 * v ** 6, Math.cos(a) * r); uv.push(i / n * 4, v * 3);
    if (j < rows && i < n) { const a0 = j * (n + 1) + i, b = a0 + n + 1; indices.push(a0, b, a0 + 1, a0 + 1, b, b + 1); }
  }
  const geometry = new T.BufferGeometry(); geometry.setAttribute('position', new T.Float32BufferAttribute(vertices, 3)); geometry.setAttribute('uv', new T.Float32BufferAttribute(uv, 2)); geometry.setIndex(indices); geometry.computeVertexNormals(); k.mesh(geometry, 'jade');
  for (let i = 0; i < n; i++) {
    const a = i / n * TAU + Math.PI / 8;
    k.path('gold', [0, .35, .65, 1].map(v => [Math.sin(a) * (3.8 * v), 5.74 - 1.7 * Math.max(.001, v) ** .52 + .35 * v ** 6, Math.cos(a) * (3.8 * v)]), .065, 25);
  }
  k.mesh(new T.CylinderGeometry(.08, .22, .8, 12), 'gold', 0, 6.04, 0); k.orb('gold', 0, 6.58, 0, .15);
  return k.finish();
}

export function buildBanyan(materials, seed = 1924) {
  const k = kit(materials, 'Banyan_' + seed), random = seeded(seed), cluster = new T.PlaneGeometry(1, 1, 2, 2);
  k.path('wood', [[0,0,0],[.1,1.4,.05],[-.18,3.1,.12],[.15,5.3,-.1]], t => .45 * (1 - t) + .12, 22, 10);
  for (let i = 0; i < 9; i++) {
    const a = i / 9 * TAU + random() * .4, r = 1.9 + random() * 2.2, h = 4.4 + random() * 1.6;
    const x = Math.sin(a) * r, z = Math.cos(a) * r;
    k.path('wood', [[0,1.8,0],[x*.3,3.8,z*.3],[x*.8,h,z*.8],[x,h+.4,z]], t => .19 * (1 - t) + .035, 17, 7);
    for (let j = 0; j < 5; j++) k.mesh(cluster, 'canopy', x + (random() - .5) * 1.3, h + random() * .9, z + (random() - .5) * 1.3, 4.4 + random(), 2.2 + random() * .8, 1, -.2 + random() * .8, j * 1.26, random() * .3, true);
    k.mesh(cluster, 'canopy', x, h + 1, z, 4.3, 3.7, 1, -Math.PI / 2, random() * TAU, 0, true);
    for (let j = 0; j < (i % 3 === 0 ? 2 : 1); j++) {
      const bx = x + (random() - .5) * 1.4, bz = z + (random() - .5) * 1.5;
      k.path('wood', [[bx,h,bz],[bx+.12,h*.65,bz+.13],[bx-.05,.8+random()*2.3,bz+.2]], t => (.045 * (1 - t) + .009), 13, 5);
    }
    for (let j = 0; j < 28; j++) {
      const lx = x + (random() - .5) * 4.6, ly = h + random() * 1.6, lz = z + (random() - .5) * 3.4;
      k.mesh(leaf, i % 3 ? 'leaf' : 'moss', lx, ly, lz, .18, .18, .18, random(), random() * TAU, random(), true);
    }
  }
  for (let i = 0; i < 9; i++) {
    const a = i / 9 * TAU, x = Math.sin(a), z = Math.cos(a);
    k.path('wood', [[0,.35,0],[x*.55,.12,z*.55],[x*1.3,.025,z*1.3]], t => .18 * (1 - t) + .012, 10, 6);
  }
  return k.finish();
}

export function buildLantern(materials) {
  const k = kit(materials, 'GardenLantern');
  k.box('stone', 0, .15, 0, .52, .3, .52); k.box('dark', 0, .78, 0, .14, 1.3, .14);
  k.box('gold', 0, 1.4, 0, .62, .12, .62); k.box('glow', 0, 1.65, 0, .38, .45, .38);
  for (const x of [-.23, .23]) for (const z of [-.23, .23]) k.box('dark', x, 1.66, z, .045, .5, .045);
  roof(k, 0, 1.9, 0, .85, .8, .25, 0, false); return k.finish();
}
