import * as T from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { pages, lanterns, relics, marks, obstacles, ARENA_Z, blend, gates } from './adventure-flow.mjs';
import { masonry } from './courtyard-view.mjs';

const rad=Math.PI/180, q=(x=0,y=0,z=0)=>new T.Quaternion().setFromEuler(new T.Euler(x*rad,y*rad,z*rad,'YXZ'));
const palettes={paper:0xf8e6bf,brick:0xad543d,jade:0x216f63,stone:0xcbbf9e,dark:0x20383c,gold:0xddaf5a,ground:0x73816c,leaf:0x496f58,red:0xbb342b};

// Visible rigid joints adapt the submitted task06 CombatRig; no Unity build is implied.
function character(scene,guardian,materials) {
  const root=new T.Group();scene.add(root);
  const meshCache=new Map();
  const mat=hex=>{
    if(!materials.has(hex))materials.set(hex,new T.MeshStandardMaterial({color:'#'+hex,roughness:.7,metalness:hex==='F5B451'?.42:0}));
    return materials.get(hex);
  };
  function joint(parent,name,x=0,y=0,z=0){const g=new T.Group();g.name=name;g.position.set(x,y,z);parent.add(g);return g;}
  function part(parent,color,x,y,z,w,h,d,sides=4,taper=1,roll=0,pitch=0){
    const key=sides+','+taper;
    if(!meshCache.has(key))meshCache.set(key,new T.CylinderGeometry(.5*taper,.5,1,sides,1,false));
    const m=new T.Mesh(meshCache.get(key),mat(color));m.position.set(x,y,z);m.scale.set(w,h,d);m.quaternion.copy(q(pitch,0,roll));
    m.castShadow=m.receiveShadow=true;parent.add(m);return m;
  }
  const trunk=joint(root,'Spine',0,guardian?1.36:.94),legs=[];
  let mask,flower,arm,wrist;
  if(!guardian){
    part(trunk,'152437',0,-.16,0,.83,.57,.56,8,.55);
    part(trunk,'18786F',0,.26,0,.43,.65,.37,8,1.5);
    part(trunk,'F5B451',0,.03,0,.53,.1,.46,8);
    part(trunk,'FFEDC0',0,.49,0,.8,.19,.5,8,.73);
    const head=joint(trunk,'Head',0,.79);
    part(head,'F4B07D',0,0,0,.38,.41,.4,8);part(head,'152437',0,.11,-.046,.47,.34,.46,8,.85);
    part(head,'152437',0,.32,-.06,.2,.16,.22,7);part(head,'DC3826',0,.26,-.06,.23,.08,.24,7);
    part(head,'152437',0,-.1,-.24,.16,.78,.17,6,1.35,0,-22);
    part(trunk,'DC3826',0,.61,0,.52,.15,.46,8);
    part(trunk,'DC3826',-.29,.2,-.48,.16,1.08,.05,4,.52,-29,20);
    for(let i=0;i<2;i++){
      const side=2*i-1;legs[i]=joint(root,'Hip',side*.16,.83);
      part(legs[i],'152437',0,-.36,0,.19,.77,.21,6,1.35);part(legs[i],'471C2B',0,-.74,.06,.22,.16,.34);
      const shoulder=joint(trunk,'Shoulder',side*.36,.47);
      part(shoulder,'18786F',0,-.24,0,.34,.56,.32,7,.69);part(shoulder,'F5B451',0,-.51,0,.35,.08,.33,7);
      if(i===0)shoulder.quaternion.copy(q(-21,0,-21));else arm=shoulder;
    }
    wrist=joint(arm,'Wrist',0,-.58);
    part(wrist,'471C2B',0,0,.38,.085,1.64,.085,8,1,0,90);
    part(wrist,'F5B451',0,0,1.1,.15,.23,.15,8,1,0,90);
    part(wrist,'FFEDC0',0,0,1.46,.23,.54,.23,8,.04,0,90);
  }else{
    part(trunk,'40546A',0,0,-.25,2.28,1.75,2.62,8,.8);mask=joint(trunk,'Skull',0,.6,1);
    part(mask,'152437',0,0,0,2,1.76,1.43,8,.91);part(mask,'AD8061',0,-.32,.65,1.21,.72,.79,7,.86);
    part(mask,'152437',0,-.12,1,.58,.26,.23,6,1.34);flower=joint(mask,'Kapok');
    for(let i=0;i<14;i++){
      const petal=joint(flower,'Petal');petal.quaternion.copy(q(0,0,i*360/14));
      part(petal,i%2?'9A2521':'DC3826',0,1.03,-.14,.88,1.3,.65,6,.12,0,-20);
      part(petal,'F5B451',0,1.03,.22,.16,.59,.14,5,.12);
    }
    part(mask,'F5B451',0,.55,.74,.32,.32,.13,4,1,45);
    for(let i=0;i<4;i++){
      const side=i%2?-1:1;legs[i]=joint(trunk,'Paw',side*.79,-.27,i<2?.55:-1.08);
      part(legs[i],'40546A',0,-.35,0,.7,1.3,.72,7,1.19);part(legs[i],'F5B451',0,-.63,0,.83,.16,.88,7);
      part(legs[i],'152437',0,-.88,.13,.86,.38,1.17,7,.8);
      if(i>=2)continue;
      part(mask,'FFEDC0',side*.51,.96,-.03,.46,1.25,.42,6,.01,-side*24,-9);
      part(mask,'F5B451',side*.46,.15,.78,.59,.17,.21,4,1,side*23);
      part(mask,'55FBDD',side*.46,.005,.77,.33,.12,.15,6,1,side*19);
      part(mask,'FFEDC0',side*.42,-.67,.91,.04,.49,.12,5,4);
    }
  }
  const key=(start,apex,end,t,peak)=>t<peak?q(...start).slerp(q(...apex),Math.min(1,t/peak)):q(...apex).slerp(q(...end),Math.min(1,(t-peak)/(1-peak)));
  return {root,animate(f,dt,time,walking=false,facing=0){
    const response=1-Math.exp(-22*dt),action=f?.action||'Idle',state=f?.state||'Pursue';
    const motion=f?(guardian?f.clock:f.motion):time;
    const walk=f?(guardian?state==='Pursue':action==='Run'):walking,step=walk?Math.sin(motion*13):0;
    const direction=f?(guardian?{x:f.player.x-f.boss.x,z:f.player.z-f.boss.z}:f.facing):{x:Math.sin(facing),z:Math.cos(facing)};
    if(Math.hypot(direction.x,direction.z)>.001)root.quaternion.slerp(q(0,Math.atan2(direction.x,direction.z)/rad),response);
    legs.forEach((leg,i)=>leg.quaternion.slerp(q(step*(i===0||i===3?32:-32)),response));
    let pose=q();
    if(guardian){
      const tilt=state==='Warn'?-24*Math.min(1,motion/(f?.warning||1)):state==='Strike'?24:state==='Stagger'?31:state==='Transform'?-28:step*3;
      mask.quaternion.slerp(q(tilt),response);flower.scale.setScalar(f?.second?1.21:.92);
      if(f?.second)flower.rotation.z+=dt*32*rad;
      pose=q(tilt*.38);if(state==='Dead')pose=q(0,0,93);
    }else{
      let shoulder=q(step*31,0,16),hand=q(-32,14);
      if(f?.swing){
        const u=motion/f.duration;
        shoulder=key([-18,0,62],[-48,0,21],[-12,0,10],u,.44);
        hand=key([-44,67,0],[33,-18,0],[15,-93,0],u,.43);
        pose=key([0,48,0],[17,-12,0],[0,-33,0],u,.44);
      }
      if(action==='Charge')shoulder=q(-74,0,110);
      if(action==='Dodge')pose=q(61,0,14);
      if(action==='Hurt')pose=q(-34);
      if(action==='Dead')pose=q(-88);
      arm.quaternion.slerp(shoulder,response);wrist.quaternion.slerp(hand,response);
    }
    const down=guardian?state==='Dead':action==='Dead';
    trunk.position.y=T.MathUtils.lerp(trunk.position.y,down?(guardian?.72:.21):(guardian?1.36:.94)+Math.abs(step)*.07+.025*Math.sin(motion*4),response);
    trunk.quaternion.slerp(pose,down?response*.23:response);
  }};
}

