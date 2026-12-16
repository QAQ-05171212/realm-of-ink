import * as T from 'three';
import {Reflector} from 'three/addons/objects/Reflector.js';
import {silkCotton,verge,lanterns} from './grove.mjs';
import {seeded} from './geometry.mjs';

const files=import.meta.glob('../../code/Assets/RealmOfInk/Art/Kangleyuan/Resources/Monsoon/*.jpg',{query:'?url',import:'default',eager:true});
const loader=new T.TextureLoader();
function texture(name,color=false){
  const entry=Object.entries(files).find(([key])=>key.endsWith('/'+name+'.jpg'));
  if(!entry)throw Error('Missing surface '+name);
  const tex=loader.load(entry[1]);
  tex.wrapS=tex.wrapT=T.RepeatWrapping;tex.anisotropy=4;
  if(color)tex.colorSpace=T.SRGBColorSpace;
  return tex;
}

const rainShader={
  name:'Rain on flagstones',
  uniforms:{tDiffuse:{value:null},textureMatrix:{value:null},color:{value:null},clock:{value:0},stone:{value:null},relief:{value:null},surface:{value:null},useMirror:{value:1},wave:{value:-1},origin:{value:new T.Vector2()}},
  vertexShader:`uniform mat4 textureMatrix;
    varying vec4 projected;varying vec3 pos;
    void main(){projected=textureMatrix*vec4(position,1.);
      pos=(modelMatrix*vec4(position,1.)).xyz;
      gl_Position=projectionMatrix*viewMatrix*vec4(pos,1.);}`,
  fragmentShader:`uniform sampler2D tDiffuse,stone,relief,surface;
    uniform float clock,useMirror,wave;uniform vec2 origin;
    varying vec4 projected;varying vec3 pos;
    float hash(vec2 p){vec3 v=fract(p.xyx*vec3(.1031,.11369,.13787));v+=dot(v,v.yzx+19.19);return fract((v.x+v.y)*v.z);}
    vec2 ripple(vec2 p){
      vec2 cell=floor(p);float n=hash(cell);vec2 d=fract(p)-.32-.35*vec2(n,hash(cell+41.));
      float r=length(d);float t=fract(clock*1.68+n*15.);
      return d/(r+.001)*sin((r-t*.38)*82.)*exp(-38.*abs(r-t*.38))*(1.-t);
    }
    void main(){
      vec2 uv=pos.xz*.29;vec3 viewDir=normalize(cameraPosition-pos);
      vec3 flatColor=texture2D(stone,uv).rgb;
      vec3 normalTex=texture2D(relief,uv).rgb*2.-1.;
      vec3 arm=texture2D(surface,uv).rgb;
      float damp=clamp(.37+.46*arm.r-.32*arm.g+.28*sin(1.4*pos.x+.64*pos.z),.13,1.);
      vec2 rd=ripple(pos.xz*1.83)+ripple(pos.zx*2.36+1.3);
      vec2 d=pos.xz-origin;float radius=length(d);
      float shock=wave<0.?0.:exp(-abs(radius-wave*9.)*3.1)*max(0.,1.-wave*.68);
      vec2 bend=normalTex.xy*(.067-.053*damp)+rd*.022+shock*d/(radius+.1)*.037;
      float fresnel=pow(1.-abs(viewDir.y),3.);
      vec3 refl=vec3(0.);
      if(useMirror>.5){
        vec2 q=projected.xy/projected.w+bend;
        refl=texture2D(tDiffuse,q).rgb*.52;
        refl+=.24*(texture2D(tDiffuse,q+vec2(.002,.004)).rgb+texture2D(tDiffuse,q-vec2(.002,.004)).rgb);
      }
      float x=pos.x+normalTex.x*.39+rd.x*.05;
      vec3 neon=x<0.?vec3(.01,.69,.87):vec3(1.,.094,.039);
      float edge=abs(abs(x)-3.66);
      vec3 light=neon*exp(-edge*2.7)*.34+vec3(.87,.36,.05)*exp(-abs(x)*1.87)*.19;
      vec3 result=flatColor*(vec3(.084,.126,.18)+light*3.7)*arm.r;
      result+=light*.13+refl*mix(.12,.76,fresnel)*damp*arm.r;
      result+=vec3(.038,.16,.19)*length(rd)+vec3(.21,.83,1.)*shock*.56;
      gl_FragColor=vec4(result,1.);
    }`
};

