import * as T from 'three';
import {seeded,TAU} from './geometry.mjs';

export function starPosition(i){
  const x=i-2.5;
  return new T.Vector3(Math.sign(x)*(2.71+.74*Math.abs(x)),1.16+1.27*Math.abs(x),-1.1+.48*Math.cos(x));
}

// Analytic ballistic arcs, followed by a single inelastic rebound.
export function flight(y,up,t){
  const g=14,landing=(up+Math.sqrt(up*up+2*g*y))/g;
  if(t<=landing)return Math.max(0,y+up*t-g*t*t/2);
  const after=t-landing;
  return Math.max(0,.32*(g*landing-up)*after-g*after*after/2);
}

export function flashField(scene){
  const count=6,per=95,random=seeded(1924),origin=new T.Vector3();
  const sparks=new T.InstancedMesh(new T.OctahedronGeometry(1),new T.MeshStandardMaterial({name:'Gold and jade shards',roughness:.23,metalness:.36,emissive:0x752307,emissiveIntensity:.5}),per*count);
  const tails=new T.InstancedMesh(new T.OctahedronGeometry(1),new T.MeshBasicMaterial({transparent:true,opacity:.81,depthWrite:false,blending:T.AdditiveBlending}),per*count);
  sparks.frustumCulled=tails.frustumCulled=false;
  const palette=[0xffe3ab,0xffb14b,0x35fcfc,0xe95e27,0xc5ffff];
  const light=new T.PointLight(0xffaa43,0,10,2);scene.add(light);
  const pool=Array.from({length:count},(_,i)=>{
    const particles=Array.from({length:per},(_,j)=>{
      const a=random()*TAU,speed=.87+random()*4.67,tint=new T.Color(palette[j%5]);
      sparks.setColorAt(i*per+j,tint);
      tails.setColorAt(i*per+j,tint.multiplyScalar(3));
      return {x:Math.cos(a)*speed,z:Math.sin(a)*speed,y:random()*6.4-1,r:.014+random()**3*.094,spin:random()*25};
    });
    return {particles,start:-10,center:new T.Vector3()};
  });
  scene.add(sparks,tails);
  const dummy=new T.Object3D(),up=new T.Vector3(0,1,0),velocity=new T.Vector3(),zero=new T.Matrix4().makeScale(0,0,0);
  for(let i=0;i<per*count;i++){sparks.setMatrixAt(i,zero);tails.setMatrixAt(i,zero);}
  const state={origin,age:-1,active:0};
  let previous=0,lastTime=-10,lastSky;
  const animate=(s,time)=>{
    const r=s.sky,score=(r.wave-1)*6+r.broken;
    if(lastSky!==r){
      for(const entry of pool){entry.start=-10;light.intensity=0;}
      for(let i=0;i<per*count;i++){sparks.setMatrixAt(i,zero);tails.setMatrixAt(i,zero);}
      lastTime=-10;lastSky=r;previous=score;
    }
    if(score>previous){
      lastTime=time;
      for(let j=previous;j<score;j++){
        const i=j%6,entry=pool[i];entry.center.copy(starPosition(i));
        entry.start=time+(r.clear?Math.abs(i-2.5)*.04:0);
        light.position.copy(entry.center);
        origin.copy(entry.center);
      }
      if(r.clear)origin.set(0,0,0);
    }
    previous=score;
    state.age=time-lastTime<1.5?time-lastTime:-1;
    light.intensity=state.age<0?0:115*Math.exp(-8*state.age);
    state.active=0;
    for(const [i,entry] of pool.entries()){
      const t=time-entry.start;
      const lit=t>=0&&t<2.35;

      if(!lit&&entry.start<0)continue;
      if(!lit&&t>=2.35)entry.start=-10;
      for(const [j,particle] of entry.particles.entries()){
        const idx=i*per+j;
        if(!lit){sparks.setMatrixAt(idx,zero);tails.setMatrixAt(idx,zero);continue;}
        state.active++;
        const {x,z,y,r,spin}=particle;
        const spread=(1-Math.exp(-1.65*t))*.606;
        const dy=flight(entry.center.y,y,t),scale=r*Math.min(1,(2.35-t)*2);
        dummy.position.set(entry.center.x+spread*x,.085+dy+scale*.34,entry.center.z+spread*z);
        dummy.scale.set(scale,.46*scale,scale*1.33);dummy.rotation.set(spin*t,spin,t*13);
        dummy.updateMatrix();sparks.setMatrixAt(idx,dummy.matrix);
        if(t<.55&&dy>.02){
          velocity.set(x*Math.exp(-1.65*t),y-14*t,z*Math.exp(-1.65*t));
          dummy.scale.set(.009,.05*velocity.length()*(1-t/.55),.009);
          dummy.quaternion.setFromUnitVectors(up,velocity.normalize());dummy.updateMatrix();
          tails.setMatrixAt(idx,dummy.matrix);
        }else tails.setMatrixAt(idx,zero);
      }
    }
    sparks.visible=tails.visible=state.active>0;
    if(sparks.visible)sparks.instanceMatrix.needsUpdate=tails.instanceMatrix.needsUpdate=true;
  };
  return {animate,state};
}
