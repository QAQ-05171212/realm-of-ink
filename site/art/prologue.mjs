import * as T from 'three';
import {school,skyline,bronze} from './east-campus.mjs';
import {seeded} from './geometry.mjs';

export function prologue(scene,m){
  const root=new T.Group(),college=school(m),tree=bronze(m),city=skyline(m),random=seeded(337);
  root.add(college,tree.root,city);scene.add(root);
  college.position.set(0,0,10.8);college.scale.setScalar(.59);
  tree.root.position.set(0,.12,.1);tree.root.scale.set(1,.795,1);
  const lamps=[];
  for(const s of [-1,1]){
    const light=new T.PointLight(s<0?0x00eaff:0xff125f,95,23);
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
  const wet=new T.Mesh(new T.PlaneGeometry(18,26),new T.ShaderMaterial({
    transparent:true,depthWrite:false,uniforms:{clock:{value:0}},
    vertexShader:'varying vec3 p; void main(){p=(modelMatrix*vec4(position,1.)).xyz;gl_Position=projectionMatrix*viewMatrix*vec4(p,1.);}',
    fragmentShader:`varying vec3 p; uniform float clock;
    float noise(vec2 q){return fract(sin(dot(q,vec2(17.1,123.4)))*4572.18);}
    void main(){
      float n=noise(floor(p.xz*vec2(7.,133.))+floor(clock*9.));
      float x=p.x+(n-.5)*.25+.028*sin(54.*p.z+clock*2.);
      vec3 c=vec3(.002,.007,.029);
      float w=abs(abs(x)-3.68);
      c+=mix(vec3(0.,.76,.94),vec3(.97,.02,.18),step(0.,x))*(.42/(1.+6.*w*w)+1.1*exp(-22.*w))*(.19+n*n);
      c+=vec3(.73,.32,.04)*exp(-abs(x)*1.8)*n*n;
      vec2 grid=abs(fract(p.xz*vec2(.54,1.))-.5);
      c*=1.-.69*smoothstep(.484,.499,max(grid.x,grid.y));
      gl_FragColor=vec4(c,.78);
    }`}));
  wet.rotation.x=-Math.PI/2;wet.position.set(0,.062,-3);root.add(wet);
  const lit=m.ion.clone();lit.name='Lit crow';
  tree.birds.forEach(b=>b.traverse(o=>{if(o.isMesh)o.userData.rest=o.material;}));
  const hemi=scene.children.find(o=>o.isHemisphereLight),sun=scene.children.find(o=>o.isDirectionalLight);
  return function update(s,time,dt,cover){
    const r=s.sky,night=(!s.ritual&&!s.collected.length)||r.clear&&r.flash>.02;
    root.visible=night;
    const dark=night?(r.clear?r.flash/1.15:1):0;
    scene.environmentIntensity=.52-.45*dark;
    hemi.intensity=1.05-.91*dark;
    sun.intensity=(s.ink?2:3.1)*(1-.86*dark);sun.color.setHex(0xffd4a0).lerp(new T.Color(0x7198ff),dark);
    if(!night)return 0;
    scene.fog.color.setHex(0x10133f);scene.fog.density=.015;
    wet.material.uniforms.clock.value=time;
    for(let i=1;i<rain.length;i+=6){
      const dy=dt*(11+i%7);rain[i]-=dy;rain[i+3]-=dy;
      if(rain[i]<0){rain[i]+=22;rain[i+3]+=22;}
    }
    rainGeo.attributes.position.needsUpdate=true;
    tree.root.rotation.y=.38+time*.095;
    tree.sun.rotation.set(0,-tree.root.rotation.y,time*.27);
    tree.sun.scale.setScalar(r.clear?1+2*(1-dark):.49+r.wave*.12);
    tree.birds.forEach((b,i)=>{
      const on=i<3*(r.wave-1);
      b.rotation.z=(on ? .16 : .03)*Math.sin(time*6+i);
      b.traverse(o=>{if(o.isMesh)o.material=on?lit:o.userData.rest;});
    });
    lamps.forEach(l=>l.intensity=82+Math.sin(time*3)*8+120*r.flash);
    return dark;
  };
}
