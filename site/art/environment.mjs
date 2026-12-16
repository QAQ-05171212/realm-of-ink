import * as T from 'three';
import { kit, seeded, TAU } from './geometry.mjs';

export function buildEnvironment(scene, materials, quality = 'balanced') {
  const random = seeded(20261216), environment = new T.Group(); environment.name = 'MountainSeaEnvironment'; scene.add(environment);
  const skyMaterial = new T.ShaderMaterial({ side:T.BackSide,depthWrite:false, uniforms:{uTime:{value:0},uInk:{value:0},uNight:{value:0}},
    vertexShader:'varying vec3 vDirection; void main(){vDirection=position; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.0);}',
    fragmentShader:`varying vec3 vDirection; uniform float uNight; uniform float uTime; uniform float uInk;
      float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
      float noise(vec2 p){vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+1.),f.x),f.y);}
      void main(){vec3 d=normalize(vDirection);float h=max(0.,d.y);vec3 low=vec3(.64,.69,.59),high=vec3(.12,.25,.27);vec3 color=mix(low,high,pow(h,.45));
      float clouds=noise(d.xz/(max(.13,d.y)+.16)*4.+vec2(uTime*.002,0));clouds+=noise(d.xz*23.+uTime*.001)*.25; color+=smoothstep(.48,.92,clouds)*.09*(1.-h);
      vec3 sun=normalize(vec3(-.32,.43,.84));float glow=pow(max(0.,dot(d,sun)),22.);color+=vec3(.34,.23,.09)*glow; color=mix(color,vec3(.77,.76,.67),uInk*.6);vec3 night=mix(vec3(.055,.019,.14),vec3(.002,.003,.026),smoothstep(.0,.74,h));
      night+=vec3(.022,.039,.083)*clouds;
      gl_FragColor=vec4(mix(color,night,uNight),1.);}` });
  const sky = new T.Mesh(new T.SphereGeometry(440,40,24),skyMaterial); sky.name='AtmosphericSky'; environment.add(sky);
  const moonMaterial=new T.MeshBasicMaterial({color:0xeed5a0,toneMapped:false});
  const moon=new T.Mesh(new T.SphereGeometry(10,40,32),moonMaterial);moon.position.set(-48,57,158);environment.add(moon);
  const halo=new T.Mesh(new T.RingGeometry(10.6,10.72,100),new T.MeshBasicMaterial({color:0xb9a475,transparent:true,opacity:.42,side:T.DoubleSide,depthWrite:false}));halo.position.copy(moon.position);environment.add(halo);
  const mountains=kit(materials,'ShanHaiPeaks');
  const geometry=new T.SphereGeometry(1,28,24), positions=geometry.getAttribute('position');
  for(let i=0;i<positions.count;i++){
    const x=positions.getX(i),y=positions.getY(i),z=positions.getZ(i),grain=Math.sin(x*17+z*7)*Math.sin(y*23-x*5)*.08;
    const taper=.65+.35*(1-(y+1)*.5); positions.setXYZ(i,x*taper*(1+grain*2),y,z*taper*(1+grain*2));
  }
  geometry.computeVertexNormals();
  const mountainMaterials=[0x416462,0x66817b,0x889a88].map((color,i)=>{const mat=materials.rock.clone();mat.name='mountain_'+i;mat.color.setHex(color);mat.roughness=1;return mat;});
  for(let ring=0;ring<3;ring++)for(let i=0;i<14;i++){
    const a=i/14*TAU,x=Math.sin(a)*(75+ring*55),z=44+Math.cos(a)*(100+ring*45),h=22+random()*35;
    mountains.mesh(geometry,mountainMaterials[ring],x,-7+h*.43,z,17+random()*17,h*.75,18+random()*17,0,random(),.12*(random()-.5));
  }
  environment.add(mountains.finish());
  // Distant clouds are geometry and shader generated. They are never pre-rendered game screenshots.
  const mistCount=quality==='performance'?26:48,mistPositions=new Float32Array(mistCount*3),sizes=new Float32Array(mistCount);
  for(let i=0;i<mistCount;i++){
    mistPositions[i*3]=(random()-.5)*145;mistPositions[i*3+1]=2+random()*9;mistPositions[i*3+2]=-15+random()*180;sizes[i]=20+random()*35;
  }
  const mistGeometry=new T.BufferGeometry();mistGeometry.setAttribute('position',new T.BufferAttribute(mistPositions,3));mistGeometry.setAttribute('aSize',new T.BufferAttribute(sizes,1));
  const mistMaterial=new T.ShaderMaterial({transparent:true,depthWrite:false,uniforms:{uTime:{value:0},uRatio:{value:1},uInk:{value:0}},
    vertexShader:`attribute float aSize;uniform float uTime;uniform float uRatio;varying float vAlpha;
      void main(){vec3 p=position;p.x+=sin(uTime*.025+position.z)*2.;vec4 view=modelViewMatrix*vec4(p,1.);gl_Position=projectionMatrix*view;gl_PointSize=min(450.,aSize*300.*uRatio/max(1.,-view.z));vAlpha=smoothstep(8.,30.,-view.z);}`,
    fragmentShader:`uniform float uInk;varying float vAlpha;void main(){vec2 uv=(gl_PointCoord-.5)*2.;float a=exp(-dot(uv,uv)*4.)*(1.-smoothstep(.7,1.,length(uv)))*.18*vAlpha;gl_FragColor=vec4(mix(vec3(.65,.73,.68),vec3(.7,.71,.64),uInk),a);}`});
  const mist=new T.Points(mistGeometry,mistMaterial);mist.name='ValleyMist';mist.renderOrder=1;environment.add(mist);
  const waterMaterial=materials.water;
  waterMaterial.onBeforeCompile=shader=>{
    shader.uniforms.uArtTime={value:0};waterMaterial.userData.shader=shader;
    shader.vertexShader=shader.vertexShader.replace('#include <common>','#include <common>\nuniform float uArtTime; varying vec3 vWaterPosition;');
    shader.vertexShader=shader.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\nvWaterPosition=position; transformed.z+=sin(position.x*.7+uArtTime*.6)*.018+cos(position.y*1.2-uArtTime*.4)*.012;');
    shader.fragmentShader=shader.fragmentShader.replace('#include <common>','#include <common>\nuniform float uArtTime; varying vec3 vWaterPosition;');
    shader.fragmentShader=shader.fragmentShader.replace('#include <normal_fragment_begin>','#include <normal_fragment_begin>\nnormal=normalize(normal+vec3(sin(vWaterPosition.x*1.8+uArtTime*.8)*.09,cos(vWaterPosition.y*1.6-uArtTime*.5)*.08,0.));');
  };
  const waters=[];
  for(const side of [-1,1]){
    const water=new T.Mesh(new T.PlaneGeometry(17,100,40,60),waterMaterial);water.rotation.x=-Math.PI/2;water.position.set(side*18,-.12,32);water.receiveShadow=true;water.name='LotusPond';environment.add(water);waters.push(water);
  }
  const ponds=kit(materials,'LotusGarden'),pad=new T.CircleGeometry(.35,14,0,TAU*.93);
  for(let i=0;i<70;i++){
    const side=i%2?1:-1,x=side*(10.7+random()*12),z=-8+random()*83;
    ponds.mesh(pad,'moss',x,-.05,z,1,1,1,-Math.PI/2,0,random()*TAU,true);
    if(i%5===0){for(let j=0;j<7;j++){
      const a=j/7*TAU;ponds.orb('ivory',x+Math.sin(a)*.1,.1,z+Math.cos(a)*.1,.055,.13,.06);
    }ponds.orb('gold',x,.09,z,.055,.04,.055);}
  }
  environment.add(ponds.finish());
  const particleCount=quality==='performance'?90:220,particles=new Float32Array(particleCount*3),origin=[];
  for(let i=0;i<particleCount;i++){const p=[(random()-.5)*25,.3+random()*7,-10+random()*100];origin.push(p);particles.set(p,i*3);}
  const particlesGeometry=new T.BufferGeometry();particlesGeometry.setAttribute('position',new T.BufferAttribute(particles,3));
  const particlesMaterial=new T.PointsMaterial({color:0xd1b87a,size:.035,transparent:true,opacity:.65,depthWrite:false});
  const motes=new T.Points(particlesGeometry,particlesMaterial);motes.name='FloatingPollen';environment.add(motes);
  return {root:environment,update(time,ink,camera,night=0){
    skyMaterial.uniforms.uNight.value=night;
    skyMaterial.uniforms.uTime.value=time;skyMaterial.uniforms.uInk.value=ink;sky.position.copy(camera.position);
    halo.lookAt(camera.position);mistMaterial.uniforms.uTime.value=time;mistMaterial.uniforms.uInk.value=ink;
    waterMaterial.userData.shader&&(waterMaterial.userData.shader.uniforms.uArtTime.value=time);
    for(let i=0;i<particleCount;i++){particles[i*3]=origin[i][0]+Math.sin(time*.16+i)*.35;particles[i*3+1]=origin[i][1]+Math.sin(time*.23+i*.7)*.45;}
    particlesGeometry.attributes.position.needsUpdate=true;
  }};
}
