import test from 'node:test';
import assert from 'node:assert/strict';
import {newJourney,moveJourney,changeWorld,updateWorld,nearby,interact,sealOrder,align,save,restore,retry,canOccupy,finishFight} from './adventure-flow.mjs';

test('walking straight cannot skip any of the chapter gates',()=>{
  const s=newJourney();moveJourney(s,0,10000);assert.ok(s.z<11.4);assert.equal(s.won,false);
});
test('pages require the matching world, reach and correct ritual order',()=>{
  const s=newJourney();s.x=-6.5;s.z=-4;assert.equal(interact(s).id,'learn');
  s.x=6.5;s.z=2;assert.equal(nearby(s),null);changeWorld(s);updateWorld(s,1);assert.equal(interact(s).id,'think');
  changeWorld(s);updateWorld(s,1);s.x=-6.5;s.z=8;interact(s);s.x=0;s.z=9.4;
  assert.equal(sealOrder(s,['act','think','learn']),false);assert.equal(s.mistakes,1);
  assert.equal(sealOrder(s,['learn','think','act']),true);assert.equal(s.checkpoint,1);
});
test('switching commits halfway, rejects retriggering and protects solid walls',()=>{
  const s=newJourney();assert.ok(changeWorld(s));assert.equal(changeWorld(s),false);
  updateWorld(s,.3);assert.equal(s.ink,false);updateWorld(s,.1);assert.equal(s.ink,true);
  updateWorld(s,1);s.x=0;s.z=18.4;assert.equal(changeWorld(s),false);
});
test('each maze wall is solid in its own world',()=>{
  const s=newJourney();s.ritual=true;
  assert.equal(canOccupy(s,0,18.4,false),false);assert.equal(canOccupy(s,6,18.4,false),true);
  assert.equal(canOccupy(s,0,25.4,true),false);assert.equal(canOccupy(s,-6,25.4,true),true);
});
test('the observation puzzle requires both projections and all three targets',()=>{
  const s=newJourney();s.observing=true;
  assert.equal(align(s,'earth'),false);assert.ok(align(s,'sky'));
  assert.equal(align(s,'earth'),false);s.projection='orthographic';assert.ok(align(s,'earth'));
  s.projection='perspective';assert.ok(align(s,'human'));assert.ok(s.calibrated);assert.equal(s.checkpoint,3);
});
test('saves preserve progress and restore a safe checkpoint without active damage',()=>{
  const s=newJourney();s.collected=['learn','think','act'];s.ritual=true;s.lamps=['ink-lamp','day-lamp'];s.calibrated=true;s.elapsed=73;
  const r=restore(save(s));assert.equal(r.z,51);assert.equal(r.elapsed,73);assert.equal(r.fight,null);
  retry(r);assert.equal(r.losses,1);assert.ok(r.calibrated);
  assert.equal(restore('{bad'),null);assert.equal(restore('{"version":999}'),null);
});
test('forged or out-of-order save flags do not unlock later chapters',()=>{
  const r=restore(JSON.stringify({version:1,collected:[],lamps:['ink-lamp','day-lamp'],relics:[],ritual:true,calibrated:true,bossDefeated:true,won:true}));
  assert.equal(r.ritual,false);assert.equal(r.bossDefeated,false);assert.equal(r.won,false);
});
test('finishing requires the combat victory event and the final exit',()=>{
  const s=newJourney();s.calibrated=s.ritual=true;s.lamps=['ink-lamp','day-lamp'];s.z=56;
  moveJourney(s,0,2);assert.ok(s.fight);assert.equal(finishFight(s),false);
  s.fight.health=0;s.fight.victories=1;assert.ok(finishFight(s));s.z=75;moveJourney(s,0,4);assert.ok(s.won);
});