export function monsoon(root,m,college,city){
  const rng=seeded(928);
  const brick=m.brick.clone();
  brick.map=texture('brick_wall_001_Diffuse',true);brick.normalMap=texture('brick_wall_001_nor_gl');
  brick.roughnessMap=texture('brick_wall_001_arm');brick.color.setHex(0xff916a);brick.normalScale.set(.86,.86);
  const glass=m.glass.clone();glass.roughness=.19;glass.metalness=.54;
  college.traverse(o=>{if(o.material===m.brick)o.material=brick;if(o.material===m.glass)o.material=glass;});
  const bark=m.wood.clone();bark.map=texture('bark_brown_02_Diffuse',true);bark.normalMap=texture('bark_brown_02_nor_gl');
  bark.map.repeat.set(2,5);bark.normalMap.repeat.set(2,5);bark.color.setHex(0xa79684);
  const paper=m.glow.clone();paper.color.setHex(0xce4d14);paper.emissive.setHex(0xff5b1c);paper.emissiveIntensity=1.24;
  const wood={...m,wood:bark},tree=silkCotton(wood),lamp=lanterns({...m,glow:paper}),ferns=verge();
  const lamps=[],distant=new T.Group(),middle=new T.Group();root.add(distant,middle);
  for(const side of [-1,1]){
    for(let i=0;i<4;i++){
      const b=tree.clone();b.position.set(side*(i===0?7.36:7.82),0,-5.63+5.39*i);
      b.scale.setScalar(i===0?1.24:.76+rng()*.18);b.rotation.y=rng()*6;(i>1?middle:root).add(b);
      const bank=ferns.clone();bank.position.set(side*5.5,.15,-7+5.56*i);(i>1?middle:root).add(bank);
    }
    for(let i=0;i<6;i++){
      const l=lamp.clone();l.position.set(side*(5.65+1.1*rng()),2.5+2.32*rng(),-4.3+i*1.84);
      l.scale.setScalar(.51+rng()*.43);lamps.push(l);root.add(l);
    }
    for(let i=0;i<5;i++){
      const l=tree.clone();l.position.set(side*(11.6+i*1.3),-.38,-14+i*5.94);
      l.scale.setScalar(1.3+rng()*.5);distant.add(l);
    }
  }
  const glassTower=m.tower.clone(),facade=document.createElement('canvas');
  facade.width=256;facade.height=1024;
  const ctx=facade.getContext('2d');ctx.fillStyle='#030819';ctx.fillRect(0,0,256,1024);
  for(let y=0;y<1024;y+=16)for(let x=0;x<256;x+=12){
    ctx.fillStyle=rng()<.26?(rng()<.74?'#7ac9fb':'#ffad67'):'#17274a';
    ctx.globalAlpha=.15+.8*rng();ctx.fillRect(x,y,9,10);
  }
  const windows=new T.CanvasTexture(facade);windows.colorSpace=T.SRGBColorSpace;
  windows.wrapS=windows.wrapT=T.RepeatWrapping;windows.repeat.set(.56,.113);
  glassTower.emissiveMap=windows;glassTower.emissive.setHex(0x99bcea);glassTower.emissiveIntensity=1.6;
  city.traverse(o=>{if(o.material===m.tower)o.material=glassTower;});
  const wet=new Reflector(new T.PlaneGeometry(17.9,26),{shader:rainShader,textureWidth:768,textureHeight:432,multisample:0,clipBias:.0002});
  wet.rotation.x=-Math.PI/2;wet.position.set(0,.069,-3);root.add(wet);
  const uniforms=wet.material.uniforms;
  uniforms.stone.value=texture('stone_tiles_03_Diffuse',true);uniforms.relief.value=texture('stone_tiles_03_nor_gl');
  uniforms.surface.value=texture('stone_tiles_03_arm');
  const render=wet.onBeforeRender;
  wet.onBeforeRender=function(renderer,scene,camera,...args){
    if(uniforms.useMirror.value===0||!camera.isPerspectiveCamera)return;
    // The physical stage reflects its surroundings, never the camera's hand rig.
    const rig=scene.getObjectByName('Eye rig');
    const was=rig?.visible;if(rig)rig.visible=false;
    try{render.call(wet,renderer,scene,camera,...args);}finally{if(rig)rig.visible=was;}
  };
  return function animate(time,quality,origin,age){
    distant.visible=quality==='cinematic';middle.visible=quality!=='performance';
    uniforms.useMirror.value=quality==='performance'?0:1;
    uniforms.clock.value=time;uniforms.wave.value=age;
    uniforms.origin.value.set(origin.x,origin.z);
    lamps.forEach((l,i)=>{l.rotation.z=.063*Math.sin(2.34*time+i);l.rotation.x=.06*Math.cos(1.5*time+i*.6);});
  };
}
