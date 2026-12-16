import * as T from 'three';
import { kit, seeded, sweep, TAU } from './geometry.mjs';
import { featherGeometry } from './materials.mjs';

const rotation = (x = 0, y = 0, z = 0) => new T.Quaternion().setFromEuler(new T.Euler(x, y, z));

function dragonHead(materials) {
  const k = kit(materials, 'YinglongHead');
  k.orb('scale', 0, 0, 0, .8, .65, 1.03); k.orb('scale', 0, -.24, .86, .59, .36, .79);
  k.orb('bone', 0, -.45, .88, .54, .13, .78); k.orb('dark', 0, -.33, 1.53, .44, .13, .17);
  for (const side of [-1, 1]) {
    k.orb('dark', side * .62, .15, .55, .28, .19, .3);
    k.orb('eye', side * .69, .16, .66, .17, .093, .13);
    k.orb('dark', side * .71, .17, .746, .035, .07, .027);
    k.path('gold', [[side*.38,.32,1.1],[side*.68,.45,.7],[side*.85,.32,.17]], .12, 18);
    k.path('bone', [[side*.48,.47,-.24],[side*.66,1.25,-.6],[side*.8,1.82,-1.1],[side*.61,2.17,-1.45]], t => .17 * (1 - t) + .01, 27, 10);
    k.path('bone', [[side*.67,1.1,-.52],[side*1.07,1.42,-.5],[side*1.23,1.76,-.85]], t => .09 * (1 - t) + .008, 18);
    k.path('gold', [[side*.42,-.11,1.35],[side*1.15,-.25,1.7],[side*1.7,-.08,1.1],[side*2.3,.4,.94]], t => .04 * (1 - t) + .007, 40, 5);
    k.path('bone', [[side*.38,-.34,1.27],[side*.42,-.72,1.1],[side*.4,-.62,.97]], t => .07 * (1 - t) + .005, 13, 6);
    for (let i = 0; i < 7; i++) {
      const z = .37 - i * .2;
      k.path(i % 2 ? 'bone' : 'gold', [[side*.62,.09,z],[side*(.95+i*.03),.15,z-.3],[side*(1.13+i*.03),.5,z-.6]], t => .14 * (1 - t) + .004, 15, 6);
    }
    k.mesh(new T.ConeGeometry(.14, .56, 9), 'bone', side*.6, -.28, .76, 1, 1, 1, 0, 0, side*.55);
  }
  k.path('gold', [[0,.6,-.52],[0,.71,-.1],[0,.55,.63]], .08, 20);
  k.orb('gold', 0, .66, .21, .19, .1, .31);
  return k.finish();
}

function wing(materials, side) {
  const k = kit(materials, 'YinglongWing');
  const vertices = [0,0,0, side*3.4,3,.3, side*8,4.5,1, side*10.6,3.1,1.4, side*8.7,1.2,1.7, side*7.2,1.8,1.2, side*5.5,.1,1.4, side*3.3,.65,.8, side*2.1,-.5,.6];
  const points = [];
  for (let i = 0; i < vertices.length; i += 3) points.push(new T.Vector3(vertices[i], vertices[i+1], vertices[i+2]));
  const polygon = points.map(p => new T.Vector2(p.x, p.y)), triangles = T.ShapeUtils.triangulateShape(polygon, []), uv = [];
  points.forEach(p => uv.push(p.x / 4, p.y / 4));
  const geometry = new T.BufferGeometry(); geometry.setAttribute('position', new T.Float32BufferAttribute(vertices,3)); geometry.setAttribute('uv',new T.Float32BufferAttribute(uv,2)); geometry.setIndex(triangles.flat()); geometry.computeVertexNormals();
  const material = materials.scale.clone(); material.name = 'wing_membrane'; material.side = T.DoubleSide; k.mesh(geometry, material);
  k.path('gold', [[0,0,0],[side*3.4,3,.3],[side*8,4.5,1],[side*10.6,3.1,1.4]], t => .13 * (1 - t) + .02, 42, 8);
  for (const end of [[8.7,1.2,1.7],[5.5,.1,1.4],[2.1,-.5,.6]]) k.path('bone', [[side*3.4,3,.3],[side*(end[0]*.76),2.3,end[2]*.6],[side*end[0],end[1],end[2]]], t=>.075*(1-t)+.009, 25, 6);
  const feather = featherGeometry(1.7);
  for (let i = 0; i < 22; i++) {
    const t = i / 21, x = side * (1.4 + t * 7.6), y = .4 + Math.sin(t * 2.3) * 2.2;
    k.mesh(feather, i % 4 === 0 ? 'gold' : 'scale', x, y, .65 + t * .65, .9, 1, 1 + t * .6, -.4, side * (.3 + t * .9), 0);
  }
  return k.finish();
}

