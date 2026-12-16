import * as T from 'three';
import { seeded, TAU } from './geometry.mjs';

export const colors = {
  tower:0x0e1431,pane:0x4271b3,desk:0xffcf82,glass:0x14283d,ion:0x00f7ff,pulse:0xff3366,bronze:0x317973,porcelain:0xe4aa8b,ear:0xaf6555,sclera:0xdcc2af,lash:0x21171d,amber:0x573020,
  lip:0xa56353,rose:0xc48269,smile:0x6c3232,hair:0x121423,silk:0x1d2232, brick:0x9e5541, stone:0xc5b9a2, jade:0x244e49, gold:0xc9a364, wood:0x352a24,
  dark:0x152b2d, leaf:0x426452, moss:0x5c6c45, red:0xa7362b, bone:0xdac9a0, robe:0x244a51,
  cloth:0x172e38, skin:0xd1a080, scale:0x315d58, rock:0x7e8c86, ivory:0xe8dec7, glow:0xffcf83 };

function textures(kind) {
  const size = 512, random = seeded(1924 + kind.length * 31), canvas = document.createElement('canvas');
  canvas.width = canvas.height = size; const ctx = canvas.getContext('2d'), data = ctx.createImageData(size, size), height = new Float32Array(size * size);
  const palette = kind === 'brick' ? [158,88,65] : kind === 'stone' ? [159,161,145] : kind === 'wood' ? [82,69,51] : kind === 'jade' ? [53,88,78] : kind === 'scale' ? [76,113,101] : kind === 'rock' ? [70,83,79] : [182,161,121];
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const row = Math.floor(y / 32), bx = (x + (row % 2) * 32) % 64, by = y % 32;
    const stoneX = (x + Math.floor(y / 128) % 2 * 64) % 128, stoneY = y % 128;
    const grain = random() * 18 - 9, waves = Math.sin(x * .09 + Math.sin(y * .018) * 2);
    let value = grain, h = grain * .002;
    if (kind === 'brick') {
      const mortar = bx < 2 || by < 2;
      value += mortar ? -43 : Math.sin(Math.floor((x + row % 2 * 32) / 64) * 48 + row * 7) * 17;
      h += mortar ? -.5 : Math.sin(x * .07) * .025;
    } else if (kind === 'stone') {
      const seam = stoneX < 2 || stoneY < 2;
      value += seam ? -64 : Math.sin(Math.floor((x + row % 2 * 64) / 128) * 7 + Math.floor(y / 128) * 9) * 15;
      value += Math.sin(x * .035 + y * .021) * 7; h += seam ? -.65 : .05 * waves;
    } else if (kind === 'wood') {
      value += waves * 18 + Math.sin(x * .8 + Math.sin(y * .025)) * 5; h += waves * .17;
    } else if (kind === 'jade') {
      value += Math.sin(x * .13) * 7 + Math.sin(y * .01) * 6; h += Math.sin(x * .13) * .07;
    } else if (kind === 'scale') {
      const sy = y % 48 / 48, sx = ((x + Math.floor(y / 48) % 2 * 24) % 48 - 24) / 24;
      const seam = Math.abs(sy - (.23 + Math.sqrt(Math.max(0, 1 - sx * sx)) * .55));
      value += seam < .035 ? 53 : -6; h += seam < .045 ? .45 : 0;
    } else if (kind === 'rock') {
      const strata=Math.sin(x*.026+Math.sin(y*.031)*1.7),fine=Math.sin(x*.19+y*.073+Math.sin(y*.021)*3);
      const fissure=Math.abs(Math.sin(x*.022+y*.033+Math.sin(y*.017)*2.1))<.028;
      value+=strata*9+fine*4-(fissure?18:0);h+=strata*.08+fine*.045-(fissure?.22:0);
    } else { value += Math.sin(x * .16) * 5; h += Math.sin(x * .16) * .04; }
    const i = (y * size + x) * 4;
    for (let c = 0; c < 3; c++) data.data[i + c] = T.MathUtils.clamp(palette[c] + value, 0, 255);
    data.data[i + 3] = 255; height[y * size + x] = h;
  }
  ctx.putImageData(data, 0, 0);
  const normalCanvas = document.createElement('canvas'); normalCanvas.width = normalCanvas.height = size;
  const normalContext = normalCanvas.getContext('2d'), normalData = normalContext.createImageData(size, size);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const dx = height[y * size + (x + 1) % size] - height[y * size + (x + size - 1) % size];
    const dy = height[(y + 1) % size * size + x] - height[(y + size - 1) % size * size + x];
    const v = new T.Vector3(-dx * 1.6, -dy * 1.6, 1).normalize(), i = (y * size + x) * 4;
    normalData.data[i] = (v.x * .5 + .5) * 255; normalData.data[i + 1] = (v.y * .5 + .5) * 255;
    normalData.data[i + 2] = (v.z * .5 + .5) * 255; normalData.data[i + 3] = 255;
  }
  normalContext.putImageData(normalData, 0, 0);
  const map = new T.CanvasTexture(canvas), normalMap = new T.CanvasTexture(normalCanvas);
  map.colorSpace = T.SRGBColorSpace;
  for (const texture of [map, normalMap]) { texture.wrapS = texture.wrapT = T.RepeatWrapping; texture.anisotropy = 4; texture.name = kind + (texture === map ? '_color' : '_normal'); }
  return { map, normalMap };
}

