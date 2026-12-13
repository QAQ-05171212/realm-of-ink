export const seal = Object.freeze({ x: 0, z: -1.5 });
export const spawn = Object.freeze({ x: 0, z: -6.15 });
export const gateZ = 2.8;
export const finishZ = 7.15;
export const switchSeconds = .72;

export function newTrial() {
  return { ...spawn, sealActive: false, ink: false, transition: null, won: false };
}

export const nearSeal = run => Math.hypot(run.x - seal.x, run.z - seal.z) <= 2.05;
export const gateOpen = run => run.sealActive && run.ink;
const inGate = z => Math.abs(z - gateZ) <= .52;

export function activate(run, hit) {
  if (run.won || run.transition || run.sealActive || !nearSeal(run)) return false;
  if (!hit || !Number.isFinite(hit.x) || !Number.isFinite(hit.z) ||
      Math.hypot(hit.x - seal.x, hit.z - seal.z) > .92) return false;
  run.sealActive = true;
  return true;
}

export function switchWorld(run) {
  if (run.won || run.transition || !run.sealActive || (run.ink && inGate(run.z))) return false;
  run.transition = { target: !run.ink, progress: 0 };
  return true;
}

export function tick(run, seconds) {
  if (!run.transition || !Number.isFinite(seconds) || seconds <= 0) return;
  const change = run.transition;
  change.progress = Math.min(1, change.progress + seconds / switchSeconds);
  if (change.progress >= .5) run.ink = change.target;
  if (change.progress >= 1) run.transition = null;
}

export function worldMix(run) {
  if (!run.transition) return Number(run.ink);
  return run.transition.target ? run.transition.progress : 1 - run.transition.progress;
}

function occupiable(run, x, z) {
  return Math.abs(x) <= 4.15 && z >= -7.3 && z <= 8.3
    && (!inGate(z) || (gateOpen(run) && Math.abs(x) <= 1.35));
}

export function move(run, dx, dz) {
  if (run.won || run.transition || !Number.isFinite(dx) || !Number.isFinite(dz)) return;
  const length = Math.hypot(dx, dz);
  if (!Number.isFinite(length)) return;
  const steps = Math.max(1, Math.ceil(Math.min(length, 32) / .15));
  const ratio = length > 32 ? 32 / length : 1;
  dx = ratio * dx / steps;
  dz = ratio * dz / steps;
  for (let i = 0; i < steps; i++) {
    if (occupiable(run, run.x + dx, run.z)) run.x += dx;
    if (occupiable(run, run.x, run.z + dz)) run.z += dz;
    if (gateOpen(run) && run.z >= finishZ && Math.abs(run.x) <= 1.5) {
      run.won = true;
      return;
    }
  }
}