export function buildYinglong(materials) {
  const root = new T.Group(); root.name = 'Yinglong';
  const points = [[-14,-.8,6],[-9,1.4,3],[-8,4.6,1],[-3,6.1,4],[2,4.6,6],[6,3.3,2],[3,5,-3]];
  const curve = new T.CatmullRomCurve3(points.map(p=>new T.Vector3(...p))), k = kit(materials, 'YinglongBody');
  const radius = t => .07 + .88 * Math.sin(t * Math.PI / 2) ** .6;
  k.mesh(sweep(points, radius, 160, 16), 'scale');
  const frames = curve.computeFrenetFrames(72, false), scale = new T.SphereGeometry(1, 6, 4), matrix = new T.Matrix4();
  for (let i = 3; i <= 69; i++) {
    const t = i / 72, p = curve.getPointAt(t), r = radius(t);
    for (let j = 0; j < 9; j++) {
      const a = j / 9 * TAU + i % 2 * .24, normal = frames.normals[i].clone().multiplyScalar(Math.cos(a)).addScaledVector(frames.binormals[i],Math.sin(a));
      const center = p.clone().addScaledVector(normal,r*.99), orientation = new T.Quaternion().setFromUnitVectors(new T.Vector3(0,1,0),normal), euler = new T.Euler().setFromQuaternion(orientation);
      k.mesh(scale, j === 1 || j === 7 ? 'gold' : 'scale', center.x,center.y,center.z,.25*r,.055*r,.39*r,euler.x,euler.y,euler.z,true);
    }
    if (i % 3 === 0) {
      const normal = frames.normals[i], p1 = p.clone().addScaledVector(normal,r), p2 = p.clone().addScaledVector(normal,r+1.05*t), p3 = p2.clone().addScaledVector(frames.tangents[i],-.7);
      k.path('gold',[p1.toArray(),p2.toArray(),p3.toArray()],v=>.16*(1-v)+.006,13,6);
    }
  }
  root.add(k.finish());
  const head = dragonHead(materials), end = curve.getPoint(1), tangent = curve.getTangent(1);
  head.position.copy(end); head.quaternion.setFromUnitVectors(new T.Vector3(0,0,1),tangent); root.add(head);
  const wings = [-1,1].map(side=>{const w=wing(materials,side);w.position.set(1,4.6,4.8);root.add(w);return w;});
  const feet = kit(materials, 'YinglongClaws');
  for (const side of [-1,1]) for (const rear of [false,true]) {
    const x=rear?-5:3.5, y=rear?4.7:3.9, z=rear?3:4;
    feet.path('scale',[[x,y,z],[x+side*.9,y-1,z],[x+side*1.3,y-1.4,z+.9]],t=>.28*(1-t)+.1,24,10);
    for(let i=0;i<3;i++)feet.path('bone',[[x+side*1.25+(i-1)*.2,y-1.4,z+.85],[x+side*1.4+(i-1)*.3,y-1.8,z+1.3],[x+side*1.55+(i-1)*.25,y-1.65,z+1.62]],t=>.08*(1-t)+.005,12,6);
  }
  root.add(feet.finish()); root.wings = wings; return root;
}