export function buildWorld(scene){
  const mats={},batches=new Map(),cameraObstacles=[],labels=[];
  for(const [name,color] of Object.entries(palettes))mats[name]=new T.MeshStandardMaterial({color,roughness:name==='gold'?.35:.82,metalness:name==='gold'?.5:0});
  mats.brick.map=masonry(12);mats.stone.map=masonry(2);
  const cube=new T.BoxGeometry(1,1,1);
  function staticMesh(geometry,material,x,y,z,sx=1,sy=1,sz=1,angle=0,cameraSolid=false){
    const g=geometry.index?geometry.toNonIndexed():geometry.clone();g.applyMatrix4(new T.Matrix4().compose(new T.Vector3(x,y,z),q(0,angle),new T.Vector3(sx,sy,sz)));
    if(!batches.has(material))batches.set(material,[]);batches.get(material).push(g);
    if(cameraSolid){const proxy=new T.Mesh(geometry,material);proxy.position.set(x,y,z);proxy.quaternion.copy(q(0,angle));proxy.scale.set(sx,sy,sz);proxy.updateMatrixWorld();cameraObstacles.push(proxy);}
  }
  const box=(m,x,y,z,w,h,d,angle=0)=>staticMesh(cube,m,x,y,z,w,h,d,angle,(h>=1&&w>.4&&d>.35)||(y>2.8&&w>3&&d>1));
  const lamps=[];
  function tag(text,color='#ffe5af'){
    const c=document.createElement('canvas');c.width=256;c.height=128;const ctx=c.getContext('2d');
    ctx.font='54px STKaiti,KaiTi,serif';ctx.textAlign='center';ctx.textBaseline='middle';ctx.shadowColor='#000';ctx.shadowBlur=8;ctx.fillStyle=color;ctx.fillText(text,128,65);
    const texture=new T.CanvasTexture(c);texture.colorSpace=T.SRGBColorSpace;
    const sprite=new T.Sprite(new T.SpriteMaterial({map:texture,depthWrite:false,toneMapped:false,transparent:true}));sprite.scale.set(2.3,1.15,1);labels.push(sprite);return sprite;
  }
  function light(x,z){
    box(mats.stone,x,.28,z,.5,.55,.5);box(mats.dark,x,.9,z,.18,.8,.18);
    box(mats.gold,x,1.38,z,.55,.08,.55);box(mats.jade,x,1.72,z,.7,.12,.7);
    const glow=new T.Mesh(new T.SphereGeometry(.14,8,6),new T.MeshBasicMaterial({color:0xffd991,toneMapped:false}));glow.position.set(x,1.53,z);scene.add(glow);lamps.push(glow);
  }
  box(mats.dark,0,-.35,35,20,.6,94);box(mats.ground,0,-.07,35,18,.16,94);
  for(let z=-9;z<81;z+=1.2){box(mats.stone,0,.035,z,3.65,.08,1.15);for(const side of [-1,1])box(mats.dark,side*2.13,.03,z,.22,.09,1.15);}
  for(const side of [-1,1]){
    box(mats.brick,side*9,.64,35,.45,1.3,94);box(mats.jade,side*9,1.34,35,.7,.17,94);
    for(let z=-8;z<80;z+=7){light(side*7.7,z);if(z%3===0)continue;
      box(mats.dark,side*10.8,1.6,z,.3,3.2,.3);
      staticMesh(new T.IcosahedronGeometry(1,1),mats.leaf,side*10.8,3.8,z,1.5,1.4,1.5);
      if(z<12||z>50)staticMesh(new T.IcosahedronGeometry(1,0),mats.red,side*10.8,4.6,z+.6,1.3,1,1.3);
    }
  }
  for(const p of [...pages,...lanterns])for(let k=1;k<7;k++)box(mats.stone,p.x*k/7,.027,p.z,.72,.06,.82);
  for(const side of [-1,1])for(const z of [-5,4,16,29,43,72]){
    box(mats.dark,side*4.5,.19,z,1.6,.38,.6);box(mats.gold,side*4.5,.41,z,1.7,.07,.68);
    for(let k=0;k<5;k++)staticMesh(new T.IcosahedronGeometry(.15,0),mats.red,side*4.5+(k-2)*.26,.57,z,1,1.3,1);
  }
  for(const side of [-1,1])for(const z of [4,30,64,89])staticMesh(new T.ConeGeometry(1,1,6),mats.dark,side*25,4,z,13,18,15,15);
  const doors=[];
  for(const z of [12,38,54]){
    const row=[];
    for(const side of [-1,1]){
      box(mats.brick,side*5.6,1.4,z,6.8,2.8,.6);box(mats.stone,side*2.1,1.5,z,.55,3,.72);
      box(mats.gold,side*2.1,2.95,z,.72,.12,.86);
      const door=new T.Mesh(cube,mats.jade);door.position.set(side*.97,1.25,z);door.scale.set(1.92,2.5,.3);door.castShadow=door.receiveShadow=true;scene.add(door);row.push(door);cameraObstacles.push(door);
    }
    box(mats.jade,0,3.16,z,5.5,.4,1.5);box(mats.gold,0,3.4,z,4.9,.08,1);
    const sign=tag(z===12?'学 · 思 · 行':z===38?'两界回廊':'红棉试炼');sign.position.set(0,3.9,z);scene.add(sign);
    doors.push(row);
  }
  // Layered roofs and porticos frame the final courtyard using the existing scene's vocabulary.
  for(const side of [-1,1]){
    box(mats.brick,side*4.8,3.1,81,4.6,6.2,4);
    box(mats.stone,side*4.8,.45,79,4.9,.9,5);
    for(let floor=0;floor<3;floor++)for(let k=0;k<3;k++){
      box(mats.dark,side*4.8+(k-1)*1.1,1.25+floor*1.65,78.95,.64,1,.12);
      box(mats.gold,side*4.8+(k-1)*1.1,.7+floor*1.65,78.87,.8,.09,.2);
    }
    for(let i=0;i<14;i++)box(mats.jade,side*4.8,6.1+i*.09,81,5.3-i*.22,.1,5.5-i*.18);
  }
  for(const x of [-2.4,-.8,.8,2.4])box(mats.stone,x,1.8,79.7,.3,3.6,.3);
  for(let i=0;i<12;i++)box(mats.jade,0,3.7+i*.09,81,7.2-i*.14,.1,5-i*.2);
  const inscription=tag('万象归元');inscription.position.set(0,4.7,78.5);scene.add(inscription);
  const walls=obstacles.map(b=>{
    const material=new T.MeshStandardMaterial({color:b.ink?0x3d8591:0xb46c49,roughness:.55});
    const m=new T.Mesh(cube,material);m.position.set((b.x0+b.x1)/2,1.45,(b.z0+b.z1)/2);m.scale.set(b.x1-b.x0,2.9,b.z1-b.z0);m.castShadow=m.receiveShadow=true;scene.add(m);cameraObstacles.push(m);return m;
  });
  const tokens=[];
  for(const p of [...pages,...lanterns,...relics]){
    const group=new T.Group();group.position.set(p.x,0,p.z);scene.add(group);
    box(mats.stone,p.x,.25,p.z,.95,.5,.95);box(mats.jade,p.x,.54,p.z,1.1,.14,1.1);
    const color=p.id.includes('lamp')?0x78e9df:p.text?0xffd390:0xf2b45c;
    const gem=new T.Mesh(new T.OctahedronGeometry(.3),new T.MeshStandardMaterial({color,emissive:color,emissiveIntensity:.55,metalness:.45,roughness:.25}));
    gem.position.y=1.2;group.add(gem);
    const label=tag(p.title,p.ink?'#9ef2f7':'#ffe5af');label.position.y=2.1;group.add(label);tokens.push({p,group,gem});
  }
  const altar=new T.Mesh(new T.CylinderGeometry(.95,1.1,.45,48),mats.gold);altar.position.set(0,.28,9.4);scene.add(altar);
  const observe=new T.Mesh(new T.CylinderGeometry(1,1.15,.25,48),mats.gold);observe.position.set(0,.17,44);scene.add(observe);
  const observatory=[];
  for(const p of marks){
    const node=new T.Group();node.position.set(p.x,p.y,p.z);scene.add(node);
    const mesh=new T.Mesh(new T.TorusGeometry(.45,.055,8,40),new T.MeshBasicMaterial({color:0x76e6e4,toneMapped:false}));
    mesh.userData.mark=p.id;node.add(mesh);
    const orb=new T.Mesh(new T.SphereGeometry(.28,16,12),new T.MeshBasicMaterial({color:0xffd587,toneMapped:false}));orb.userData.mark=p.id;node.add(orb);
    const label=tag(p.title);label.position.y=.92;node.add(label);observatory.push({p,node,mesh,orb});
  }
  const ring=(radius,color)=>new T.Mesh(new T.RingGeometry(Math.max(.01,radius-.07),radius,80),new T.MeshBasicMaterial({color,side:T.DoubleSide,transparent:true,opacity:.75,depthWrite:false}));
  const groundRing=ring(10.8,0xdfb567);groundRing.rotation.x=-Math.PI/2;groundRing.position.set(0,.06,ARENA_Z);scene.add(groundRing);
  for(let i=1;i<=4;i++){const r=ring(i*2.2,0x6d9484);r.rotation.x=-Math.PI/2;r.position.set(0,.055,ARENA_Z);scene.add(r);}
  const warning=ring(1,0xff593f);warning.rotation.x=-Math.PI/2;scene.add(warning);
  const fill=new T.Mesh(new T.CircleGeometry(1,64),new T.MeshBasicMaterial({color:0xe13e2d,transparent:true,opacity:.18,depthWrite:false,side:T.DoubleSide}));fill.rotation.x=-Math.PI/2;scene.add(fill);
  const shield=new T.Mesh(new T.IcosahedronGeometry(1.24,1),new T.MeshBasicMaterial({color:0x70f4df,wireframe:true,transparent:true,opacity:.65}));scene.add(shield);
  const sword=new T.Mesh(new T.ConeGeometry(.12,1.6,5),new T.MeshBasicMaterial({color:0xaaffeb}));scene.add(sword);
  const portal=new T.Group();portal.position.set(0,1.4,78);scene.add(portal);
  for(const r of [1.2,1.34])portal.add(new T.Mesh(new T.TorusGeometry(r,.035,10,80),new T.MeshBasicMaterial({color:0xffd990,toneMapped:false})));
  for(const [material,geometries] of batches){const mesh=new T.Mesh(mergeGeometries(geometries),material);mesh.receiveShadow=mesh.castShadow=true;scene.add(mesh);geometries.forEach(g=>g.dispose());}
  const rigMaterials=new Map(),hero=character(scene,false,rigMaterials),boss=character(scene,true,rigMaterials);
  boss.root.position.set(0,0,ARENA_Z+4);boss.root.rotation.y=Math.PI;
  const day=new T.Color(0xffe6bd),night=new T.Color(0x183a55),temp=new T.Color();
  let previousBlend=-1;
  const labelPosition=new T.Vector3();
  return {hero,boss,cameraObstacles,marks:observatory.flatMap(p=>[p.mesh,p.orb]),update(s,dt,time,walking,facing,cameraPosition){
    const ink=blend(s),opened=gates(s);
    if(ink!==previousBlend){
      previousBlend=ink;scene.background.copy(day).lerp(night,ink);scene.fog.color.copy(scene.background);
      for(const [name,material] of Object.entries(mats))material.color.setHex(palettes[name]).lerp(temp.setHex(name==='brick'?0x355972:name==='gold'?0xa3d8ce:0x3b7787),ink*.67);
    }
    doors.forEach((row,i)=>row.forEach((door,j)=>door.position.x=T.MathUtils.lerp(door.position.x,(j===0?-1:1)*(opened[i]?3.08:.97),1-Math.exp(-5*dt))));
    walls.forEach((m,i)=>m.visible=obstacles[i].ink===s.ink);
    tokens.forEach(({p,group,gem})=>{
      group.visible=!(s.collected.includes(p.id)||s.lamps.includes(p.id)||s.relics.includes(p.id))&&(!('ink'in p)||p.ink===s.ink);
      gem.position.y=1.2+.12*Math.sin(time*2+p.x);gem.rotation.y=time*.7;
    });
    observatory.forEach(({p,node,mesh},i)=>{
      node.visible=!s.calibrated;mesh.rotation.z=time*(i%2?-.25:.25);
      mesh.material.color.setHex(i<s.alignment?0x94efb4:i===s.alignment?0xffdb88:0x668390);
    });
    const fight=s.fight;
    hero.root.position.set(s.x,.06,s.z);hero.animate(fight,dt,time,walking,facing);
    if(fight){boss.root.position.set(fight.boss.x,.06,ARENA_Z+fight.boss.z);boss.animate(fight,dt,time);}
    boss.root.visible=!s.bossDefeated||Boolean(fight);
    const warn=fight&&['Warn','Strike'].includes(fight.state);
    warning.visible=fill.visible=Boolean(warn);
    if(warn){
      warning.position.set(fight.target.x,.12,ARENA_Z+fight.target.z);warning.scale.setScalar(fight.radius);
      fill.position.copy(warning.position);fill.position.y=.095;fill.scale.setScalar(fight.radius*Math.min(1,fight.clock/fight.warning));
      warning.material.color.setHex(fight.state==='Strike'?0xffe5c1:0xff593f);
    }
    shield.visible=Boolean(fight&&fight.ward>0);shield.position.set(s.x,1.1,s.z);shield.rotation.y=time*.6;
    sword.visible=Boolean(fight&&fight.flight>0);
    if(sword.visible){sword.position.set(fight.sword.x,1.1,ARENA_Z+fight.sword.z);sword.quaternion.setFromUnitVectors(new T.Vector3(0,1,0),new T.Vector3(fight.velocity.x,0,fight.velocity.z).normalize());}
    portal.visible=s.bossDefeated;portal.rotation.z=time*.17;
    for(const label of labels)label.material.opacity=T.MathUtils.smoothstep(label.getWorldPosition(labelPosition).distanceTo(cameraPosition),2,4.3);
  }};
}
