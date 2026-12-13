import './style.css';
import * as T from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { basis, horizontalHit, orbit, project, rayAt, unproject } from './space.mjs';

const byId = id => document.getElementById(id);
const app = byId('app');
const canvas = byId('space');
const status = byId('status');
const RADIANS = Math.PI / 180;
const workY = .19;

function runLab() {
  const renderer = new T.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
  renderer.setPixelRatio(Math.min(devicePixelRatio, 1.7));
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = T.PCFShadowMap;
  renderer.shadowMap.autoUpdate = false;
  renderer.toneMapping = T.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.03;

  const scene = new T.Scene();
  scene.background = new T.Color(0x172923);
  scene.fog = new T.FogExp2(0x172923, .023);
  const standard = (color, roughness = .62, metalness = 0) => new T.MeshStandardMaterial({ color, roughness, metalness });
  const stone = standard(0x345a52);
  const brass = standard(0xb68a51, .35, .4);
  const pale = standard(0xd2bd95, .71);
  const brick = standard(0xb86b55, .67);
  const jade = standard(0x527868, .39, .22);
  const gridColor = 0x86b6a0;
  const highlight = 0xf5c871;
  const globalFloor = new T.Mesh(new T.PlaneGeometry(160, 160), standard(0x22332c, .93));
  globalFloor.rotation.x = -Math.PI / 2;
  globalFloor.position.y = -.62;
  globalFloor.receiveShadow = true;
  scene.add(globalFloor);

  function mesh(geometry, material, x, y, z) {
    const object = new T.Mesh(geometry, material);
    object.position.set(x, y, z);
    object.castShadow = true;
    object.receiveShadow = true;
    scene.add(object);
    return object;
  }
  function base(width, depth, height, y, material) {
    const shape = new T.Shape();
    const x = width / 2, z = depth / 2, r = .29;
    shape.moveTo(-x + r, -z);
    shape.lineTo(x - r, -z);
    shape.quadraticCurveTo(x, -z, x, -z + r);
    shape.lineTo(x, z - r);
    shape.quadraticCurveTo(x, z, x - r, z);
    shape.lineTo(-x + r, z);
    shape.quadraticCurveTo(-x, z, -x, z - r);
    shape.lineTo(-x, -z + r);
    shape.quadraticCurveTo(-x, -z, -x + r, -z);
    const geometry = new T.ExtrudeGeometry(shape, { depth: height, bevelEnabled: true, bevelThickness: .038, bevelSize: .07, bevelSegments: 3 });
    const object = mesh(geometry, material, 0, y, 0);
    object.rotation.x = -Math.PI / 2;
  }
  base(9.5, 7.65, .32, -.58, standard(0x313a32));
  base(9.33, 7.52, .055, -.25, brass);
  base(9.02, 7.22, .32, -.19, stone);

  const segments = [];
  for (let x = -4.2; x <= 4.21; x += .42) segments.push(x, workY, -3.4, x, workY, 3.4);
  for (let z = -3.36; z <= 3.37; z += .42) segments.push(-4.2, workY, z, 4.2, workY, z);
  const gridGeo = new T.BufferGeometry().setAttribute('position', new T.Float32BufferAttribute(segments, 3));
  scene.add(new T.LineSegments(gridGeo, new T.LineBasicMaterial({ color: gridColor, transparent: true, opacity: .30 })));

  // The small red, stone and jade solids are fixed spatial targets for the lab.
  const targetStone = standard(0x526359, .83);
  for (const [x, z, height, material] of [[-2.7,-1.65,1.15,brick], [0,-1.86,1.64,pale], [2.6,-1.6,1.38,jade]]) {
    mesh(new RoundedBoxGeometry(1.17,.17,1.17,3,.045), targetStone, x, workY + .07, z);
    mesh(new RoundedBoxGeometry(.98,.07,.98,3,.022), brass, x, workY + .174, z);
    if (material === pale) {
      mesh(new T.CylinderGeometry(.32, .43, height, 8), material, x, workY + height / 2 + .20, z);
      mesh(new T.CylinderGeometry(.21, .325, .17, 8), brass, x, workY + height + .27, z);
    } else {
      const block = mesh(new RoundedBoxGeometry(.72, height, .72, 4, .065), material, x, workY + height / 2 + .2, z);
      block.rotation.y = .31;
      const cap = mesh(new RoundedBoxGeometry(.76,.09,.76,3,.023), brass, x, workY + height + .22, z);
      cap.rotation.y = .31;
    }
  }

  const accent = new T.MeshBasicMaterial({ color: highlight, side: T.DoubleSide });
  const dot = mesh(new T.SphereGeometry(.069, 16, 12), accent, 0, workY + .085, 0);
  const ring = mesh(new T.RingGeometry(.27, .304, 64), accent, 0, workY + .024, 0);
  ring.rotation.x = -Math.PI / 2;
  dot.castShadow = ring.castShadow = false;
  const pickedRay = new T.Line(new T.BufferGeometry(), new T.LineBasicMaterial({ color: highlight, transparent: true, opacity: .9 }));
  scene.add(pickedRay);

  const reference = { ...basis([-3.85, 3.75, 1.94], [.2, .12, -.35]), ortho: false,
    tangent: Math.tan(26 * RADIANS), halfHeight: 2.8, aspect: 1.45, near: .45, far: 6.65 };
  const probe = new T.Group();
  scene.add(probe);
  const uvCorners = [[-1,-1],[1,-1],[1,1],[-1,1]];
  const lines = [];
  const near = uvCorners.map(uv => unproject(reference, uv, reference.near));
  const far = uvCorners.map(uv => unproject(reference, uv, reference.far));
  for (let i = 0; i < 4; ++i) {
    const next = (i + 1) % 4;
    lines.push(...near[i], ...near[next], ...far[i], ...far[next], ...near[i], ...far[i]);
  }
  const wire = new T.BufferGeometry().setAttribute('position', new T.Float32BufferAttribute(lines, 3));
  probe.add(new T.LineSegments(wire, new T.LineBasicMaterial({ color: 0xbce8ca, transparent: true, opacity: .59 })));
  const referenceNode = new T.Mesh(new T.SphereGeometry(.116, 16, 12), new T.MeshBasicMaterial({ color: 0xabefd3 }));
  referenceNode.position.fromArray(reference.eye);
  probe.add(referenceNode);

  const sun = new T.DirectionalLight(0xffe0a7, 2.65);
  sun.position.set(3, 8, 3);
  sun.castShadow = true;
  sun.shadow.mapSize.set(1024, 1024);
  sun.shadow.normalBias = .038;
  Object.assign(sun.shadow.camera, { left: -7, right: 7, top: 8, bottom: -8, far: 26 });
  const rim = new T.DirectionalLight(0x9acdc3, 1.18);
  rim.position.set(-7, 6, -5);
  scene.add(sun, rim, new T.HemisphereLight(0xcbd9ce, 0x4c4d30, 1.87));

  const perspective = new T.PerspectiveCamera(41, 1, .18, 55);
  const orthographic = new T.OrthographicCamera(-1, 1, 1, -1, .18, 55);
  const pivot = [-.91, .51, .65];
  let yaw = .63, pitch = .66, radius = 14.8, mode = 'perspective', pressed = null, needsRender = true;
  let selected = [0, workY, .7];
  let camera = perspective;
  let frame;

  function syncCamera() {
    camera = mode === 'orthographic' ? orthographic : perspective;
    const aspect = canvas.clientWidth / Math.max(canvas.clientHeight, 1);
    const eye = orbit(yaw, pitch, radius, pivot);
    const verticalFov = aspect < .85 ? 52 : 41;
    const tangent = Math.tan(verticalFov * RADIANS / 2);
    const halfHeight = radius * tangent;
    if (camera.isPerspectiveCamera) {
      camera.aspect = aspect;
      camera.fov = verticalFov;
    } else {
      camera.left = -halfHeight * aspect;
      camera.right = halfHeight * aspect;
      camera.top = halfHeight;
      camera.bottom = -halfHeight;
    }
    camera.position.fromArray(eye);
    camera.lookAt(...pivot);
    camera.updateProjectionMatrix();
    camera.updateMatrixWorld();
    frame = { ...basis(eye, pivot), aspect, tangent, halfHeight, ortho: camera.isOrthographicCamera,
      near: camera.near, far: camera.far };
    needsRender = true;
  }

  function select(point) {
    selected = point;
    if (!point) {
      dot.visible = ring.visible = pickedRay.visible = false;
      byId('point').textContent = byId('error').textContent = '—';
      return;
    }
    dot.visible = ring.visible = true;
    pickedRay.visible = probe.visible;
    dot.position.set(point[0], workY + .075, point[2]);
    ring.position.set(point[0], workY + .025, point[2]);
    pickedRay.geometry.dispose();
    pickedRay.geometry = new T.BufferGeometry().setFromPoints([new T.Vector3(...reference.eye), new T.Vector3(...point)]);
    byId('point').textContent = point.map(n => n.toFixed(2)).join(', ') + ' m';
    updateError();
    needsRender = true;
  }

  function updateError() {
    if (!selected) return;
    const custom = project(frame, selected);
    if (!custom) { byId('error').textContent = '—'; return; }
    const native = new T.Vector3(...selected).project(camera);
    const dx = (custom[0] - native.x) * canvas.clientWidth / 2;
    const dy = (custom[1] - native.y) * canvas.clientHeight / 2;
    const error = Math.hypot(dx, dy);
    byId('error').textContent = error.toFixed(4) + ' px';
    app.dataset.pixelError = String(error);
  }

  function resize() {
    renderer.setSize(app.clientWidth, Math.max(app.clientHeight, 1), false);
    syncCamera();
    updateError();
  }

  function pick(event) {
    const bounds = canvas.getBoundingClientRect();
    const uv = [2 * (event.clientX - bounds.left) / bounds.width - 1,
      1 - 2 * (event.clientY - bounds.top) / bounds.height];
    const hit = horizontalHit(rayAt(frame, uv), workY);
    if (!hit || Math.abs(hit[0]) > 4.36 || Math.abs(hit[2]) > 3.49) {
      status.textContent = '点击标定台上的网格取点';
      return;
    }
    app.dataset.picks = String(Number(app.dataset.picks ?? 0) + 1);
    status.textContent = '交点已标示在工作平面';
    select(hit);
  }

  canvas.addEventListener('pointerdown', event => {
    if (!event.isPrimary || event.button !== 0) return;
    pressed = { id: event.pointerId, x: event.clientX, y: event.clientY, yaw, pitch, moving: false };
    canvas.setPointerCapture(event.pointerId);
  });
  canvas.addEventListener('pointermove', event => {
    if (pressed?.id !== event.pointerId) return;
    const [dx, dy] = [event.clientX - pressed.x, event.clientY - pressed.y];
    pressed.moving ||= Math.hypot(dx, dy) > 5;
    if (!pressed.moving) return;
    app.dataset.dragging = 'true';
    yaw = pressed.yaw - dx * .007;
    pitch = Math.max(.24, Math.min(1.39, pressed.pitch + dy * .006));
    app.dataset.orbit = String(yaw);
    syncCamera();
    updateError();
  });
  canvas.addEventListener('pointerup', event => {
    if (pressed?.id !== event.pointerId) return;
    if (!pressed.moving) pick(event);
    pressed = null;
    app.dataset.dragging = 'false';
  });
  canvas.addEventListener('lostpointercapture', () => { pressed = null; app.dataset.dragging = 'false'; });
  canvas.addEventListener('wheel', event => {
    event.preventDefault();
    radius = Math.max(5.8, Math.min(19, radius * Math.exp(event.deltaY * .0012)));
    syncCamera();
    updateError();
  }, { passive: false });

  function switchProjection(next) {
    mode = next;
    app.dataset.mode = mode;
    byId('perspective').setAttribute('aria-pressed', String(mode === 'perspective'));
    byId('orthographic').setAttribute('aria-pressed', String(mode === 'orthographic'));
    byId('mode').textContent = mode === 'perspective' ? '透视' : '正交';
    syncCamera();
    updateError();
  }

  function reset() {
    [yaw,pitch,radius] = [.63,.66,14.8];
    probe.visible = true;
    byId('frustum').setAttribute('aria-pressed', 'true');
    app.dataset.orbit = String(yaw);
    app.dataset.picks = '0';
    switchProjection('perspective');
    select([0, workY, .7]);
    status.textContent = '画面误差以 Three.js 相机为参照';
  }

  byId('perspective').addEventListener('click', () => switchProjection('perspective'));
  byId('orthographic').addEventListener('click', () => switchProjection('orthographic'));
  byId('frustum').addEventListener('click', () => {
    probe.visible = !probe.visible;
    byId('frustum').setAttribute('aria-pressed', String(probe.visible));
    pickedRay.visible = probe.visible && Boolean(selected);
    needsRender = true;
  });
  byId('reset').addEventListener('click', reset);
  window.addEventListener('resize', resize);
  canvas.addEventListener('webglcontextlost', () => { status.textContent = '图形连接已中断，请刷新页面。'; });

  resize();
  reset();
  renderer.shadowMap.needsUpdate = true;
  renderer.render(scene, camera);
  app.dataset.ready = 'true';
  function draw() {
    if (needsRender) {
      renderer.render(scene, camera);
      needsRender = false;
    }
    requestAnimationFrame(draw);
  }
  requestAnimationFrame(draw);
}

try {
  runLab();
} catch (error) {
  status.textContent = '请在支持 WebGL 2 的浏览器中开启图形加速后重试。';
  console.error(error);
}