export function buildWenyao(materials) {
  const k = kit(materials,'Wenyao');
  k.orb('scale',0,0,0,.29,.34,.85);k.orb('ivory',0,.01,.62,.25,.26,.34);k.orb('red',0,-.025,.96,.13,.07,.18);
  const eye = new T.SphereGeometry(.045,8,6);
  for(const side of [-1,1]){
    k.mesh(eye,'gold',side*.23,.07,.7);
    for(let i=0;i<9;i++)k.mesh(featherGeometry(1.3+i*.05),i%3?'scale':'gold',side*(.21+i*.11),.03,-.15-i*.045,.5,1,1,0,side*(.35+i*.06),0);
    k.path('bone',[[0,0,-.6],[side*.4,.04,-1.05],[side*.63,.1,-1.4]], t=>.1*(1-t)+.005,14,7);
  }
  k.path('gold',[[0,.29,-.4],[0,.39,.05],[0,.26,.53]],.025,17,5);
  const root=k.finish();root.userData.art={interpretation:'Original form based on fish body, bird wings, pale head and red beak in Shanhaijing.'};return root;
}

function robeGeometry(height, top, bottom, folds=12) {
  const positions=[],uv=[],indices=[],rows=12,columns=48;
  for(let j=0;j<=rows;j++)for(let i=0;i<=columns;i++){
    const v=j/rows,a=i/columns*TAU,r=top+(bottom-top)*v+.018*Math.sin(a*folds)*(v+.1);
    positions.push(Math.sin(a)*r,-v*height,Math.cos(a)*r*.76);uv.push(i/columns,v);
    if(i<columns&&j<rows){const p=j*(columns+1)+i,b=p+columns+1;indices.push(p,b,p+1,p+1,b,b+1);}
  }
  const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(positions,3));g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));g.setIndex(indices);g.computeVertexNormals();return g;
}

function part(parent, materials, geometry, mat, x,y,z,sx=1,sy=sx,sz=sx) {
  const mesh=new T.Mesh(geometry,materials[mat]);mesh.position.set(x,y,z);mesh.scale.set(sx,sy,sz);mesh.castShadow=mesh.receiveShadow=true;parent.add(mesh);return mesh;
}
function joint(parent,name,x=0,y=0,z=0){const g=new T.Group();g.name=name;g.position.set(x,y,z);parent.add(g);return g;}

