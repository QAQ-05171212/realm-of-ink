const add = (a, b) => a.map((value, i) => value + b[i]);
const subtract = (a, b) => a.map((value, i) => value - b[i]);
const scale = (vector, factor) => vector.map(value => value * factor);
const dot = (a, b) => a.reduce((sum, value, i) => sum + value * b[i], 0);
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const length = vector => Math.hypot(...vector);
const unit = vector => {
  const magnitude = length(vector);
  if (!Number.isFinite(magnitude) || magnitude < 1e-9) throw new RangeError('Degenerate camera direction');
  return scale(vector, 1 / magnitude);
};

export function basis(eye, target) {
  const forward = unit(subtract(target, eye));
  const upReference = Math.abs(forward[1]) > .999 ? [0, 0, 1] : [0, 1, 0];
  const right = unit(cross(forward, upReference));
  return { eye, right, up: cross(right, forward), forward };
}

export function unproject(frame, uv, depth) {
  const halfHeight = frame.ortho ? frame.halfHeight : depth * frame.tangent;
  const x = uv[0] * halfHeight * frame.aspect;
  const y = uv[1] * halfHeight;
  return add(add(add(frame.eye, scale(frame.forward, depth)), scale(frame.right, x)), scale(frame.up, y));
}

export function rayAt(frame, uv) {
  const near = unproject(frame, uv, frame.near);
  const far = unproject(frame, uv, frame.far);
  return { origin: near, direction: unit(subtract(far, near)) };
}

export function horizontalHit(ray, y = 0) {
  if (Math.abs(ray.direction[1]) < 1e-8) return null;
  const distance = (y - ray.origin[1]) / ray.direction[1];
  if (distance < 0) return null;
  return add(ray.origin, scale(ray.direction, distance));
}

export function project(frame, world) {
  const offset = subtract(world, frame.eye);
  const depth = dot(offset, frame.forward);
  if (depth <= 1e-9) return null;
  const halfHeight = frame.ortho ? frame.halfHeight : depth * frame.tangent;
  return [dot(offset, frame.right) / (halfHeight * frame.aspect), dot(offset, frame.up) / halfHeight];
}

export function orbit(yaw, pitch, distance, target) {
  const h = Math.max(.24, Math.min(1.39, pitch));
  const radius = Math.max(5.8, Math.min(19, distance));
  return add(target, [radius * Math.cos(h) * Math.sin(yaw), radius * Math.sin(h), radius * Math.cos(h) * Math.cos(yaw)]);
}
