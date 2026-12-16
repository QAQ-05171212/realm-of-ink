import * as T from 'three';
import {kit,TAU} from './geometry.mjs';

// Wrist space, +Z points out through the screen. Shared by both players.
export function buildHands(m){
  function glove(side){
    let k=kit(m,side<0?'Seal hand':'Brush hand');
    const axis=(t,h,r,s=r)=>k.mesh(new T.CylinderGeometry(r,s,h,24),'cloth',0,0,t,1,1,1,Math.PI/2);
    axis(-.225,.34,.052,.093);
    for(let j=0;j<4;j++){
      const z=-.085-.058*j,r=.061+.007*j;
      k.mesh(new T.CylinderGeometry(r,r+.009,.066,12),'scale',0,0,z,1,1,1,Math.PI/2);
      for(const d of [-1,1])k.mesh(new T.TorusGeometry(r+(d<0?.009:0),.003,6,24),j===0&&d===1?'ion':'gold',0,0,z+d*.029);
    }
    for(const d of [-1,1]){
      k.path('gold',[[d*.048,.032,-.074],[d*.024,.066,-.125],[d*.046,.064,-.218],[0,.089,-.28]],.004);
      k.path('ion',[[d*.023,.06,-.09],[0,.074,-.122],[d*.022,.078,-.19],[0,.086,-.224]],.0024);
    }
    k.mesh(new T.OctahedronGeometry(.022),'gold',0,.075,-.158,1,.45,1.7);
    k.mesh(new T.OctahedronGeometry(.015),'pulse',0,.081,-.158,1,.52,1.6);
    // Angle the bracer down from the wrist so the grip stays in view.
    const cuff=k.finish();
    const bend=new T.Matrix4().makeRotationX(side>0?-.77:-.23);
    cuff.children.forEach(child=>child.geometry.translate(0,0,.053).applyMatrix4(bend).translate(0,0,-.053));
    k=kit(m,'Glove');
    k.orb('silk',0,0,-.016,.056,.051,.083);
    for(let i=0;i<4;i++){
      const b=(i-1.5),x=-b*.024,y=-b*.024,r=i===3?.010:.0125;
      const l=[.145,.16,.147,.125][i];
      const path=side<0?[[x*.81,0,.012],[x,.014,.06],[x*1.34,.038,.1],[x*1.69,.048,l-.017],[x*1.75,.044,l]]
        :[[.035,y,-.014],[.043,y,.025],[.019,y,.052],[-.014,y,.048],[-.027,y,.026]];
      k.path('silk',path,t=>r*(1.1-.27*t),14,10);
      k.orb('gold',...path[1],r*1.13);
      k.orb('bronze',...path[2],r*1.02);
      k.orb('porcelain',...path[4],r*.86);
      k.path('ion',path.slice(0,3).map(([a,b,c])=>[a+(side>0?r:0),b+(side<0?r:0),c]),.0016,10,5);
    }
    const thumb=side<0?[[.025,-.012,-.022],[.055,-.004,.016],[.078,.02,.042],[.082,.039,.068]]
      :[[-.01,.004,-.026],[-.043,.017,-.008],[-.045,.04,.016],[-.011,.05,.033]];
    k.path('silk',thumb,t=>.023-.01*t,15,10);
    k.orb('gold',...thumb[2],.016);
    k.orb('porcelain',...thumb[3],.013);
    if(side>0){
      const rod=(mat,y,h,r,s=r)=>k.mesh(new T.CylinderGeometry(r,s,h,16),mat,-.017,y,.018);
      rod('wood',.08,.5,.014,.011);
      for(const y of [-.167,-.155,-.074,.072,.09,.18,.257,.271,.312,.326])
        rod('gold',y,.008,.0185);
      rod('jade',.135,.07,.017);
      rod('ion',.082,.007,.015);
      rod('ion',.294,.045,.016);
      for(let j=0;j<6;j++){
        const a=j*TAU/6,x=Math.cos(a),z=Math.sin(a);
        k.path('gold',[[-.017+x*.013,.185,.018+z*.013],[-.017+x*.026,.226,.018+z*.026],[-.017+x*.013,.26,.018+z*.013]],.0028,12,6);
        k.path('bronze',[[-.017+x*.016,.271,.018+z*.016],[-.017+x*.024,.317,.018+z*.024],[-.017+x*.017,.36,.018+z*.017]],t=>.006*(1-t)+.001,10,6);
      }
      k.orb('pulse',-.017,.224,.018,.016,.031,.016);
      k.path('ivory',[[-.017,.33,.018],[-.017,.37,.018],[-.029,.412,.02],[-.023,.439,.02]],t=>.0006+.021*(1-t**2),22,16);
      k.path('ion',[[-.025,.394,.02],[-.03,.42,.02],[-.022,.449,.02]],t=>.014*(1-t)+.0005,14,12);
      k.path('red',[[-.017,-.163,.018],[-.053,-.194,.018],[-.067,-.253,.04]],.005);
    }
    // Hinged plates over a dark glove and small gilded tendons at the knuckles.
    for(let j=-1;j<=1;j++){
      const t=j*.022;
      k.path('gold',[[t*.62,.044,-.055],[t,.053,-.029],[t,.052,.001],[t*1.4,.041,.027]],.0022,12,5);
      k.mesh(new T.OctahedronGeometry(.015),'bronze',t,.052,-.018,.61,.3,1.58);
    }
    for(let i=0;i<18;i++){
      const a=i*TAU/18;
      k.mesh(new T.OctahedronGeometry(.008),'gold',.054*Math.sin(a),.049*Math.cos(a),-.044,.75,.76,1.48);
    }
    const hand=k.finish();hand.add(cuff);return hand;
  }
  const seal=kit(m,'Solar seal');
  for(const r of [.067,.086,.123])seal.mesh(new T.TorusGeometry(r,.0018,5,60),r===.086?'gold':'ion');
  for(let i=0;i<36;i++){
    const a=i*TAU/36;
    seal.box(i%4?'glow':'pulse',Math.sin(a)*.105,Math.cos(a)*.105,0,.003,i%4?.009:.028,.003,0,0,-a);
    if(i%4===0)seal.mesh(new T.OctahedronGeometry(.011),'ion',Math.sin(a)*.053,Math.cos(a)*.053,0,.49,1.6,.5,0,0,-a);
  }
  return [glove(-1),glove(1),seal.finish()];
}

