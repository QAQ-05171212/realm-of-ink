import * as T from 'three';
import garden from './kangle.webp';

function paintedTexture(size, paint) {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = size;
  paint(canvas.getContext('2d'), size);
  const texture = new T.CanvasTexture(canvas);
  texture.colorSpace = T.SRGBColorSpace;
  texture.anisotropy = 4;
  return texture;
}

export function masonry(rows) {
  return paintedTexture(512, (ctx, size) => {
    ctx.fillStyle = '#595348';
    ctx.fillRect(0, 0, size, size);
    const height = size / rows;
    const width = size / (rows === 1 ? 3 : 6);
    for (let row = 0; row < rows; row++) {
      for (let column = -1; column < size / width; column++) {
        const tone = 172 + Math.floor(Math.random() * 64);
        ctx.fillStyle = `rgb(${tone},${tone},${tone})`;
        ctx.fillRect(width * (column + (row % 2) / 2), row * height, width - 2, height - 2);
      }
    }
    const pixels = ctx.getImageData(0, 0, size, size);
    for (let index = 0; index < pixels.data.length; index += 4) {
      const grain = Math.random() * 57 - 29;
      for (let c = 0; c < 3; c++) pixels.data[index + c] += grain;
    }
    ctx.putImageData(pixels, 0, 0);
  });
}

export function doorPanel() {
  return paintedTexture(512, ctx => {
    ctx.fillStyle = '#672519';
    ctx.fillRect(0, 0, 512, 512);
    ctx.strokeStyle = '#dda860';
    for (const inset of [14, 21, 51, 60]) {
      ctx.lineWidth = inset === 51 ? 6 : 2;
      ctx.strokeRect(inset, inset, 512 - 2 * inset, 512 - 2 * inset);
    }
    ctx.fillStyle = '#371d19';
    ctx.fillRect(68, 68, 376, 376);
    ctx.lineWidth = 4;
    for (let i = 0; i < 8; i++) {
      for (let j = 0; j < 8; j++) {
        ctx.strokeRect(68 + i * 47, 68 + j * 47, 47, 47);
        ctx.strokeRect(80 + i * 47, 80 + j * 47, 23, 23);
      }
    }
    ctx.translate(256, 256);
    ctx.scale(1, .65);
    ctx.fillStyle = '#872f19';
    ctx.beginPath();
    ctx.arc(0, 0, 106, 0, Math.PI * 2);
    ctx.fill();
    ctx.stroke();
    ctx.rotate(Math.PI / 4);
    ctx.strokeRect(-60, -60, 120, 120);
    ctx.strokeRect(-42, -42, 84, 84);
  });
}

export function courtyardView(scene, pawn, finishZ) {
  const panorama = new T.TextureLoader().load(garden);
  panorama.colorSpace = T.SRGBColorSpace;
  panorama.wrapS = T.MirroredRepeatWrapping;
  panorama.repeat.x = -2;
  panorama.offset.x = .74;
  const backdrop = new T.Mesh(new T.CylinderGeometry(31, 31, 55, 96, 1, true),
    new T.MeshBasicMaterial({ map: panorama, side: T.BackSide, toneMapped: false, fog: false }));
  backdrop.position.y = 11;
  scene.add(backdrop);

  const fire = new T.MeshBasicMaterial({ color: 0xfff4bc, toneMapped: false });
  const brass = new T.MeshBasicMaterial({ color: 0xffb449, toneMapped: false });
  const glow = paintedTexture(128, ctx => {
    const gradient = ctx.createRadialGradient(64, 64, 0, 64, 64, 64);
    gradient.addColorStop(0, '#fff');
    gradient.addColorStop(.24, '#ffffff75');
    gradient.addColorStop(1, '#ffffff00');
    ctx.fillStyle = gradient;
    ctx.fillRect(0, 0, 128, 128);
  });
  function aura(parent, x, y, z, size, color) {
    const sprite = new T.Sprite(new T.SpriteMaterial({
      map: glow, color, blending: T.AdditiveBlending, depthWrite: false, toneMapped: false,
    }));
    sprite.scale.setScalar(size);
    sprite.position.set(x, y, z);
    parent.add(sprite);
    return sprite;
  }
  for (const side of [-1, 1]) {
    for (const z of [-4.6, -.55, 5.05])
      aura(scene, side * 3.15, .97, z, 1.65, 0xff9b32);
  }

  const guide = new T.Group();
  pawn.add(guide);
  guide.add(new T.Mesh(new T.OctahedronGeometry(.155), fire));
  aura(guide, 0, 0, 0, 1.2, 0xffa93d);
  const orbit = new T.TorusGeometry(.31, .012, 8, 64);
  for (let i = 0; i < 3; i++) {
    const ring = new T.Mesh(orbit, i === 0 ? fire : brass);
    ring.rotation.set(.38, i * Math.PI / 3, .5);
    guide.add(ring);
  }
  const portal = new T.Group();
  portal.position.set(0, 1.22, finishZ);
  scene.add(portal);
  for (const radius of [1.04, 1.12]) {
    const ring = new T.Mesh(orbit, radius > 1.1 ? brass : fire);
    ring.scale.set(radius / .31, radius / .31, .38);
    portal.add(ring);
  }
  aura(portal, 0, 0, 0, 4, 0x3cffe2);

  const petals = new T.InstancedMesh(new T.CircleGeometry(1, 7),
    new T.MeshBasicMaterial({ color: 0xf34419, side: T.DoubleSide }), 380);
  const petal = new T.Object3D();
  for (let i = 0; i < petals.count; i++) {
    const x = (i % 2 ? 1 : -1) * (1 + 3.2 * Math.random());
    petal.position.set(x, .09, Math.random() * 15 - 7);
    petal.rotation.set(-Math.PI / 2, 0, Math.random() * Math.PI);
    petal.scale.set(.035 + Math.random() * .06, .028, 1);
    petal.updateMatrix();
    petals.setMatrixAt(i, petal.matrix);
  }
  scene.add(petals);

  const motes = new T.BufferGeometry();
  const positions = new Float32Array(900 * 3);
  for (let i = 0; i < positions.length; i += 3) {
    positions[i] = Math.random() * 18 - 9;
    positions[i + 1] = Math.random() * 7;
    positions[i + 2] = Math.random() * 24 - 12;
  }
  motes.setAttribute('position', new T.BufferAttribute(positions, 3));
  const sparks = new T.Points(motes, new T.PointsMaterial({
    color: 0xffcf71, size: .065, map: glow, transparent: true, depthWrite: false, toneMapped: false,
  }));
  scene.add(sparks);
  const daylight = new T.Color(0xffecd2);
  const twilight = new T.Color(0x558ece);
  return (time, blend, open) => {
    backdrop.material.color.copy(daylight).lerp(twilight, blend);
    guide.position.y = .62 + .08 * Math.sin(time * 2.4);
    guide.rotation.set(time * .6, time, .32);
    portal.visible = open;
    sparks.position.set(.4 * Math.sin(time), .42 * Math.cos(time * .7), 0);
    sparks.material.size = .07 + blend * .05;
  };
}