export function buildScholar(materials) {
  const root=new T.Group();root.name='KangleyuanScholar';const sphere=new T.SphereGeometry(1,20,16),body=joint(root,'Spine',0,.97),legs=[],arms=[];
  part(body,materials,robeGeometry(.68,.25,.44),'cloth',0,0,0);
  part(body,materials,robeGeometry(.57,.255,.4),'scale',0,.02,.025);
  part(body,materials,sphere,'robe',0,.28,0,.28,.37,.18);
  const sash=part(body,materials,new T.TorusGeometry(.255,.032,8,48),'gold',0,.04,0,1,.78,1);sash.rotation.x=Math.PI/2;
  for(const side of [-1,1]){
    const leg=joint(root,'Hip',side*.15,.67);legs.push(leg);
    part(leg,materials,sphere,'cloth',0,-.25,0,.095,.34,.095);part(leg,materials,sphere,'dark',0,-.57,.06,.115,.085,.19);
    const arm=joint(body,'Shoulder',side*.29,.44);arms.push(arm);
    const sleeve=part(arm,materials,new T.CylinderGeometry(.12,.17,.51,18),'robe',0,-.19,0);sleeve.rotation.z=-side*.19;
    part(arm,materials,new T.TorusGeometry(.148,.018,6,24),'gold',side*.04,-.43,0).rotation.x=Math.PI/2;
    part(arm,materials,sphere,'skin',side*.04,-.47,.035,.09,.11,.085);
    const collar=part(body,materials,new T.BoxGeometry(.07,.48,.035),'ivory',side*.105,.35,.167);collar.rotation.z=side*.37;
    const trailing=part(body,materials,robeGeometry(.77,.05,.075,4),'red',side*.23,-.02,-.16);trailing.rotation.z=side*.09;trailing.rotation.x=-.15;
  }
  const head=joint(body,'Head',0,.77,0);
  part(head,materials,sphere,'skin',0,-.01,.015,.185,.235,.185);
  part(head,materials,sphere,'dark',0,.095,-.027,.196,.19,.185);
  part(head,materials,sphere,'dark',0,.258,-.075,.105,.106,.102);
  part(head,materials,new T.TorusGeometry(.095,.018,6,24),'red',0,.26,-.075).rotation.x=Math.PI/2;
  part(head,materials,sphere,'dark',0,-.14,-.138,.13,.33,.075);
  part(head,materials,sphere,'skin',0,-.055,.19,.027,.046,.035);
  for(const side of [-1,1]){
    part(head,materials,sphere,'dark',side*.071,.005,.173,.04,.012,.009);
    part(head,materials,sphere,'skin',side*.182,-.04,0,.035,.062,.038);
    const brow=part(head,materials,new T.BoxGeometry(.062,.012,.012),'wood',side*.073,.047,.17);brow.rotation.z=-side*.07;
  }
  const wrist=joint(arms[1],'Wrist',.04,-.55,.04), brush=new T.Group();brush.rotation.x=Math.PI/2;brush.position.z=.35;wrist.add(brush);
  part(brush,materials,new T.CylinderGeometry(.026,.032,1.35,12),'wood',0,.1,0);
  for(const y of [-.52,.68])part(brush,materials,new T.CylinderGeometry(.041,.041,.14,12),'gold',0,y,0);
  part(brush,materials,new T.ConeGeometry(.062,.37,16),'ivory',0,.91,0);
  const cape=joint(body,'Mantle',0,.53,-.245);
  const shape=new T.Shape();shape.moveTo(-.25,0);shape.bezierCurveTo(-.4,-.3,-.45,-.8,-.39,-1);shape.quadraticCurveTo(0,-.89,.39,-1);shape.bezierCurveTo(.45,-.8,.4,-.3,.25,0);
  const cloakGeometry=new T.ShapeGeometry(shape,18),cloakPosition=cloakGeometry.attributes.position;
  for(let i=0;i<cloakPosition.count;i++){const x=cloakPosition.getX(i),y=cloakPosition.getY(i);cloakPosition.setZ(i,-.24*Math.min(1,-y)+Math.cos(x*28)*.012*Math.min(1,-y));}
  cloakGeometry.computeVertexNormals();
  const cloak=part(cape,materials,cloakGeometry,'ivory',0,0,0);cloak.material=materials.ivory.clone();cloak.material.side=T.DoubleSide;cape.rotation.x=.13;
  // A pierced sun disc, paired antlers, scale pauldrons and articulated kingfisher wings.
  const sun=joint(body,'Golden Meridian',0,.42,-.53);
  const rays=kit(materials,'Solar filigree');
  for(const r of [.405,.465])rays.mesh(new T.TorusGeometry(r,.009,6,72),r<.44?'eye':'gold');
  for(let i=0;i<24;i++){
    const a=i*Math.PI/12;
    rays.mesh(new T.OctahedronGeometry(1),i%3?'gold':'glow',.47*Math.sin(a),.47*Math.cos(a),0,.017,i%3?.044:.106,.012,0,0,-a);
  }
  sun.add(rays.finish());
  const helm=kit(materials,'Dragon crown'),mail=kit(materials,'Lamellar cuirass'),wings=[];
  helm.orb('eye',0,.104,.187,.026,.048,.017);
  for(const side of [-1,1]){
    helm.path('gold',[[0,.08,.19],[side*.16,.15,.12],[side*.235,.28,-.04],[side*.29,.48,-.23]],t=>.04*(1-t)+.003,18);
    helm.path('bone',[[side*.21,.23,.015],[side*.34,.30,-.05],[side*.405,.37,-.16]],t=>.022*(1-t)+.002,12);
    helm.path('gold',[[0,.02,.207],[side*.156,.08,.14],[side*.22,.145,.015]],.011,12);
    helm.path('dark',[[side*.12,.21,.09],[side*.18,.04,.096],[side*.184,-.17,.07],[side*.22,-.32,0]],t=>.043*(1-t)+.002,16);
    helm.path('red',[[side*.06,.27,-.08],[side*.22,.23,-.27],[side*.39,.12,-.32],[side*.58,-.06,-.44]],t=>.022*(1-t)+.004,16);
    for(let j=0;j<3;j++){
      mail.mesh(new T.OctahedronGeometry(1,1),'scale',side*(.325+.034*j),.515-j*.059,0,.222,.107,.218,0,0,side*.27);
      mail.path('gold',[[side*.19,.44-.065*j,.09],[side*.37,.46-.06*j,.19],[side*(.54+.028*j),.57-.055*j,0],[side*.37,.46-.06*j,-.19],[side*.19,.44-.065*j,-.09]],.012,18);
      mail.path('gold',[[0,.19+.088*j,.208],[side*.14,.24+.08*j,.181],[side*.235,.31+.08*j,.102]],.012,14);
    }
    const wing=joint(body,'Celadon wing',side*.185,.33,-.31),plumes=kit(materials,'Flight feathers');
    wings.push(wing);
    for(let j=0;j<12;j++){
      const u=j/11;
      const point=t=>[side*(.17*u+t*(1.52-.82*u)),.14*u+(.19-.5*u)*Math.sin(Math.PI*t)+t*(1.01-1.67*u),-.36*t-.1*u];
      const center=Array.from({length:8},(_,k)=>point(k/7));
      const quill=sweep(center,t=>.006+.116*Math.sin(Math.PI*t)**.75*(1-.52*t),18,8);
      const v=quill.attributes.position;
      for(let k=0;k<v.count;k++){
        const z=point(Math.floor(k/9)/18)[2];v.setZ(k,z+(v.getZ(k)-z)*.38);
      }
      quill.computeVertexNormals();
      plumes.mesh(quill,j%3===0?'jade':'scale');
      for(const sign of [-1,1]){
        plumes.path(j%4===0?'eye':'gold',center.map(([x,y,z],i)=>[x,y,z+sign*(.043*Math.sin(Math.PI*i/7)+.006)]),t=>.009*(1-t)+.003,15,5);
      }
      const tip=point(.96);
      plumes.mesh(new T.OctahedronGeometry(1),j%4===0?'glow':'gold',...tip,.03,.089,.025,0,0,-side*(.9+u*1.6));
    }
    for(let j=0;j<7;j++)plumes.mesh(new T.OctahedronGeometry(1,1),j%2?'gold':'jade',side*(.23+.036*j),.22-j*.067,-.21,.122,.295,.064,0,0,-side*(.75+j*.24));
    wing.add(plumes.finish());
  }
  mail.orb('gold',0,.34,.2,.069,.104,.032);mail.orb('eye',0,.34,.23,.04,.069,.024);
  // Faceted lower visor with inlaid crest and swept eye bezels.
  helm.mesh(new T.OctahedronGeometry(1,1),'scale',0,-.111,.137,.188,.144,.099);
  for(const s of [-1,1]){
    helm.path('gold',[[0,-.043,.228],[s*.085,-.061,.213],[s*.174,-.021,.103]],.008,12);
    helm.path('dark',[[s*.025,.014,.202],[s*.078,.027,.197],[s*.155,.051,.153]],.012,10);
    helm.path('eye',[[s*.033,.003,.203],[s*.075,.009,.199],[s*.117,.018,.178]],.009,10);
    helm.path('gold',[[0,-.235,.15],[s*.122,-.171,.157],[s*.174,-.021,.103]],.007,12);
    for(let i=0;i<3;i++)helm.path('gold',[[s*.012,-.1-i*.03,.239-.011*i],[s*(.088-.014*i),-.086-i*.03,.218-.009*i]],.004,6);
    mail.mesh(new T.OctahedronGeometry(1,1),'scale',s*.118,.261,.153,.162,.22,.054,0,0,-s*.19);
    mail.path('gold',[[0,.056,.241],[s*.116,.125,.218],[s*.28,.085,.106]],.016,14);
    mail.path('red',[[s*.17,.036,.13],[s*.28,-.188,.214],[s*.37,-.54,.24],[s*.54,-.8,.136]],t=>.042*(1-t)+.006,18);
    mail.path('gold',[[s*.087,.018,.225],[s*.105,-.22,.264],[s*.132,-.56,.33]],.012,18);
    mail.path('gold',[[0,-.548,.343],[s*.27,-.544,.258],[s*.39,-.54,.02]],.012,12);
  }
  mail.mesh(new T.OctahedronGeometry(1),'gold',0,.037,.272,.085,.09,.039);
  mail.mesh(new T.OctahedronGeometry(1),'jade',0,.037,.293,.065,.07,.037);
  head.add(helm.finish());body.add(mail.finish());
  const hero=actor(root,body,legs,arms[1],wrist,head,cape,false);
  hero.awaken=(time,power)=>{
    wings.forEach((wing,i)=>{const sign=i===0?-1:1;wing.rotation.set(0,sign*(.44+.09*Math.sin(time*3)-power*.34),sign*(-.27+.55*power));wing.scale.setScalar(.78+.42*power);});
    sun.rotation.z=time*.23+power*1.35;
    if(power>0)arms[1].rotation.x=T.MathUtils.lerp(arms[1].rotation.x,-1.2,power);
  };
  return hero;
}