export function makeMaterials(textured = true) {
  const materials = {};
  for (const [name, color] of Object.entries(colors)) {
    const metal = name === 'gold', ceramic = name === 'jade' || name === 'scale';
    const material = new T.MeshStandardMaterial({ name, color, roughness:metal ? .36 : ceramic ? .38 : name === 'stone' ? .69 : .86, metalness:metal ? .76 : ceramic ? .18 : 0 });
    if (textured && ['brick', 'stone', 'wood', 'jade', 'scale', 'robe', 'rock'].includes(name)) {
      Object.assign(material, textures(name)); material.color.setHex(0xffffff); material.normalScale.set(.65, .65);
    }
    materials[name] = material;
  }
  for(const m of [materials.ion,materials.pulse]){
    m.emissive.copy(m.color);m.emissiveIntensity=2.1;m.toneMapped=false;
  }
  materials.desk.emissive.setHex(0xffac53);materials.desk.emissiveIntensity=.62;
  materials.pane.emissive.setHex(0x3085ce);
  materials.glow.emissive.setHex(0xffb751); materials.glow.emissiveIntensity = 2.4; materials.glow.toneMapped = false;
  materials.eye = new T.MeshStandardMaterial({ name:'eye', color:0xb6e8cf, emissive:0x63bfa2, emissiveIntensity:1.6, roughness:.15 });
  materials.window = new T.MeshStandardMaterial({ name:'window', color:0x192c2d, emissive:0xd99948, emissiveIntensity:.28, metalness:.25, roughness:.29 });
  materials.water = new T.MeshPhysicalMaterial({ name:'water', color:0x315d59, metalness:.33, roughness:.2, transparent:true, opacity:.9, clearcoat:.5 });
  materials.leaf.side = T.DoubleSide;
  materials.canopy = new T.MeshStandardMaterial({name:'canopy',color:0x6e8b57,roughness:.96,side:T.DoubleSide,alphaTest:.38});
  if(textured){
    const canvas=document.createElement('canvas');canvas.width=canvas.height=512;const ctx=canvas.getContext('2d'),random=seeded(5151);
    for(let i=0;i<900;i++){
      const a=random()*TAU,r=Math.sqrt(random()),x=256+Math.cos(a)*r*235,y=256+Math.sin(a)*r*191;
      const tone=60+Math.floor(random()*100);ctx.fillStyle=`rgb(${tone*.7},${tone},${tone*.55})`;
      ctx.beginPath();ctx.ellipse(x,y,3+random()*7,1.5+random()*3,random()*TAU,0,TAU);ctx.fill();
    }
    const map=new T.CanvasTexture(canvas);map.colorSpace=T.SRGBColorSpace;map.name='canopy_color';materials.canopy.map=map;materials.canopy.color.setHex(0xffffff);
  }
  materials.stone.color.multiplyScalar(.74);
  return materials;
}

export function calligraphy(text, { width = 1024, height = 256, color = '#d2b377', background = '#203332', size = 112 } = {}) {
  const canvas = document.createElement('canvas'); canvas.width = width; canvas.height = height;
  const ctx = canvas.getContext('2d');
  if (background) { ctx.fillStyle = background; ctx.fillRect(0, 0, width, height); ctx.strokeStyle = color; ctx.lineWidth = 3; ctx.strokeRect(14, 14, width - 28, height - 28); ctx.lineWidth = 1; ctx.strokeRect(22, 22, width - 44, height - 44); }
  ctx.fillStyle = color; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.font = `${size}px STKaiti,KaiTi,'Noto Serif CJK SC',serif`;
  ctx.fillText(text, width / 2, height / 2 + size * .04, width - 60);
  const texture = new T.CanvasTexture(canvas); texture.colorSpace = T.SRGBColorSpace;
  return new T.MeshBasicMaterial({ name:'inscription_' + text, map:texture, transparent:!background, depthWrite:Boolean(background), side:T.DoubleSide, toneMapped:false });
}

export function leafGeometry() {
  const shape = new T.Shape(); shape.moveTo(0, 0); shape.bezierCurveTo(.7, .5, .9, 1.1, 0, 1.8); shape.bezierCurveTo(-.8, 1.1, -.6, .4, 0, 0);
  const geometry = new T.ShapeGeometry(shape, 3); geometry.rotateX(-Math.PI / 2); return geometry;
}

export function featherGeometry(length = 2) {
  const shape = new T.Shape(); shape.moveTo(0, 0); shape.bezierCurveTo(.3, length * .3, .22, length * .9, 0, length); shape.bezierCurveTo(-.16, length * .75, -.24, length * .3, 0, 0);
  const geometry = new T.ExtrudeGeometry(shape, { depth:.045, bevelEnabled:true, bevelSize:.03, bevelThickness:.025, bevelSegments:1, steps:1, curveSegments:5 });
  geometry.rotateX(Math.PI / 2); return geometry;
}
