import {solarBird,armillary,lotusBase} from './sunbird.mjs';
import {monsoon} from './monsoon.mjs';
import * as T from 'three';
import {school,skyline,bronze} from './east-campus.mjs';
import {seeded} from './geometry.mjs';

export function prologue(scene,m){
  const root=new T.Group(),college=school(m),tree=bronze(m),city=skyline(m),random=seeded(337);
  root.add(college,tree.root,city);scene.add(root);
  college.position.set(0,0,10.8);college.scale.setScalar(.59);
  tree.root.position.set(0,.12,1.92);tree.root.scale.set(1,.762,1);
  const messenger=solarBird(m),dial=armillary(m),base=lotusBase(m);
  root.add(messenger,dial,base);base.position.z=1.92;
  messenger.scale.setScalar(.79);dial.scale.setScalar(.846);
  const lamps=[];
  for(const s of [-1,1]){
    const light=new T.PointLight(s<0?0x34ceff:0xff672b,95,23);
    light.position.set(s*4,3,.8);lamps.push(light);root.add(light);
  }
  const rain=new Float32Array(6*1300);
  const rainGeo=new T.BufferGeometry();rainGeo.setAttribute('position',new T.BufferAttribute(rain,3));
  for(let i=0;i<rain.length;i+=6){
    rain[i]=(random()-.5)*30;rain[i+1]=random()*22;rain[i+2]=random()*29-16;
    rain[i+3]=rain[i]+.026;rain[i+4]=rain[i+1]+.18+random()*.17;rain[i+5]=rain[i+2];
  }
  const drops=new T.LineSegments(rainGeo,new T.LineBasicMaterial({color:0x8eeaff,transparent:true,opacity:.35,depthWrite:false}));
  drops.frustumCulled=false;root.add(drops);
  const rainSurface=monsoon(root,m,college,city);
  const lit=m.ion.clone();lit.name='Lit crow';
  tree.birds.forEach(b=>b.traverse(o=>{if(o.isMesh)o.userData.rest=o.material;}));
  const hemi=scene.children.find(o=>o.isHemisphereLight),sun=scene.children.find(o=>o.isDirectionalLight);
  return function update(s,time,dt,cover,quality,impact){
    const r=s.sky,night=(!s.ritual&&!s.collected.length)||r.clear&&r.flash>.02;
    root.visible=night;
    const dark=night?(r.clear?r.flash/1.15:1):0;
    scene.environmentIntensity=.52-.29*dark;
    hemi.intensity=1.05-.73*dark;
    sun.intensity=(s.ink?2:3.1)*(1-.67*dark);sun.color.setHex(0xffd4a0).lerp(new T.Color(0x7198ff),dark);
    if(!night)return 0;
    scene.fog.color.setHex(0x202548);scene.fog.density=.018;
    rainSurface(time,quality,impact.origin,impact.age);
    for(let i=1;i<rain.length;i+=6){
      const dy=dt*(11+i%7);rain[i]-=dy;rain[i+3]-=dy;
      if(rain[i]<0){rain[i]+=22;rain[i+3]+=22;}
    }
    rainGeo.attributes.position.needsUpdate=true;
    messenger.position.set(0,2.96+.11*Math.sin(time*1.5)+(r.clear?(1-dark)*4:0),-1.57);
    messenger.userData.stroke.value=Math.sin(time*3.1)*.24+Math.sin(time*9.)*r.flash;
    messenger.rotation.y=.14*Math.sin(time*.85);
    messenger.rotation.z=.035*Math.sin(time*2.9);
    dial.position.set(0,2.88,-1.24);dial.rotation.z=time*.115+r.flash*.45;
    dial.scale.setScalar(.84+.07*r.flash);
    tree.root.rotation.y=.38+time*.095;
    tree.sun.rotation.set(0,-tree.root.rotation.y,time*.27);
    tree.sun.scale.setScalar(r.clear?1+2*(1-dark):.49+r.wave*.12);
    tree.birds.forEach((b,i)=>{
      const on=i<3*(r.wave-1);
      b.rotation.z=(on ? .16 : .03)*Math.sin(time*6+i);
      b.traverse(o=>{if(o.isMesh)o.material=on?lit:o.userData.rest;});
    });
    lamps.forEach(l=>l.intensity=65+Math.sin(time*3)*8+54*r.flash);
    return dark;
  };
}
