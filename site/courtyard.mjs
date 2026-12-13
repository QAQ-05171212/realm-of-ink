import './courtyard.css';
import { courtyardView, doorPanel, masonry } from './courtyard-view.mjs';
import * as T from 'three';
import { basis, horizontalHit, rayAt } from './space.mjs';
import { activate, finishZ, gateOpen, gateZ, move, nearSeal, newTrial, seal, switchWorld, tick, worldMix } from './courtyard-flow.mjs';

const get = id => document.getElementById(id);
const canvas = get('courtyard');
const app = get('game');
const ui = Object.fromEntries(['intro', 'hud', 'finish', 'start', 'replay', 'act', 'shift', 'reset', 'objective', 'world-state', 'seal-label', 'loading'].map(id => [id, get(id)]));
const clamp = (value, low, high) => Math.min(high, Math.max(low, value));

function openCourtyard() {
  const renderer = new T.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
  renderer.setPixelRatio(Math.min(devicePixelRatio, 1.55));
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = T.PCFShadowMap;
  renderer.shadowMap.autoUpdate = false;
  renderer.toneMapping = T.ACESFilmicToneMapping;
  const scene = new T.Scene();
  const daySky = new T.Color(0xf7d6a2);
  const inkSky = new T.Color(0x296393);
  scene.background = daySky.clone();
  scene.fog = new T.Fog(daySky, 13, 34);
  const colors = {
    ground: [0x24463b, 0x082341], brick: [0xb54c30, 0x284d76],
    stone: [0xb9ac93, 0x6898aa], jade: [0x176052, 0x117585],
    dark: [0x142f31, 0x10253d], gold: [0xbf9653, 0xb4bd98],
  };
  const materials = Object.fromEntries(Object.entries(colors).map(([key, [color]]) => [
    key, new T.MeshStandardMaterial({ color, roughness: key === 'gold' ? .37 : .76, metalness: key === 'gold' ? .25 : 0 }),
  ]));
  const boxGeometry = new T.BoxGeometry(1, 1, 1);
  function place(geometry, material, x, y, z, parent = scene) {
    const mesh = new T.Mesh(geometry, material);
    mesh.position.set(x, y, z);
    mesh.castShadow = mesh.receiveShadow = true;
    parent.add(mesh);
    return mesh;
  }
  function box(material, x, y, z, width, height, length, parent) {
    const mesh = place(boxGeometry, material, x, y, z, parent);
    mesh.scale.set(width, height, length);
    return mesh;
  }
  materials.brick.map = masonry(9);
  materials.stone.map = masonry(1);
  box(materials.dark, 0, -.30, .45, 10.2, .54, 17.4);
  box(materials.ground, 0, -.086, .45, 9.42, .18, 16.75);
  for (let i = 0; i < 21; i++) {
    const z = -7.26 + i * .745;
    box(materials.stone, 0, .018, z, 2.94, .06, .714);
    for (const side of [-1, 1])
      box(materials.dark, side * 1.81, .02, z, .62, .08, .714);
  }
  const entrance = new T.Group();
  scene.add(entrance);
  const lamp = new T.MeshBasicMaterial({ color: 0xffce76, toneMapped: false });
  for (const side of [-1, 1]) {
    box(materials.brick, side * 4.47, .46, .45, .37, .92, 16.5);
    box(materials.stone, side * 4.47, .94, .45, .53, .15, 16.5);
    box(materials.brick, side * 3, .86, gateZ, 3.08, 1.72, .34, entrance);
    box(materials.jade, side * 3, 1.76, gateZ, 3.11, .15, .47, entrance);
    box(materials.brick, side * 1.75, 1.15, gateZ, .51, 2.3, .58, entrance);
    box(materials.stone, side * 1.75, .13, gateZ, .68, .26, .73, entrance);
    box(materials.gold, side * 1.75, 2.23, gateZ, .61, .12, .65, entrance);
    for (const z of [-4.6, -0.55, 5.05]) {
      box(materials.stone, side * 3.15, .17, z, .58, .34, .58);
      box(materials.stone, side * 3.15, .54, z, .23, .45, .23);
      box(lamp, side * 3.15, .83, z, .43, .15, .43);
    }
  }
  box(materials.jade, 0, 2.4, gateZ, 4.17, .29, .84, entrance);
  box(materials.gold, 0, 2.54, gateZ, 3.72, .047, .47, entrance);
  const door = new T.MeshStandardMaterial({ map: doorPanel() });
  const gates = [-1, 1].map(sign => box(door, sign * .735, 1.12, gateZ, 1.45, 2.24, .21, entrance));
  for (const side of [-1, 1]) {
    box(materials.gold, side * 3, 1.59, gateZ - .18, 3, .04, .04, entrance);
    box(materials.gold, side * 1.75, .32, gateZ, .59, .045, .65, entrance);
  }
  box(materials.stone, 0, .14, 8.25, 4.4, .28, .8);
  box(materials.brick, 0, .41, 8.49, 4.5, .34, .76);

  const sealLook = new T.MeshStandardMaterial({ color: 0xc48b42, emissive: 0x7a4a17, emissiveIntensity: .27, roughness: .38 });
  const sealMesh = place(new T.CylinderGeometry(.71, .77, .16, 48), sealLook, seal.x, .086, seal.z);
  const haloLook = new T.MeshBasicMaterial({ color: 0xffd996, side: T.DoubleSide });
  const ring = place(new T.RingGeometry(.74, .785, 64), haloLook, seal.x, .171, seal.z);
  const finish = place(new T.RingGeometry(.93, .99, 64), new T.MeshBasicMaterial({ color: 0xb3f3d5, side: T.DoubleSide }), 0, .064, finishZ);
  ring.rotation.x = finish.rotation.x = -Math.PI / 2;
  ring.castShadow = finish.castShadow = false;

  const pawn = new T.Group();
  scene.add(pawn);
  const animateView = courtyardView(scene, pawn, finishZ);
  const contact = place(new T.CircleGeometry(.36, 24),
    new T.MeshBasicMaterial({ color: 0x203527, transparent: true, opacity: .40, depthWrite: false }), 0, .063, 0, pawn);
  contact.rotation.x = -Math.PI / 2;
  contact.castShadow = false;

  const sun = new T.DirectionalLight(0xffe2b0, 2.25);
  sun.position.set(-8, 7, 6);
  sun.target.position.set(0, 0, 1.5);
  sun.castShadow = true;
  Object.assign(sun.shadow.camera, { left: -10, right: 10, top: 11, bottom: -11, far: 34 });
  sun.shadow.mapSize.set(1024, 1024);
  sun.shadow.normalBias = .032;
  scene.add(sun, sun.target, new T.HemisphereLight(0xf0ece0, 0x6e775a, 2.0));
  const camera = new T.PerspectiveCamera(53, 1, .16, 58);
  const aim = new T.Vector3();
  const destination = new T.Vector3();
  const projected = new T.Vector3();
  let run = newTrial();
  let started = false;
  let yaw = 0, pitch = .39, distance = 5.3, previous = performance.now();
  let pointer = null, notice = '', noticeUntil = 0, lastBlend = -1, lastGate = null;
  const keys = new Set();

  function resize() {
    const width = app.clientWidth, height = Math.max(app.clientHeight, 1);
    camera.aspect = width / height;
    camera.fov = camera.aspect < .76 ? 67 : 53;
    camera.updateProjectionMatrix();
    renderer.setSize(width, height, false);
  }

  function updateCamera(dt) {
    const offset = distance * Math.cos(pitch);
    destination.set(run.x - Math.sin(yaw) * offset,
      1.02 + distance * Math.sin(pitch), run.z - Math.cos(yaw) * offset);
    camera.position.lerp(destination, 1 - Math.exp(-11 * dt));
    aim.set(run.x + Math.sin(yaw) * 1.38, .77, run.z + Math.cos(yaw) * 1.38);
    camera.lookAt(aim);
    camera.updateMatrixWorld();
  }

  function updateScene() {
    const blend = worldMix(run);
    const changing = blend !== lastBlend;
    if (changing) {
      lastBlend = blend;
      const swatch = new T.Color();
      for (const [key, [day, ink]] of Object.entries(colors))
        materials[key].color.setHex(day).lerp(swatch.setHex(ink), blend);
      scene.background.copy(daySky).lerp(inkSky, blend);
      scene.fog.color.copy(scene.background);
      sun.intensity = 2.25 - .57 * blend;
    }
    const open = gateOpen(run);
    animateView(previous / 1000, blend, open);
    const crossing = (run.z - gateZ) * (camera.position.z - gateZ) < 0;
    const visible = !crossing && Math.abs(camera.position.z - gateZ) > .4;
    if (visible !== entrance.visible || open !== lastGate || changing) {
      entrance.visible = visible;
      renderer.shadowMap.needsUpdate = true;
      lastGate = open;
    }
    const fraction = blend * blend * (3 - 2 * blend);
    gates.forEach((gate, index) => {
      gate.position.x = (index === 0 ? -1 : 1) * (.735 + 1.47 * fraction);
      gate.visible = blend < 1;
    });
    sealLook.color.setHex(run.sealActive ? 0x57a890 : 0xc48b42);
    haloLook.color.setHex(run.sealActive ? 0xbaeed3 : 0xffd996);
    finish.visible = open;
    pawn.position.set(run.x, .04, run.z);
  }

  function updateUi() {
    ui.intro.hidden = started;
    ui.hud.hidden = !started || run.won;
    ui.finish.hidden = !run.won;
    const stage = run.won ? 'complete' : !started ? 'menu' : run.transition ? 'switching'
      : gateOpen(run) ? 'route-open' : run.sealActive ? 'seal-active' : nearSeal(run) ? 'seal-in-reach' : 'approach';
    app.dataset.stage = stage;
    app.dataset.z = run.z.toFixed(3);
    app.dataset.yaw = yaw.toFixed(3);
    const instructions = {
      approach: '引导金珠，靠近榫卯机关。',
      'seal-in-reach': '点击地面机关，合拢榫卯。',
      'seal-active': '切换世界，开启画境中的院门。',
      switching: '两界切换中',
      'route-open': '穿过院门，进入尽头的光环。',
    };
    const label = performance.now() < noticeUntil ? notice : (instructions[stage] || '');
    if (ui.objective.textContent !== label) ui.objective.textContent = label;
    ui['world-state'].textContent = run.ink ? '画境' : '现实庭院';
    ui.act.disabled = stage !== 'seal-in-reach';
    ui.shift.disabled = !run.sealActive || Boolean(run.transition);
    projected.set(seal.x, sealMesh.position.y + .05, seal.z).project(camera);
    ui['seal-label'].hidden = !started || run.sealActive || Math.abs(projected.x) > .91 || Math.abs(projected.y) > .84 || Math.abs(projected.z) > 1;
    if (!ui['seal-label'].hidden) {
      ui['seal-label'].style.left = `${(projected.x + 1) * 50}%`;
      ui['seal-label'].style.top = `${(1 - projected.y) * 50}%`;
    }
  }

  let audio;
  function bell() {
    if (!audio || audio.state !== 'running') return;
    for (const frequency of [294, 588, 880, 1271]) {
      const voice = audio.createOscillator();
      const gain = audio.createGain();
      const start = audio.currentTime;
      voice.frequency.value = frequency;
      gain.gain.setValueAtTime(0, start);
      gain.gain.linearRampToValueAtTime(26 / frequency, start + .015);
      gain.gain.exponentialRampToValueAtTime(.0001, start + 3);
      voice.connect(gain).connect(audio.destination);
      voice.start(start);
      voice.stop(start + 3);
    }
  }
  function restart() {
    if (window.AudioContext) {
      audio ??= new AudioContext();
      audio.resume();
    }
    run = newTrial();
    started = true;
    [yaw, pitch, distance] = [0, .39, 5.3];
    pawn.rotation.y = 0;
    pointer = null;
    noticeUntil = 0;
    keys.clear();
    updateCamera(1);
    updateScene();
    updateUi();
  }
  for (const button of [ui.start, ui.replay, ui.reset]) button.addEventListener('click', restart);
  function trigger() {
    if (activate(run, seal)) noticeUntil = 0;
  }
  function shift() {
    if (switchWorld(run)) noticeUntil = 0;
    else if (run.ink && !run.transition && !run.won) {
      notice = '先离开门槛，再切换世界。';
      noticeUntil = performance.now() + 2400;
    }
  }
  ui.act.addEventListener('click', trigger);
  ui.shift.addEventListener('click', shift);
  const aliases = { arrowup: 'w', arrowdown: 's', arrowleft: 'a', arrowright: 'd' };
  function keyboard(event) {
    const name = event.key.toLowerCase();
    const key = aliases[name] || name;
    if (!started || !['w','a','s','d','e','r'].includes(key)) return;
    event.preventDefault();
    if (event.type === 'keyup') { keys.delete(key); return; }
    keys.add(key);
    if (!event.repeat && key === 'e') trigger();
    if (!event.repeat && key === 'r') shift();
  }
  window.addEventListener('keydown', keyboard);
  window.addEventListener('keyup', keyboard);
  window.addEventListener('blur', () => keys.clear());
  for (const pad of document.querySelectorAll('[data-key]')) {
    pad.addEventListener('pointerdown', e => { pad.setPointerCapture(e.pointerId); keys.add(pad.dataset.key); });
    pad.addEventListener('lostpointercapture', () => keys.delete(pad.dataset.key));
  }

  function select(event) {
    const rect = canvas.getBoundingClientRect();
    const uv = [2 * (event.clientX - rect.left) / rect.width - 1, 1 - 2 * (event.clientY - rect.top) / rect.height];
    const frame = { ...basis(camera.position.toArray(), aim.toArray()), aspect: camera.aspect,
      tangent: Math.tan(camera.fov * Math.PI / 360), near: camera.near, far: camera.far, ortho: false };
    const hit = horizontalHit(rayAt(frame, uv), .135);
    if (hit && activate(run, { x: hit[0], z: hit[2] })) noticeUntil = 0;
  }
  canvas.addEventListener('pointerdown', e => {
    if (!started || !e.isPrimary || e.button !== 0) return;
    pointer = { id: e.pointerId, x: e.clientX, y: e.clientY, yaw, pitch, moved: false };
    canvas.setPointerCapture(e.pointerId);
  });
  canvas.addEventListener('pointermove', e => {
    if (pointer?.id !== e.pointerId) return;
    const dx = e.clientX - pointer.x, dy = e.clientY - pointer.y;
    pointer.moved ||= Math.hypot(dx, dy) > 5;
    if (!pointer.moved) return;
    yaw = pointer.yaw - dx * .006;
    pitch = clamp(pointer.pitch + dy * .005, .23, 1.1);
  });
  canvas.addEventListener('pointerup', e => {
    if (pointer?.id === e.pointerId && !pointer.moved) select(e);
  });
  canvas.addEventListener('lostpointercapture', () => { pointer = null; });
  canvas.addEventListener('wheel', e => {
    if (!started) return;
    e.preventDefault();
    distance = clamp(distance * Math.exp(e.deltaY * .0011), 3.8, 8.3);
  }, { passive: false });

  function frame(now) {
    const dt = Math.min(Math.max((now - previous) / 1000, 0), .06);
    previous = now;
    if (started && !run.won) {
      const lateral = Number(keys.has('a')) - Number(keys.has('d'));
      const forward = Number(keys.has('w')) - Number(keys.has('s'));
      if (lateral || forward) {
        const rate = 4.3 * dt / Math.hypot(lateral, forward);
        const dx = forward * Math.sin(yaw) + lateral * Math.cos(yaw);
        const dz = forward * Math.cos(yaw) - lateral * Math.sin(yaw);
        move(run, dx * rate, dz * rate);
        if (run.won) bell();
        pawn.rotation.y = Math.atan2(dx, dz);
      }
      tick(run, dt);
      updateCamera(dt);
      updateScene();
      updateUi();
      renderer.render(scene, camera);
    } else if (started) {
      updateUi();
    }
    requestAnimationFrame(frame);
  }
  window.addEventListener('resize', () => { resize(); renderer.render(scene, camera); });
  resize();
  updateCamera(1);
  updateScene();
  updateUi();
  renderer.render(scene, camera);
  ui.loading.textContent = '';
  ui.start.disabled = false;
  app.dataset.ready = 'true';
  requestAnimationFrame(frame);
}

try {
  openCourtyard();
} catch (error) {
  ui.loading.textContent = '请使用支持 WebGL 2 的浏览器打开庭院。';
  console.error(error);
}
