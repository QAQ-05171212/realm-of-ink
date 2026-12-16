import {awakening} from './art/awakening.mjs';
import * as T from 'three';
import { pages, lanterns, relics, marks, obstacles, ARENA_Z, blend, gates } from './adventure-flow.mjs';
import { kit, seeded, TAU, stats } from './art/geometry.mjs';
import { makeMaterials, calligraphy } from './art/materials.mjs';
import { buildHuaishi, buildGate, buildPavilion, buildBanyan, buildLantern } from './art/campus.mjs';
import { buildYinglong, buildWenyao, buildScholar, buildGuardian } from './art/creatures.mjs';
import {prologue} from './art/prologue.mjs';
import { buildEnvironment } from './art/environment.mjs';

export function buildWorld(scene, quality = 'balanced') {
  const materials=makeMaterials(),cameraObstacles=[],labels=[],random=seeded(1924),architecture=new T.Group();
  architecture.name='KangleyuanArchitecture';scene.add(architecture);
  const environment=buildEnvironment(scene,materials,quality),k=kit(materials,'CourtyardStonework'),cube=new T.BoxGeometry(1,1,1);
  function proxy(x,y,z,w,h,d){const m=new T.Mesh(cube);m.position.set(x,y,z);m.scale.set(w,h,d);m.updateMatrixWorld();cameraObstacles.push(m);return m;}
  function inscription(text,x,y,z,w,h){
    const m=new T.Mesh(new T.PlaneGeometry(w,h),calligraphy(text));m.position.set(x,y,z);m.rotation.y=Math.PI;architecture.add(m);return m;
  }
  function label(text){
    const sprite=new T.Sprite(new T.SpriteMaterial({map:calligraphy(text,{width:512,height:128,size:70,background:null}).map,depthWrite:false,toneMapped:false,transparent:true}));
    sprite.scale.set(1.9,.48,1);labels.push(sprite);return sprite;
  }
  // The walkable footprint and every puzzle coordinate retain their existing contract.
  k.box('stone',0,-.11,35,18,.22,94);
  k.box('moss',0,-.15,35,70,.15,110);
  k.box('stone',0,.005,35,3.8,.08,93);
  for(const side of [-1,1]){
    k.box('dark',side*2.04,.045,35,.12,.06,94);k.box('gold',side*2.14,.043,35,.025,.04,94);
    k.box('stone',side*8.85,.2,35,.3,.4,94);k.box('wood',side*8.9,.84,35,.1,.12,94);
    for(let z=-10;z<82;z+=2.1){k.box('stone',side*8.9,.54,z,.2,.8,.2);k.orb('stone',side*8.9,.99,z,.15,.1,.15);}
  }
  for(let i=0;i<94;i++){
    const z=-10+i;for(const side of [-1,1]){k.box('gold',side*1.85,.052,z,.035,.025,.18);}
    if(i%7===0)k.box('dark',0,.048,z,3.65,.02,.035);
  }
  for(const p of [...pages,...lanterns,...relics]){
    for(let i=0;i<7;i++)k.box('stone',p.x*(i+1)/7,.025,p.z,.86,.08,.85);
  }
  for(const side of [-1,1])for(const z of [-4,4,20,35,43,73]){
    k.box('stone',side*5,.18,z,1.5,.36,.64);k.box('wood',side*5,.43,z,1.7,.16,.72);
  }
  const grass=new T.BufferGeometry();grass.setAttribute('position',new T.Float32BufferAttribute([-.035,0,0,.035,0,0,.04,.32,.03,.04,.32,.03,.035,0,0,.075,.51,.08],3));grass.setAttribute('uv',new T.Float32BufferAttribute([0,0,1,0,.5,.65,.5,.65,1,0,.5,1],2));grass.computeVertexNormals();
  const grassMaterial=materials.moss.clone();grassMaterial.name='garden_grass';grassMaterial.side=T.DoubleSide;
  for(const side of [-1,1])for(const z of [-1,10,16,29,41,50,75]){
    k.box('dark',side*4,.075,z,1.8,.15,2.5);k.box('moss',side*4,.16,z,1.63,.07,2.3);
    for(let j=0;j<110;j++)k.mesh(grass,grassMaterial,side*4+(random()-.5)*1.55,.18,z+(random()-.5)*2.1,.65+random()*.5,.65+random()*.6,.65+random()*.5,0,random()*TAU,0,true);
    for(let j=0;j<4;j++){
      const x=side*4+(random()-.5)*1.1,pz=z+(random()-.5)*1.5;
      k.path('moss',[[x,.17,pz],[x+.02,.36,pz],[x,.51,pz]],.012,8,4);
      for(let petal=0;petal<5;petal++){const a=petal/5*TAU;k.orb('red',x+Math.sin(a)*.065,.53,pz+Math.cos(a)*.065,.055,.04,.055);}k.orb('gold',x,.55,pz,.027);
    }
  }
  const hall=buildHuaishi(materials);hall.position.set(0,0,88);architecture.add(hall);proxy(0,5,88,29,12,10);
  const entryHall=buildHuaishi(materials);entryHall.position.set(-19,-.05,-1);entryHall.rotation.y=.42;entryHall.scale.setScalar(.82);architecture.add(entryHall);proxy(-19,4,-1,21,10,8);
  const pavilion=buildPavilion(materials);pavilion.position.set(16,0,4);architecture.add(pavilion);
  const pavilion2=pavilion.clone();pavilion2.position.set(-17,0,43);architecture.add(pavilion2);
  const treeA=buildBanyan(materials,1924),treeB=buildBanyan(materials,2026);
  for(const side of [-1,1])for(const z of [-6,17,38,59,80]){
    const tree=(z===17||z===59?treeA:treeB).clone();tree.position.set(side*(12+random()*3),0,z);const s=.9+random()*.25;tree.scale.setScalar(s);architecture.add(tree);
  }
  const lantern=buildLantern(materials);
  for(const side of [-1,1])for(let z=-8;z<81;z+=6.6){const lamp=lantern.clone();lamp.position.set(side*7.9,0,z);architecture.add(lamp);}
  for(let i=0;i<3;i++)k.box('glow',0,.061,13.25+.65*i,3.7,.016,.048);
  const doors=[];
  for(const [i,z] of [12,38,54].entries()){
    const gate=buildGate(materials,['学 · 思 · 行','两 界 回 廊','红 棉 试 炼'][i]);gate.position.z=z;architecture.add(gate);
    proxy(-5.7,1.5,z,7.2,3,.9);proxy(5.7,1.5,z,7.2,3,.9);proxy(0,4,z,6.5,1.6,2.3);
    const pair=[];
    for(const side of [-1,1]){
      const door=new T.Group();door.position.set(side*.97,0,z);scene.add(door);pair.push(door);
      const panel=new T.Mesh(new T.BoxGeometry(1.92,3.1,.2),materials.jade);panel.position.y=1.55;panel.castShadow=panel.receiveShadow=true;door.add(panel);cameraObstacles.push(panel);
      for(const x of [-.84,.84]){const bar=new T.Mesh(new T.BoxGeometry(.055,2.95,.07),materials.gold);bar.position.set(x,1.55,-.13);door.add(bar);}
      for(const y of [.15,2.95]){const bar=new T.Mesh(new T.BoxGeometry(1.72,.055,.07),materials.gold);bar.position.set(0,y,-.13);door.add(bar);}
      const handle=new T.Mesh(new T.TorusGeometry(.12,.025,7,24),materials.gold);handle.position.set(-side*.6,1.4,-.16);door.add(handle);
      const cloud=new T.Mesh(new T.TorusGeometry(.49,.025,6,48,Math.PI*1.6),materials.gold);cloud.position.set(0,2.17,-.16);cloud.scale.y=.56;door.add(cloud);
    }
    doors.push(pair);
  }
  const walls=obstacles.map((b,i)=>{
    const root=new T.Group();root.position.set((b.x0+b.x1)/2,0,(b.z0+b.z1)/2);scene.add(root);
    const material=materials.brick.clone();if(b.ink)material.color.setHex(0x789c93);
    const mesh=new T.Mesh(new T.BoxGeometry(b.x1-b.x0,2.5,b.z1-b.z0),material);mesh.position.y=1.25;mesh.castShadow=mesh.receiveShadow=true;root.add(mesh);cameraObstacles.push(mesh);
    for(const y of [.25,2.46]){const trim=new T.Mesh(new T.BoxGeometry(b.x1-b.x0+.1,.13,b.z1-b.z0+.16),materials.stone);trim.position.y=y;root.add(trim);}
    const motif=new T.Mesh(new T.TorusGeometry(.65,.08,8,40),materials.jade);motif.position.set(0,1.37,-.5);root.add(motif);
    return {root,mesh};
  });
  const tokens=[];
  for(const p of [...pages,...lanterns,...relics]){
    k.box('stone',p.x,.24,p.z,.9,.48,.9);k.box('jade',p.x,.53,p.z,1,.12,1);
    const group=new T.Group();group.position.set(p.x,0,p.z);scene.add(group);
    const gem=new T.Group();gem.position.y=1.15;group.add(gem);
    if(p.id.includes('lamp')){
      const ring=new T.Mesh(new T.TorusGeometry(.29,.026,8,48),materials.gold);gem.add(ring);
      gem.add(new T.Mesh(new T.SphereGeometry(.13,16,12),materials.glow));
    }else{
      for(const side of [-1,1]){
        const book=new T.Mesh(new T.BoxGeometry(.27,.035,.4),materials.ivory);book.position.x=side*.13;book.rotation.z=side*.14;gem.add(book);
        for(let i=0;i<4;i++){const line=new T.Mesh(new T.BoxGeometry(.17,.006,.008),materials.gold);line.position.set(side*.13,.028,-.13+i*.07);gem.add(line);}
      }
      const ring=new T.Mesh(new T.TorusGeometry(.35,.012,6,40),materials.gold);ring.rotation.x=Math.PI/2;ring.position.y=-.12;gem.add(ring);
    }
    const title=label(p.title);title.position.y=1.86;group.add(title);tokens.push({p,group,gem});
  }
  const altar=new T.Mesh(new T.CylinderGeometry(.95,1.1,.4,48),materials.gold);altar.position.set(0,.25,9.4);scene.add(altar);
  const altarTop=new T.Mesh(new T.CylinderGeometry(.84,.84,.035,48),materials.dark);altarTop.position.set(0,.47,9.4);scene.add(altarTop);
  for(let i=0;i<8;i++){const a=i/8*TAU;k.box('gold',Math.sin(a)*.72,.495,9.4+Math.cos(a)*.72,.2,.025,.03,-a);}
  const observe=new T.Mesh(new T.CylinderGeometry(1,1.15,.25,48),materials.gold);observe.position.set(0,.17,44);scene.add(observe);
  const observatory=[];
  for(const p of marks){
    const node=new T.Group();node.position.set(p.x,p.y,p.z);scene.add(node);
    const mesh=new T.Mesh(new T.TorusGeometry(.45,.04,10,48),new T.MeshBasicMaterial({color:0xc7bc87,toneMapped:false}));mesh.userData.mark=p.id;node.add(mesh);
    const orb=new T.Mesh(new T.SphereGeometry(.28,16,12),new T.MeshBasicMaterial({color:0xb2d0bd,transparent:true,opacity:.7}));orb.userData.mark=p.id;node.add(orb);
    const title=label(p.title);title.position.y=.8;node.add(title);observatory.push({p,node,mesh,orb});
  }
  const arena=kit(materials,'KapokTrial');
  arena.mesh(new T.CylinderGeometry(10.5,10.6,.1,96),'stone',0,.035,ARENA_Z);
  for(const side of [-1,1])for(const z of [58,65,73]){
    arena.box('stone',side*8.5,.5,z,.65,1,.65);arena.orb('gold',side*8.5,1.15,z,.15);
  }
  scene.add(arena.finish());
  const ring=(radius,color)=>new T.Mesh(new T.RingGeometry(Math.max(.01,radius-.045),radius,96),new T.MeshBasicMaterial({color,side:T.DoubleSide,transparent:true,opacity:.65,depthWrite:false}));
  for(let i=1;i<=4;i++){const r=ring(i*2.2,0xbca475);r.rotation.x=-Math.PI/2;r.position.set(0,.096,ARENA_Z);scene.add(r);}
  const warning=ring(1,0xff593f);warning.rotation.x=-Math.PI/2;scene.add(warning);
  const fill=new T.Mesh(new T.CircleGeometry(1,64),new T.MeshBasicMaterial({color:0xe13e2d,transparent:true,opacity:.18,depthWrite:false,side:T.DoubleSide}));fill.rotation.x=-Math.PI/2;scene.add(fill);
  const shield=new T.Mesh(new T.SphereGeometry(1.24,32,24),new T.MeshBasicMaterial({color:0x94ead9,wireframe:true,transparent:true,opacity:.2}));scene.add(shield);
  const sword=new T.Mesh(new T.ConeGeometry(.12,1.6,8),materials.glow);scene.add(sword);
  const portal=new T.Group();portal.position.set(0,1.7,78);scene.add(portal);
  for(const radius of [1.35,1.5])portal.add(new T.Mesh(new T.TorusGeometry(radius,.025,10,100),materials.glow));
  scene.add(k.finish());
  const hero=buildScholar(materials),boss=buildGuardian(materials);scene.add(hero.root,boss.root);boss.root.position.set(0,0,ARENA_Z+4);boss.root.rotation.y=Math.PI;
  const dragon=buildYinglong(materials);dragon.position.set(3,15,29);dragon.scale.setScalar(1.42);scene.add(dragon);
  const powers=awakening(scene,materials,dragon);
  const fish=buildWenyao(materials),flying=[];
  for(let i=0;i<7;i++){const f=fish.clone();const scale=.52+i*.065;f.scale.setScalar(scale);scene.add(f);flying.push(f);}
  const opening=prologue(scene,materials);
  let currentQuality=quality;
  const surfaces=[],diffuseMaterials=new Map(),roofTiles=[];
  scene.traverse(object=>{
    if(object.isMesh&&object.material.isMeshStandardMaterial)surfaces.push([object,object.material]);
    if(object.isInstancedMesh&&object.geometry.name==='CeramicRoofTile')roofTiles.push(object);
  });
  function setQuality(value){
    currentQuality=value;
    for(const [object,material]of surfaces){
      if(value==='performance'){
        if(!diffuseMaterials.has(material))diffuseMaterials.set(material,new T.MeshLambertMaterial({name:material.name+'_diffuse',color:material.color,map:material.map,side:material.side,alphaTest:material.alphaTest,transparent:material.transparent,opacity:material.opacity,emissive:material.emissive,emissiveIntensity:material.emissiveIntensity}));
        object.material=diffuseMaterials.get(material);
      }else object.material=material;
    }
    roofTiles.forEach(object=>object.visible=value!=='performance');
  }
  setQuality(quality);
  const labelPosition=new T.Vector3();
  return {hero,boss,materials,impact:powers.impact,cameraObstacles,marks:observatory.flatMap(p=>[p.mesh,p.orb]),
    setQuality,
    inspect:()=>({scene:stats(scene),hall:stats(hall),dragon:stats(dragon),scholar:stats(hero.root),guardian:stats(boss.root),fish:stats(fish),quality:currentQuality}),
    update(s,dt,time,walking,facing,cameraPosition,camera){
      const ink=blend(s),opened=gates(s);
      const cover=cameraPosition.distanceTo(hero.root.position)>22;
      for(const object of architecture.children)object.visible=currentQuality!=='performance'||cover||Math.hypot(object.position.x-s.x,object.position.z-s.z)<43;
      {scene.fog.color.setHex(0x82968b).lerp(new T.Color(0xaaa99c),ink);scene.fog.density=.009+ink*.001;}
      doors.forEach((row,i)=>row.forEach((door,j)=>door.position.x=T.MathUtils.lerp(door.position.x,(j===0?-1:1)*(opened[i]?3.08:.97),1-Math.exp(-5*dt))));
      walls.forEach(({root,mesh},i)=>{root.visible=mesh.visible=obstacles[i].ink===s.ink;});
      tokens.forEach(({p,group,gem})=>{group.visible=!(s.collected.includes(p.id)||s.lamps.includes(p.id)||s.relics.includes(p.id))&&(!('ink'in p)||p.ink===s.ink);gem.position.y=1.15+.08*Math.sin(time*1.8+p.x);gem.rotation.y=time*.24;});
      observatory.forEach(({node,mesh},i)=>{node.visible=!s.calibrated;mesh.rotation.z=time*(i%2?-.14:.14);mesh.material.color.setHex(i<s.alignment?0x94efb4:i===s.alignment?0xffdb88:0x668390);});
      const fight=s.fight;hero.root.position.set(s.x,.06,s.z);hero.animate(fight,dt,time,walking,facing);powers(s,time,hero,cover);
      if(fight){boss.root.position.set(fight.boss.x,.06,ARENA_Z+fight.boss.z);boss.animate(fight,dt,time);}
      boss.root.visible=!s.bossDefeated||Boolean(fight);
      const warn=fight&&['Warn','Strike'].includes(fight.state);warning.visible=fill.visible=Boolean(warn);
      if(warn){warning.position.set(fight.target.x,.16,ARENA_Z+fight.target.z);warning.scale.setScalar(fight.radius);fill.position.copy(warning.position);fill.position.y=.13;fill.scale.setScalar(fight.radius*Math.min(1,fight.clock/fight.warning));warning.material.color.setHex(fight.state==='Strike'?0xffe5c1:0xff593f);}
      shield.visible=Boolean(fight&&fight.ward>0);shield.position.set(s.x,1.1,s.z);shield.rotation.y=time*.6;
      sword.visible=Boolean(fight&&fight.flight>0);
      if(sword.visible){sword.position.set(fight.sword.x,1.1,ARENA_Z+fight.sword.z);sword.quaternion.setFromUnitVectors(new T.Vector3(0,1,0),new T.Vector3(fight.velocity.x,0,fight.velocity.z).normalize());}
      portal.visible=s.bossDefeated;portal.rotation.z=time*.08;
      dragon.position.y=15+Math.sin(time*.24)*.35;dragon.rotation.y=Math.sin(time*.1)*.035;
      dragon.wings.forEach((w,i)=>w.rotation.z=Math.sin(time*.65)*.055*(i?1:-1));
      flying.forEach((f,i)=>{const t=time*.09+i*.74,x=5+Math.sin(t)*18,z=30+Math.cos(t)*19;f.position.set(x,8+Math.sin(t*2+i)*1.7,z);f.rotation.set(Math.sin(time*2+i)*.04,Math.atan2(Math.cos(t),-Math.sin(t)),Math.sin(time*2+i)*.06);});
      for(const title of labels)title.material.opacity=T.MathUtils.smoothstep(title.getWorldPosition(labelPosition).distanceTo(cameraPosition),1.5,3)*.9;
      const night=opening(s,time,dt,cover,currentQuality,powers.impact);
      dragon.visible=night<.4;
      if(camera)environment.update(time,ink,camera,night);
    }};
}
