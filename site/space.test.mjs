import assert from 'node:assert/strict';
import test from 'node:test';
import { basis, horizontalHit, orbit, project, rayAt, unproject } from './space.mjs';

const camera = {
  ...basis([0, 0, 5], [0, 0, 0]), near: 1, far: 51, tangent: 1, aspect: 2, halfHeight: 3, ortho: false,
};
const close = (a, b) => assert.ok(a.every((value, i) => Math.abs(value - b[i]) < 1e-8), `Expected ${b}, got ${a}`);

test('perspective center and upper right map to known world points', () => {
  close(unproject(camera, [0, 0], 1), [0, 0, 4]);
  close(unproject(camera, [1, 1], 2), [4, 2, 3]);
});

test('projection and unprojection round trip at both clip boundaries', () => {
  const frame = { ...camera, ...basis([3, 4, 5], [0, 0, 0]) };
  for (const depth of [frame.near, 3, frame.far]) {
    for (const uv of [[0, 0], [-1, -1], [.73, -.29]]) close(project(frame, unproject(frame, uv, depth)), uv);
  }
});

test('orthographic rays remain parallel across the viewport', () => {
  const frame = { ...camera, ortho: true };
  close(rayAt(frame, [-1, -1]).direction, [0, 0, -1]);
  close(rayAt(frame, [1, 1]).direction, [0, 0, -1]);
  close(rayAt(frame, [1, 1]).origin, [6, 3, 4]);
});

test('perspective edge rays diverge', () => {
  close(rayAt(camera, [1, 0]).direction, [2 / Math.sqrt(5), 0, -1 / Math.sqrt(5)]);
});

test('horizontal picking finds known intersections and rejects misses', () => {
  close(horizontalHit({ origin: [2, 4, -3], direction: [0, -1, 0] }), [2, 0, -3]);
  assert.equal(horizontalHit({ origin: [2, 4, -3], direction: [1, 0, 0] }), null);
  assert.equal(horizontalHit({ origin: [2, 4, -3], direction: [0, 1, 0] }), null);
});

test('vertical up fallback stays orthogonal and coincident camera poses are rejected', () => {
  close(unproject({ ...camera, ...basis([0, 5, 0], [0, 0, 0]) }, [0, 0], 1), [0, 4, 0]);
  assert.throws(() => basis([0, 0, 0], [0, 0, 0]), RangeError);
});

test('points behind the camera do not project', () => {
  assert.equal(project(camera, [0, 0, 6]), null);
});

test('orbit limits prevent the camera from reaching the ground or the target', () => {
  const target = [0, .5, 0];
  assert.ok(orbit(0, -1, 0, target)[1] > .5);
  close(orbit(0, .64, 99, target), orbit(0, .64, 19, target));
});
