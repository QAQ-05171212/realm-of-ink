import {portrait} from './portrait.mjs';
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

function robeGeometry(height, top, bottom, folds=12, split=0) {
  const positions=[],uv=[],indices=[],rows=12,columns=48;
  for(let j=0;j<=rows;j++)for(let i=0;i<=columns;i++){
    const v=j/rows,a=i/columns*TAU,r=top+(bottom-top)*v+.018*Math.sin(a*folds)*(v+.1);
    const hem=height-split*Math.pow(Math.max(0,Math.cos(a)),4);
    positions.push(Math.sin(a)*r,-v*hem,Math.cos(a)*r*.76);uv.push(i/columns,v);
    if(i<columns&&j<rows){const p=j*(columns+1)+i,b=p+columns+1;indices.push(p,b,p+1,p+1,b,b+1);}
  }
  const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(positions,3));g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));g.setIndex(indices);g.computeVertexNormals();return g;
}

function part(parent, materials, geometry, mat, x,y,z,sx=1,sy=sx,sz=sx) {
  const mesh=new T.Mesh(geometry,materials[mat]);mesh.position.set(x,y,z);mesh.scale.set(sx,sy,sz);mesh.castShadow=mesh.receiveShadow=true;parent.add(mesh);return mesh;
}
function joint(parent,name,x=0,y=0,z=0){const g=new T.Group();g.name=name;g.position.set(x,y,z);parent.add(g);return g;}