export function buildGuardian(materials) {
  const root=new T.Group();root.name='KapokGuardian';const body=joint(root,'Spine',0,1.35),head=joint(body,'Skull',0,.53,1),legs=[];
  const armor=kit(materials,'GuardianArmor');
  armor.orb('rock',0,0,-.35,1.02,.92,1.32);armor.orb('scale',0,.16,-.27,.95,.78,1.22);
  for(const side of [-1,1])for(let i=0;i<4;i++){
    armor.orb(i%2?'stone':'gold',side*(.91-i*.11),.14+i*.16,-.7+i*.31,.19,.29,.45);
  }
  armor.path('gold',[[0,.78,-1.42],[0,.99,-.6],[0,.81,.5]],.095,24);body.add(armor.finish());
  const mask=kit(materials,'GuardianMask');mask.orb('rock',0,0,0,.87,.61,.7);
  mask.orb('rock',0,-.23,.64,.56,.24,.51);mask.orb('rock',0,-.49,.65,.52,.12,.5);
  mask.orb('dark',0,-.36,.94,.43,.09,.18);mask.orb('dark',0,-.17,1.09,.24,.095,.14);
  mask.path('gold',[[-.34,-.15,.94],[0,-.06,1.12],[.34,-.15,.94]],.032,20,6);
  for(const side of [-1,1]){
    mask.mesh(new T.SphereGeometry(1,16,12),'dark',side*.41,.065,.59,.22,.085,.18,0,0,-side*.24);
    mask.mesh(new T.SphereGeometry(1,16,12),'eye',side*.41,.071,.771,.137,.033,.045,0,0,-side*.24);
    mask.path('gold',[[side*.17,.22,.78],[side*.46,.24,.66],[side*.73,.1,.32]],.085,20);
    mask.path('rock',[[side*.65,-.13,.61],[side*.87,-.06,.35],[side*.83,.24,.03]],t=>.19*(1-t)+.02,18,9);
    mask.path('gold',[[side*.62,-.21,.67],[side*.77,-.3,.48],[side*.81,-.21,.23]],.033,20,5);
    mask.path('bone',[[side*.49,.48,-.01],[side*.74,1.15,-.2],[side*.6,1.54,-.54]],t=>.19*(1-t)+.006,24,9);
    mask.path('bone',[[side*.72,1.03,-.17],[side*1.01,1.19,-.38],[side*1.1,1.49,-.67]],t=>.09*(1-t)+.005,18,7);
    mask.path('bone',[[side*.43,-.4,.84],[side*.4,-.72,.77],[side*.34,-.62,.63]],t=>.075*(1-t)+.007,15);
    mask.path('gold',[[side*.52,-.26,.92],[side*.89,-.41,1.08],[side*1.21,-.18,.88]],.022,24,5);
  }
  head.add(mask.finish());
  const mane=joint(head,'Kapok');
  const flame=new T.Shape();flame.moveTo(-.11,0);flame.bezierCurveTo(-.31,.36,-.22,.87,.09,1.28);flame.bezierCurveTo(.02,.87,.36,.47,.11,0);flame.closePath();
  const petal=new T.ExtrudeGeometry(flame,{depth:.12,steps:1,bevelEnabled:true,bevelSize:.035,bevelThickness:.025,bevelSegments:2,curveSegments:10});
  for(let i=0;i<20;i++){
    const a=i/20*TAU,object=part(mane,materials,petal,i%4===0?'red':i%3===0?'gold':'rock',Math.sin(a)*.65,Math.cos(a)*.65,-.45-i*.012,1,.62+(i%3)*.1,1);object.rotation.z=-a;
  }
  const forehead=part(head,materials,new T.OctahedronGeometry(.17,1),'gold',0,.35,.67,1,.85,.25);forehead.rotation.z=Math.PI/4;
  for(let i=0;i<6;i++)part(head,materials,new T.ConeGeometry(.04,.18,8),'bone',(i-2.5)*.11,-.37,1.065,1,1,1).rotation.z=Math.PI;
  for(let i=0;i<4;i++){
    const side=i%2?-1:1,leg=joint(body,'Paw',side*.75,-.3,i<2?.59:-1.18);legs.push(leg);
    part(leg,materials,new T.CapsuleGeometry(.22,.57,5,12),'rock',0,-.29,0);part(leg,materials,new T.CylinderGeometry(.25,.29,.16,12),'gold',0,-.57,0);
    part(leg,materials,new T.SphereGeometry(1,16,10),'rock',0,-.8,.15,.34,.19,.48);
    for(let j=0;j<3;j++)part(leg,materials,new T.ConeGeometry(.063,.24,8),'bone',(j-1)*.16,-.77,.55).rotation.x=Math.PI/2;
  }
  const tail=kit(materials,'GuardianTail');tail.path('scale',[[0,-.02,-1.2],[.1,.13,-1.8],[.6,.6,-2],[.91,1,-1.77]],t=>.14*(1-t)+.025,30,8);body.add(tail.finish());
  return actor(root,body,legs,null,null,head,mane,true);
}

