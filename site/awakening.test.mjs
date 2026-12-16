import test from 'node:test';
import assert from 'node:assert/strict';
import {newJourney,moveJourney,save,restore,changeWorld,nearby,obstacles} from './adventure-flow.mjs';
import {awaken} from './sky-rift.mjs';
import {startFlight,advanceFlight,profile} from './sketch.mjs';
import {Encounter} from './combat-adapter.mjs';

const cast=(s,k,dt=.3)=>awaken(s,dt,new Set(k),moveJourney,{x:0,z:1});
function openSky(){
  const s=newJourney();
  for(let i=0;i<6;i++)cast(s,'j');
  assert.equal(cast(s,'j'),null);
  for(let i=0;i<6;i++)cast(s,i%3?'j':'k');
  assert.equal(cast(s,'k'),null);
  assert.equal(cast(s,'l'),'dragon');
  return s;
}
test('clearing three waves opens a valid no-page save and respects the next gate',()=>{
  const s=restore(save(openSky()));
  assert.ok(s.ritual && s.sky.clear);assert.deepEqual(s.collected,[]);
  assert.equal(cast(s,'k'),'dash');assert.equal(cast(s,'k'),undefined);
  moveJourney(s,0,30);assert.ok(s.z<18);
});
test('wrong colour and an expired window reset just the current wave',()=>{
  const s=newJourney();
  for(let i=0;i<6;i++)cast(s,'j');
  cast(s,'j');assert.equal(s.sky.broken,0);
  cast(s,'k');assert.equal(s.sky.broken,1);
  cast(s,'',6);assert.equal(s.sky.broken,0);assert.equal(s.sky.wave,2);
  assert.equal(s.sky.misses,1);assert.equal(s.ritual,false);
});
const stroke=Array.from({length:65},(_,i)=>[i/64,.85-.7*Math.sin(Math.PI*i/64)]);
test('the sketch rejects flat, backtracking and non-finite input, both directions build the same profile',()=>{
  assert.equal(profile([[0,.8],[.5,.9],[1,.8]]),null);
  assert.equal(profile([[0,.8],[.7,.2],[.2,.1],[1,.8]]),null);
  assert.equal(profile([[0,.8],[.5,NaN],[1,.8]]),null);
  assert.deepEqual(profile(stroke),profile([...stroke].reverse()));
  assert.equal(profile(stroke).length,65);
});
test('flight sweeps above walls and commits both lights only on landing',()=>{
  for(const z of [13,15]){
    const s=openSky();assert.ok(!startFlight(s,stroke));s.z=z;
    assert.ok(startFlight(s,stroke));assert.equal(changeWorld(s),false);
    assert.equal(nearby(s),null);
    const seen=new Set();
    for(let i=0;i<260&&s.flight;i++){
      assert.equal(s.lamps.length,0);advanceFlight(s,1/60);
      for(const wall of obstacles)if(s.z>=wall.z0&&s.z<=wall.z1){seen.add(wall);assert.ok(s.height>2.5);}
    }
    assert.equal(seen.size,3);assert.equal(s.height,0);assert.equal(s.z,36);assert.equal(s.lamps.length,2);
    assert.equal(restore(save(s)).checkpoint,2);
  }
});
test('last instant counter charges a single dragon strike, transform and defeat guard the new inputs',()=>{
  const f=new Encounter('counter',{x:0,z:0},{x:0,z:2.5});
  for(let i=0;i<55;i++)f.tick();
  f.tick({surge:true});assert.equal(f.spirit,100);assert.equal(f.health,316);assert.ok(f.invincible);
  f.tick({dragon:true});assert.equal(f.health,248);assert.equal(f.spirit,0);
  for(let i=0;i<10;i++)f.tick({dragon:true,surge:true});
  assert.equal(f.health,248);assert.equal(f.bestCombo,2);
  f.hit(100,1,1);assert.equal(f.state,'Transform');
  const charge=f.spirit;
  f.tick({surge:true,dragon:true});assert.equal(f.health,180);assert.equal(f.spirit,charge);
  for(let i=0;i<2000;i++)f.tick();
  assert.equal(f.hp,0);f.tick({surge:true,dragon:true});assert.equal(f.health,180);
});

import {recognize} from './sigil.mjs';
import {readFileSync} from 'node:fs';
const net=JSON.parse(readFileSync(new URL('../code/Assets/RealmOfInk/Combat/Resources/KangyuanSigil.json',import.meta.url),'utf8'));
test('local MLP reads all seals in both directions at different offsets and scales',()=>{
  const gestures=[[[0,0],[120,0],[0,120],[120,120]],[[0,0],[60,120],[120,0]],
    Array.from({length:25},(_,i)=>[80*Math.cos(i*Math.PI/12),80*Math.sin(i*Math.PI/12)])];
  gestures.forEach((stroke,index)=>{
    for(const points of [stroke,[...stroke].reverse().map(([x,y])=>[120+x*.6,40+y*.8])]){
      const result=recognize(points,net);
      assert.equal(result.index,index);
      assert.equal(result.hidden.length,12);
      assert.ok(Math.abs(result.scores.reduce((x,y)=>x+y)-1)<1e-6);
    }
  });
});
test('a tap, a short scratch, a non-finite stroke and a straight line never cast',()=>{
  for(const p of [[],[[1,2]],[[0,0],[5,7],[9,1]],[[0,0],[NaN,1],[1,60]],[[0,0],[50,50],[100,100]]])
    assert.equal(recognize(p,net),null);
});
