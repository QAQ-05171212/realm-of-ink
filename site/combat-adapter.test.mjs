import test from 'node:test';
import assert from 'node:assert/strict';
import { Encounter, touch, sweep, distance } from './combat-adapter.mjs';
const start = (d = 2.5) => new Encounter('kapok', { x: 0, z: 0 }, { x: 0, z: d });
const advance = (e, n, command = {}) => { for (let i = 0; i < n; i++) e.tick(command); };

test('06 reference: tangent contact and swept sword avoid tunnelling', () => {
  assert.equal(touch({x:0,z:0}, 1, {x:2,z:0}, 1), true);
  assert.equal(touch({x:0,z:0}, 1, {x:2.001,z:0}, 1), false);
  assert.equal(sweep({x:-10,z:0}, {x:10,z:0}, .1, {x:0,z:0}, 1), true);
});
test('06 reference: attack windup and one hit per swing', () => {
  const e = start(); e.tick({light:true}); advance(e, 7); assert.equal(e.health, 360);
  e.tick(); assert.equal(e.hits, 1); advance(e, 23); assert.equal(e.hits, 1); assert.equal(e.action, 'Idle');
});
test('06 reference: heavy attack costs energy and exceeds light damage', () => {
  const e = start(); advance(e, 35, {charge:true}); e.tick(); assert.equal(e.energy, 70);
  advance(e, 22); assert.ok(e.health < 322);
});
test('06 reference: the same strike hits, is dodged, or consumes the ward', () => {
  for (const mode of [0,1,2]) {
    const e = start(); advance(e, 61); assert.equal(e.state, 'Warn');
    e.tick({dodge:mode===1, shield:mode===2}); advance(e, 10);
    assert.equal(e.hp, mode === 0 ? 76 : 100); if(mode===2) assert.equal(e.ward, 0);
  }
});
test('06 reference: projectile keeps its cast element and ownership', () => {
  const e = start(8); assert.ok(e.cast('Sword')); assert.equal(e.cast('Sword'), false);
  e.affinity = 2; advance(e, 40); assert.ok(e.exposed > 0); assert.equal(e.health, 329);
});
test('06 reference: death freezes the encounter and does not win', () => {
  const e = start(); advance(e, 1000); assert.equal(e.action, 'Dead'); assert.equal(e.victories, 0);
  const frozen = JSON.stringify(e); advance(e, 100); assert.equal(JSON.stringify(e), frozen);
});
test('06 reference: both phases finish with exactly one victory', () => {
  const e = start(); let warning = false;
  for (let i = 0; i < 1800; i++) {
    if(e.second) e.affinity = 3;
    warning ||= e.second && e.state === 'Warn';
    const d = distance(e.player, e.boss);
    e.tick({ direction: {x:e.boss.x-e.player.x,z:e.boss.z-e.player.z}, light:d<2.9, shield:e.state==='Warn' });
  }
  assert.ok(warning); assert.equal(e.state, 'Dead'); assert.equal(e.victories, 1);
});