function actor(root,body,legs,arm,wrist,head,cloth,guardian) {
  let previousHealth=360;
  return {root, animate(f,dt,time,walking=false,facing=0){
    const a=1-Math.exp(-18*dt),action=f?.action||'Idle',status=f?.state||'Pursue',clock=f?(guardian?f.clock:f.motion):time;
    const walk=f?(guardian?status==='Pursue':action==='Run'):walking,step=walk?Math.sin(clock*12):0;
    const direction=f?(guardian?{x:f.player.x-f.boss.x,z:f.player.z-f.boss.z}:f.facing):{x:Math.sin(facing),z:Math.cos(facing)};
    if(Math.hypot(direction.x,direction.z)>.001)root.quaternion.slerp(rotation(0,Math.atan2(direction.x,direction.z)),a);
    legs.forEach((leg,i)=>leg.quaternion.slerp(rotation(step*(i===0||i===3?.48:-.48)),a));
    let pose=rotation();
    if(guardian){
      const tilt=status==='Warn'?-.42:status==='Strike'?.45:status==='Stagger'?.48:step*.04;
      head.quaternion.slerp(rotation(tilt),a);pose=rotation(tilt*.35);
      if(status==='Dead')pose=rotation(0,0,1.5);cloth.rotation.z=f?.second?Math.sin(time*.8)*.12:0;
      cloth.scale.setScalar(f?.second?1.1:1);
      const hit=f&&f.health<previousHealth;root.userData.hit=Boolean(hit);previousHealth=f?.health??360;
    }else{
      let shoulder=rotation(step*.43,0,-.12),hand=rotation(-.38,.18);
      if(f?.swing){const u=clock/f.duration,stroke=Math.sin(Math.min(1,u)*Math.PI);shoulder=rotation(-.22-stroke*.8,0,.2+stroke*.9);hand=rotation(-.5+stroke*1.1,1.3-stroke*2.8);pose=rotation(stroke*.13,.35-stroke*.8);}
      if(action==='Charge')shoulder=rotation(-1.2,0,1.8);
      if(action==='Dodge')pose=rotation(1.08,0,.2);if(action==='Hurt')pose=rotation(-.4);if(action==='Dead')pose=rotation(-1.5);
      arm.quaternion.slerp(shoulder,a);wrist.quaternion.slerp(hand,a);cloth.rotation.x=.13+Math.sin(time*3.1)*.04+Math.abs(step)*.1;cloth.rotation.z=Math.sin(time*1.8)*.035;
    }
    const dead=guardian?status==='Dead':action==='Dead';body.position.y=T.MathUtils.lerp(body.position.y,dead?(guardian?.65:.25):(guardian?1.35:.97)+Math.abs(step)*.04,a);body.quaternion.slerp(pose,dead?a*.2:a);
  }};
}