export function viewHands(scene,materials){
  const root=new T.Group(),[left,right,seal]=buildHands(materials);
  root.name='Eye rig';root.scale.z=-1;root.add(left,right,seal);scene.add(root);
  root.traverse(o=>{
    o.castShadow=o.receiveShadow=false;
    if(!o.isMesh)return;
    if(o.material===materials.silk){
      const mat=o.material=materials.silk.clone();mat.roughness=.56;
      mat.normalMap=materials.robe.normalMap.clone();mat.normalMap.repeat.set(6,5);mat.normalScale.set(.32,.32);
    }else if(o.material===materials.ion){
      o.material=materials.ion.clone();o.material.emissiveIntensity=1.12;
    }
  });
  let x,z,step=0,weight=0,clock=0,lean=0,nod=0;
  return {root,seal,update(s,dt,visible,bob,dx,dy,aspect){
    root.visible=visible;
    const distance=Math.hypot(s.x-x,s.z-z);
    x=s.x;z=s.z;
    if(!visible){weight=lean=nod=0;return 0;}
    const walk=!s.flight&&distance>0&&distance<1&&dt>0?distance:0;
    clock+=dt;step+=walk*2.36;
    const response=1-Math.exp(-dt*13);
    weight+=response*(Math.min(1.3,walk/Math.max(.01,dt)/4)-weight);
    lean+=response*(T.MathUtils.clamp(dx,-1,1)-lean);
    nod+=response*(T.MathUtils.clamp(dy,-1,1)-nod);
    const sway=Math.sin(step)*weight,bounce=Math.sin(step*2)*weight,breath=.004*Math.sin(clock*2.35);
    const f=s.fight,cast=Math.min(1,s.sky.flash*4+(s.dash||0)*3+(f?.descent||0)*3+(f?.ascent||0)*3);
    const swing=f?.swing?Math.sin(Math.PI*f.motion/f.duration):0;
    const charge=f?.action==='Charge'?Math.min(1,f.motion*2):0;
    const magic=Math.max(cast,charge,s.flight ? .6 : 0,f?.ward>0 ? .45 : 0);
    const width=Math.min(1,aspect/.98);
    root.scale.set(width,1,-1);
    const h=breath-.009*bounce+.022*nod;
    left.position.set(-.267+.014*sway+.054*magic-.03*lean,-.217+h+.018*sway+.103*magic,.475-.026*sway+.066*magic);
    left.rotation.set(-.28-magic*.59,.53+lean*.13,-.24+.11*sway);
    right.position.set(.314+.013*sway-.19*swing-.04*cast-.03*lean,-.208+h-.019*sway+.052*cast+.086*swing+.04*charge,.487+.028*sway+.13*swing-.046*charge);
    right.rotation.set(.22+.46*swing+.17*cast,.02,.205+.06*sway+.83*swing-.29*charge-.15*lean);
    seal.visible=magic>.01||swing>.01;
    seal.position.copy(left.position);seal.position.add(new T.Vector3(.041,.148,.13));
    seal.rotation.z=clock*2.6;seal.scale.setScalar(.55+.45*Math.max(magic,swing));
    return bob ? .036*bounce : 0;
  }};
}
