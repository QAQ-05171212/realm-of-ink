import * as T from 'three';
import data from './solar-bird.json' with {type:'json'};
import {kit,TAU} from './geometry.mjs';

export function solarBird(m){
  const root=new T.Group();root.name='Golden crow';
  const stroke={value:0};root.userData.stroke=stroke;
  for(const [name,{xyz,tri}] of Object.entries(data)){
    const geo=new T.BufferGeometry();
    geo.setAttribute('position',new T.Float32BufferAttribute(xyz,3));geo.setIndex(tri);geo.computeVertexNormals();
    const mat=m[name].clone();mat.side=T.DoubleSide;
    if(name==='gold'){mat.emissive.setHex(0xa74c0f);mat.emissiveIntensity=.36;mat.roughness=.23;}
    if(name==='bronze'){mat.metalness=.41;mat.roughness=.28;}
    mat.onBeforeCompile=shader=>{
      shader.uniforms.stroke=stroke;
      shader.vertexShader='uniform float stroke;\n'+shader.vertexShader.replace('#include <begin_vertex>',`
        #include <begin_vertex>
        float wing=smoothstep(.28,2.7,abs(position.x))*smoothstep(-1.1,.12,position.y);
        transformed.y+=wing*stroke;
        transformed.z-=wing*abs(stroke)*.56;
      `);
    };
    const part=new T.Mesh(geo,mat);part.name='Crown '+name;part.castShadow=true;root.add(part);
  }
  return root;
}

export function armillary(m){
  const k=kit(m,'Solar meridian');
  for(const r of [1.23,1.27,1.52,1.6]){
    k.mesh(new T.TorusGeometry(r,r===1.52?.034:.009,7,112),r===1.23?'glow':'gold');
  }
  for(let i=0;i<108;i++){
    const a=i*TAU/108,u=Math.sin(a),v=Math.cos(a);
    const r=i%9?1.385:1.465;
    k.box(i%3?'gold':'glow',r*u,r*v,0,i%9?.012:.027,i%9?.058:.45,.021,0,0,-a);
    if(i%9===0){
      k.mesh(new T.OctahedronGeometry(.099),'gold',u*1.69,v*1.69,0,.53,1.84,.74,0,0,-a);
      k.mesh(new T.OctahedronGeometry(.06),'ion',u*1.69,v*1.69,-.058,.44,1.55,.6,0,0,-a);
    }
  }
  return k.finish();
}

export function lotusBase(m){
  const k=kit(m,'Bronze lotus plinth');
  for(const [y,r,h] of [[.11,1.56,.18],[.23,1.34,.13],[.35,.99,.18],[.46,.78,.11]]){
    k.mesh(new T.CylinderGeometry(r*.98,r,h,48),'jade',0,y,0);
    k.mesh(new T.TorusGeometry(r,.029,6,72),'gold',0,y,0,1,1,1,Math.PI/2);
    k.mesh(new T.TorusGeometry(r,.008,5,72),'ion',0,y-.041,0,1,1,1,Math.PI/2);
  }
  for(let i=0;i<24;i++){
    const a=i*TAU/24,r=i%2?.56:.65;
    const u=Math.sin(a),v=Math.cos(a);
    k.path(i%2?'bronze':'gold',[[.16*u,.41,.16*v],[.51*u,.53,.51*v],[r*u,.81,r*v],[r*1.19*u,.96,r*1.19*v]],t=>.014+.138*Math.sin(Math.PI*t),10,7);
    k.path('glow',[[r*u,.42,r*v],[.79*u,.53,.79*v],[.87*u,.72,.87*v]],.008,7,5);
  }
  return k.finish();
}
