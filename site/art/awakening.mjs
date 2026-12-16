import {flashField,starPosition} from './impact.mjs';
import * as T from 'three';

export function awakening(scene,materials,dragon){
  const stars=[],sky=new T.Group(),storm=new T.Group(),lightning=new T.Group();
  scene.add(sky,storm,lightning);
  const glow=color=>new T.MeshBasicMaterial({color,toneMapped:false});
  const red=glow(0xff4d25),gold=glow(0xffcc37),teal=glow(0x68ffef);
  function mesh(parent,geometry,material){
    const item=new T.Mesh(geometry,material);parent.add(item);return item;
  }
  for(let i=0;i<6;i++){
    const star=new T.Group();sky.add(star);
    const core=mesh(star,new T.OctahedronGeometry(.45),red);core.scale.y=1.7;
    const cage=mesh(star,new T.IcosahedronGeometry(.58),new T.MeshBasicMaterial({color:0xffebb1,wireframe:true}));
    const tail=mesh(star,new T.ConeGeometry(.17,2.2,8),materials.glow);tail.position.y=1.3;
    stars.push({star,core,cage});
  }
  const arcs=Array.from({length:16},()=>mesh(lightning,new T.CylinderGeometry(.008,.012,1,5),materials.ion));
  const coil=dragon.clone();coil.position.set(0,0,0);storm.add(coil);coil.scale.setScalar(.31);
  const seals=[1,1.4,1.55].map((r,i)=>{
    const ring=mesh(storm,new T.TorusGeometry(r,.014,6,96),i===1?teal:materials.glow);
    ring.rotation.x=Math.PI/2;return ring;
  });
  for(let i=0;i<20;i++){
    const a=i*Math.PI/10;
    const ray=mesh(storm,new T.ConeGeometry(.046,4.5,5),i%2?materials.glow:teal);
    ray.position.set(2.5*Math.sin(a),2.2,2.5*Math.cos(a));
  }
  const shock=mesh(scene,new T.TorusGeometry(1,.025,6,96),teal);shock.rotation.x=Math.PI/2;
  const blade=mesh(scene,new T.TorusGeometry(1.55,.05,8,48,Math.PI*1.07),materials.glow);
  const path=mesh(scene,new T.BufferGeometry().setAttribute('position',new T.Float32BufferAttribute([],3)),new T.MeshBasicMaterial({color:0x75ecd8,wireframe:true,transparent:true,opacity:.58,side:T.DoubleSide}));
  let previous=null;
  function road(s){
    path.visible=Boolean(s.path);
    if(!path.visible||s.path===previous)return;
    previous=s.path;const v=[],indices=[];
    for(let i=0;i<=64;i++){
      const t=i/64;
      for(let j=-2;j<=2;j++){
        v.push(s.takeoff.x*(1-t)+j*.5,.09+s.path[i]+j*j*.026,s.takeoff.z*(1-t)+36*t);
        if(i<64&&j<2){const a=i*5+j+2;indices.push(a,a+5,a+1,a+1,a+5,a+6);}
      }
    }
    path.geometry.dispose();path.geometry=new T.BufferGeometry();
    path.geometry.setAttribute('position',new T.Float32BufferAttribute(v,3));path.geometry.setIndex(indices);path.geometry.computeVertexNormals();
  }
  const up=new T.Vector3(0,1,0),start=new T.Vector3(),end=new T.Vector3(),delta=new T.Vector3();
  const impact=flashField(scene);
  function animate(s,time,hero,cover){
    impact.animate(s,time);
    const r=s.sky,f=s.fight,burst=f&&!f.finished?f.descent:r.clear?r.flash:0;
    const dash=f&&!f.finished?f.ascent:s.dash;
    const power=Math.min(1,Math.max(dash*4,burst*4,r.flash*4,s.flight?1:0));
    hero.awaken(time,power);
    hero.root.position.y+=(s.height||0)+.52*power;
    sky.visible=!cover&&!s.ritual&&!s.collected.length;

    stars.forEach(({star,core,cage},i)=>{
      const x=i-2.5;star.visible=i>=r.broken;
      star.position.copy(starPosition(i));star.position.y+=.11*Math.sin(time*2+i);
      star.scale.setScalar(.47);
      star.rotation.z=-x*.14;core.rotation.y=time*2;cage.rotation.set(time,i,-time);
      core.material=r.wave===3?teal:r.wave===2&&i%3===0?gold:red;
      cage.scale.setScalar(i===r.broken?1.31:1);
    });
    lightning.visible=sky.visible&&r.flash>0;
    if(lightning.visible){
      start.set(s.x-.16,1.67,s.z+.63);
      const target=stars[r.last].star.position.clone().add(sky.position);
      for(let i=0;i<arcs.length;i++){
        const a=arcs[i];end.set(s.x-.16,1.67,s.z+.63).lerp(target,(i+1)/arcs.length);
        if(i<15){end.x+=Math.sin(i*11+time*39)*.21;end.y+=Math.cos(i*5+time*40)*.2;}
        delta.subVectors(end,start);a.position.lerpVectors(start,end,.5);a.scale.y=delta.length();
        a.quaternion.setFromUnitVectors(up,delta.normalize());start.copy(end);
      }
    }
    storm.visible=burst>0;
    if(storm.visible){
      const t=1-burst/1.15;
      storm.position.set(f?f.boss.x:s.x,.2,f?66+f.boss.z:s.z+5);
      storm.rotation.y=t*5;storm.scale.setScalar(Math.min(1,burst*4));
      coil.position.y=1.8+Math.sin(t*Math.PI)*1.45;seals.forEach((o,i)=>o.scale.setScalar(1+t*(1.7+i*.6)));
    }
    shock.visible=dash>0;shock.position.set(s.x,.24,s.z);shock.scale.setScalar(.55+(.46-dash)*6);
    blade.visible=Boolean(f?.swing&&!f.finished);
    if(blade.visible){blade.position.set(s.x,1.23,s.z);blade.rotation.set(Math.PI/2,.32,2.8-f.motion*5-Math.atan2(f.facing.x,f.facing.z));}
    road(s);
  }
  animate.impact=impact.state;return animate;
}
