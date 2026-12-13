import test from 'node:test';
import assert from 'node:assert/strict';
import { activate, finishZ, gateOpen, gateZ, move, newTrial, seal, spawn, switchSeconds, switchWorld, tick, worldMix } from './courtyard-flow.mjs';

function prepared() {
  const run = newTrial();
  move(run, 0, 3.7);
  assert.equal(activate(run, seal), true);
  return run;
}

test('the marker responds to a reachable hit once per trial', () => {
  const run = newTrial();
  assert.equal(activate(run, seal), false);
  move(run, 0, 3.7);
  assert.equal(activate(run, { x: 2, z: seal.z }), false);
  assert.equal(activate(run, seal), true);
  assert.equal(activate(run, seal), false);
});

test('a closed gate blocks a long step', () => {
  const run = newTrial();
  move(run, 0, 100);
  assert.ok(run.z < gateZ - .5);
  assert.equal(run.won, false);
});

test('the route updates at the midpoint with movement and retrigger locked', () => {
  const run = prepared();
  assert.equal(switchWorld(run), true);
  assert.equal(switchWorld(run), false);
  const z = run.z;
  move(run, 0, 1);
  assert.equal(run.z, z);
  tick(run, switchSeconds * .49);
  assert.equal(gateOpen(run), false);
  tick(run, switchSeconds * .02);
  assert.equal(gateOpen(run), true);
  assert.ok(worldMix(run) < .53);
  tick(run, 1);
  assert.equal(run.transition, null);
});

test('a gate cannot close around the player', () => {
  const run = prepared();
  switchWorld(run);
  tick(run, 1);
  move(run, 0, gateZ - run.z);
  assert.equal(switchWorld(run), false);
  assert.equal(run.ink, true);
});

test('the player can reach the exit and start a fresh trial', () => {
  const run = prepared();
  switchWorld(run);
  tick(run, 1);
  move(run, 0, 14);
  assert.ok(run.won && run.z >= finishZ);
  const restarted = newTrial();
  assert.deepEqual({ x: restarted.x, z: restarted.z }, spawn);
  assert.equal(restarted.ink, false);
  assert.equal(restarted.won, false);
});