export function buildScholar(materials) {
  const root=new T.Group();root.name='KangleyuanScholar';const sphere=new T.SphereGeometry(1,20,16),body=joint(root,'Spine',0,1.025),legs=[],arms=[];
  part(body,materials,robeGeometry(.69,.236,.414,16,.33),'cloth',0,0,0);
  part(body,materials,robeGeometry(.599,.248,.392,16,.31),'scale',0,.02,.025);
  part(body,materials,sphere,'cloth',0,.28,0,.28,.312,.158);
  const sash=part(body,materials,new T.TorusGeometry(.255,.032,8,48),'gold',0,.04,0,1,.78,1);sash.rotation.x=Math.PI/2;
  for(const side of [-1,1]){
    const leg=joint(root,'Hip',side*.137,.855);legs.push(leg);
    leg.rotation.z=side*.069;leg.rotation.y=side*.115;
    const boot=kit(materials,'Cloud greave');
    boot.orb('cloth',0,-.255,0,.11,.34,.109);
    boot.mesh(new T.CylinderGeometry(.111,.073,.349,16),'dark',0,-.581,0,1,1,1.08);
    boot.mesh(new T.CylinderGeometry(.085,.094,.10,16),'cloth',0,-.775,.064,1,1,1.85);
    boot.mesh(new T.CylinderGeometry(.094,.092,.026,16),'gold',0,-.828,.064,1,1,1.87);
    boot.mesh(new T.OctahedronGeometry(1,1),'jade',0,-.521,.086,.094,.202,.056);
    boot.mesh(new T.OctahedronGeometry(1),'gold',0,-.476,.143,.041,.095,.019);
    for(const sign of [-1,1]){
      boot.path('gold',[[0,-.692,.083],[.079*sign,-.556,.088],[.113*sign,-.401,.019]],.008,9,6);
      boot.path('gold',[[0,-.749,.226],[sign*.068,-.738,.126],[sign*.086,-.68,.01]],.008,9,6);
    }
    boot.path('jade',[[0,-.79,.12],[0,-.774,.211],[0,-.718,.242]],t=>.061*(1-t)+.007,12);
    leg.add(boot.finish());
    const arm=joint(body,'Shoulder',side*.29,.44);arms.push(arm);
    const cuff=kit(materials,'Jade gauntlet');
    cuff.mesh(new T.CylinderGeometry(.112,.122,.331,18),'cloth',0,-.131,0);
    cuff.mesh(new T.CylinderGeometry(.126,.073,.234,12),'jade',.025*side,-.38,.02,1,1,1,0,0,.14*side);
    for(const [y,r] of [[-.27,.126],[-.307,.118],[-.484,.079]])
      cuff.mesh(new T.TorusGeometry(r,.011,6,24),'gold',side*(-y-.18)*.14,y,.02,1,1,1,Math.PI/2,0,0);
    cuff.mesh(new T.OctahedronGeometry(1),'gold',side*.024,-.352,.126,.071,.124,.026);
    cuff.mesh(new T.OctahedronGeometry(1),'eye',side*.024,-.352,.146,.031,.062,.018);
    cuff.orb('dark',side*.04,-.539,.04,.065,.082,.063);
    for(let f=0;f<4;f++){
      cuff.orb('cloth',side*.041,-.56,.1-f*.036,.069-.004*f,.046,.019);
      cuff.orb(f===1?'gold':'jade',side*.094,-.558,.1-f*.036,.022,.033,.018);
    }
    cuff.orb('dark',-side*.012,-.518,.083,.023,.043,.043);
    arm.add(cuff.finish());
    const collar=kit(materials,'Induction collar');
    collar.path('gold',[[0,.435,.144],[side*.116,.503,.12],[side*.145,.567,.044],[side*.124,.56,-.092]],.014,16);
    collar.path('ion',[[0,.407,.154],[side*.14,.494,.123],[side*.166,.546,.03]],.006,10);
    body.add(collar.finish());
    const trailing=part(body,materials,robeGeometry(.77,.05,.075,4),'red',side*.23,-.02,-.16);trailing.rotation.z=side*.09;trailing.rotation.x=-.15;
  }
  const head=joint(body,'Head',0,.763,0);head.scale.setScalar(.788);
  head.add(portrait(materials));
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
  for(let i=0;i<48;i++){
    const a=i*TAU/48;
    rays.box(i%6===0?'pulse':'ion',.585*Math.sin(a),.585*Math.cos(a),-.03,.039,i%6===0 ? .13 : .012,.012,0,0,-a);
  }
  sun.add(rays.finish());
  const helm=kit(materials,'Dragon crown'),mail=kit(materials,'Lamellar cuirass'),wings=[];
  helm.mesh(new T.OctahedronGeometry(1),'gold',0,.132,.214,.041,.064,.027);
  helm.mesh(new T.OctahedronGeometry(1),'jade',0,.136,.238,.023,.044,.013);
  helm.mesh(new T.OctahedronGeometry(1),'glow',0,.137,.251,.007,.017,.006);
  for(const side of [-1,1]){
    helm.path('gold',[[0,.122,.2],[side*.16,.181,.145],[side*.235,.28,-.04],[side*.29,.48,-.23]],t=>.023*(1-t)+.003,18);
    helm.path('bone',[[side*.21,.23,.015],[side*.34,.30,-.05],[side*.405,.37,-.16]],t=>.022*(1-t)+.002,12);
    helm.path('gold',[[0,.091,.202],[side*.156,.142,.137],[side*.22,.145,.015]],.011,12);
    helm.path('gold',[[side*.146,.152,.139],[side*.184,.113,.08],[side*.19,.079,.029]],t=>.016*(1-t)+.003,16);
    helm.path('hair',[[side*.12,.21,.09],[side*.169,.049,.097],[side*.168,-.113,.057],[side*.203,-.299,-.023]],t=>.017*(1-t)+.001,16);
    helm.path('ion',[[side*.145,.076,.11],[side*.177,.083,.075],[side*.193,.058,.015],[side*.193,.018,-.011]],.004,14);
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
    for(let j=0;j<6;j++){
      const y=.38-.143*j,x=1.19-.091*j;
      const nodes=[[.27,.11-j*.04],[.48,y*.64],[.64,y*.64],[.75,y],[x,y+(2.7-j)*.115]];
      for(const z of [-.51,.04]){
        for(let i=1;i<nodes.length;i++){
          const [a,b]=nodes[i-1],[c,d]=nodes[i];
          plumes.box(j===4?'pulse':'ion',side*(a+c)/2,(b+d)/2,z,Math.hypot(a-c,b-d),.011,.012,0,0,side*Math.atan2(d-b,c-a));
        }
        const [u,v]=nodes.at(-1);
        plumes.mesh(new T.OctahedronGeometry(1),j===4?'pulse':'ion',side*u,v,z,.037,.037,.017);
      }
    }
    wing.add(plumes.finish());
  }
  mail.orb('gold',0,.34,.2,.069,.104,.032);mail.orb('eye',0,.34,.23,.04,.069,.024);
  for(const s of [-1,1]){
    mail.mesh(new T.OctahedronGeometry(1,1),'scale',s*.118,.261,.153,.162,.22,.054,0,0,-s*.19);
    mail.path('gold',[[0,.056,.241],[s*.116,.125,.218],[s*.28,.085,.106]],.016,14);
    mail.path('red',[[s*.17,.036,.13],[s*.28,-.188,.214],[s*.37,-.54,.24],[s*.54,-.8,.136]],t=>.042*(1-t)+.006,18);
    mail.path('gold',[[s*.087,.018,.225],[s*.118,-.161,.252],[s*.132,-.325,.315]],.012,18);
    mail.path('gold',[[0,-.27,.321],[s*.136,-.339,.309],[s*.28,-.53,.255],[s*.388,-.58,.02]],.012,12);
  }
  mail.mesh(new T.OctahedronGeometry(1),'gold',0,.037,.272,.085,.09,.039);
  mail.mesh(new T.OctahedronGeometry(1),'jade',0,.037,.293,.065,.07,.037);
  head.add(helm.finish());body.add(mail.finish());
  const hero=actor(root,body,legs,arms[1],wrist,head,cape,false);
  hero.awaken=(time,power)=>{
    wings.forEach((wing,i)=>{const sign=i===0?-1:1;wing.rotation.set(0,sign*(.44+.09*Math.sin(time*3)-power*.34),sign*(-.27+.55*power));wing.scale.setScalar(.78+.42*power);});
    sun.rotation.z=time*.23+power*1.35;
    materials.ion.emissiveIntensity=1.45+power*3+.35*Math.cos(time*4);
    arms[0].rotation.set(-.17-arms[1].rotation.x*.45,0,-.25-power*.75);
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
      let shoulder=rotation(step*.43-.19,0,.2),hand=rotation(-.38,.18);
      if(f?.swing){const u=clock/f.duration,stroke=Math.sin(Math.min(1,u)*Math.PI);shoulder=rotation(-.22-stroke*.8,0,.2+stroke*.9);hand=rotation(-.5+stroke*1.1,1.3-stroke*2.8);pose=rotation(stroke*.13,.35-stroke*.8);}
      if(action==='Charge')shoulder=rotation(-1.2,0,1.8);
      if(action==='Dodge')pose=rotation(1.08,0,.2);if(action==='Hurt')pose=rotation(-.4);if(action==='Dead')pose=rotation(-1.5);
      arm.quaternion.slerp(shoulder,a);wrist.quaternion.slerp(hand,a);cloth.rotation.x=.13+Math.sin(time*3.1)*.04+Math.abs(step)*.1;cloth.rotation.z=Math.sin(time*1.8)*.035;
    }
    const dead=guardian?status==='Dead':action==='Dead';body.position.y=T.MathUtils.lerp(body.position.y,dead?(guardian?.65:.25):(guardian?1.35:.97)+Math.abs(step)*.04,a);body.quaternion.slerp(pose,dead?a*.2:a);
  }};
}
