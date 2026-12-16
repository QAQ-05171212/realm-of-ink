import test from 'node:test';
import assert from 'node:assert/strict';
import * as T from 'three';
import { seeded, sweep, roofSurface, roofPoint, stats } from './art/geometry.mjs';
import { makeMaterials } from './art/materials.mjs';
import { buildHuaishi, buildBanyan, buildPavilion } from './art/campus.mjs';
import { buildYinglong, buildWenyao, buildScholar, buildGuardian } from './art/creatures.mjs';
import { culture, unlockedCulture } from './culture.mjs';
import { newJourney } from './adventure-flow.mjs';

test('art generation uses repeatable, bounded random values',()=>{
  const a=seeded(1924),b=seeded(1924),c=seeded(1925);const aa=Array.from({length:200},()=>a());
  assert.deepEqual(aa,Array.from({length:200},()=>b()));assert.notDeepEqual(aa,Array.from({length:200},()=>c()));assert.ok(aa.every(v=>v>=0&&v<1));
});
test('swept bodies have outward unit normals and a continuous UV seam',()=>{
  const g=sweep([[0,0,0],[0,2,0],[0,4,0]],t=>.5+t*.3,24,12),p=g.attributes.position,n=g.attributes.normal,uv=g.attributes.uv;
  for(let ring=0;ring<=24;ring++){
    const first=ring*13,last=first+12;assert.ok(new T.Vector3().fromBufferAttribute(p,first).distanceTo(new T.Vector3().fromBufferAttribute(p,last))<1e-5);
    assert.equal(uv.getX(first),0);assert.equal(uv.getX(last),1);
    assert.ok(p.getX(first)*n.getX(first)+p.getZ(first)*n.getZ(first)>.4);
  }
});
test('both roof slopes face upward and roof ornaments scale with the structure',()=>{
  for(const side of [-1,1]){
    const g=roofSurface(12,8,2,side),n=g.attributes.normal;for(let i=0;i<n.count;i++)assert.ok(n.getY(i)>0);
  }
  assert.ok(roofPoint(0,1,.85,.8,.25,1).y<.1);
  assert.ok(roofPoint(.5,0,12,8,2,1).y>roofPoint(.5,1,12,8,2,1).y);
});
test('all reusable art assets contain finite positions, normal vectors and UV coordinates',()=>{
  const materials=makeMaterials(false),assets=[buildHuaishi(materials,{signage:false}),buildYinglong(materials),buildWenyao(materials),buildBanyan(materials),buildPavilion(materials),buildScholar(materials).root,buildGuardian(materials).root];
  for(const asset of assets){
    const info=stats(asset);assert.equal(info.invalid,0,asset.name);assert.ok(info.triangles>1000,asset.name);
    asset.traverse(object=>{
      if(!object.isMesh)return;const g=object.geometry,n=g.attributes.normal,uv=g.attributes.uv;
      assert.ok(uv&&uv.count===g.attributes.position.count,object.name);
      for(let i=0;i<n.count;i++){
        const length=Math.hypot(n.getX(i),n.getY(i),n.getZ(i));assert.ok(length>.9&&length<1.1,asset.name+' normal '+length);
        assert.ok(Number.isFinite(uv.getX(i))&&Number.isFinite(uv.getY(i)));
      }
    });
  }
});
test('hall and dragon dimensions follow meter-scale art contracts',()=>{
  const materials=makeMaterials(false),hall=stats(buildHuaishi(materials,{signage:false})),dragon=stats(buildYinglong(materials));
  assert.ok(hall.bounds.max[0]-hall.bounds.min[0]>25);assert.ok(hall.bounds.max[1]>12&&hall.bounds.max[1]<16);
  assert.ok(dragon.bounds.max[0]-dragon.bounds.min[0]>24);assert.ok(dragon.bounds.max[1]-dragon.bounds.min[1]>8);
});
test('cultural sources and unlocks match actual exploration progress',()=>{
  const state=newJourney();assert.deepEqual(unlockedCulture(state).map(e=>e.id),['huaishi']);
  state.collected.push('think');const unlocked=unlockedCulture(state).map(e=>e.id);assert.ok(unlocked.includes('yinglong'));assert.ok(unlocked.includes('wenyao'));assert.ok(unlocked.includes('ink'));
  state.relics.push('brush');assert.ok(unlockedCulture(state).some(e=>e.id==='digital'));
  for(const entry of culture){assert.ok(entry.body.length>80);if(entry.link)assert.equal(new URL(entry.link).protocol,'https:');assert.ok(entry.source);}
});

import {solarBird,armillary,lotusBase} from './art/sunbird.mjs';
import {silkCotton,verge,lanterns} from './art/grove.mjs';
import {flight,starPosition,flashField} from './art/impact.mjs';

test('new garden meshes have valid bounds and unit normals',()=>{
  const m=makeMaterials(false);
  for(const mesh of [solarBird(m),armillary(m),lotusBase(m),silkCotton(m),verge(),lanterns(m)]){
    const info=stats(mesh);
    assert.equal(info.invalid,0);
    assert.ok(info.triangles>100 && info.vertices<200000);
    mesh.traverse(part=>{
      if(!part.isMesh)return;
      const {normal,position}=part.geometry.attributes;
      for(let j=0;j<position.count;j++){
        assert.ok(new T.Vector3().fromBufferAttribute(normal,j).length()>.99,part.name);
      }
    });
  }
});
test('impact fragments land, bounce once and come to rest',()=>{
  for(let i=0;i<6;i++){
    const h=starPosition(i).y;
    for(const speed of [-1,0,2,5]){
      const landing=(speed+Math.sqrt(speed**2+28*h))/14;
      assert.ok(Math.abs(flight(h,speed,landing))<1e-6);
      assert.ok(flight(h,speed,landing+.09)>0);
      assert.equal(flight(h,speed,2.35),0);
    }
  }
});
test('bursts follow actual strikes and reset on replay',()=>{
  const fx=flashField(new T.Scene()),s=newJourney();
  fx.animate(s,0);assert.equal(fx.state.active,0);
  s.sky.advance(.05,true,false,false);fx.animate(s,.05);
  assert.equal(fx.state.active,95);
  assert.equal(fx.state.origin.distanceTo(starPosition(0)),0);
  fx.animate(s,3);assert.equal(fx.state.active,0);
  fx.animate(newJourney(),4);assert.equal(fx.state.age,-1);
});
