import * as T from 'three';
import {kit,seeded,TAU} from './geometry.mjs';
import {calligraphy} from './materials.mjs';

// East campus is a separate prologue. Local front is -Z.
export function school(m,signage=true){
  const k=kit(m,'East campus · Computer Science'),rng=seeded(1979);
  const block=(x,y,z,w,h,d,mat='brick')=>k.box(mat,x,y,z,w,h,d);
  block(0,9,5,40,18,10);
  block(0,8,0,36,15,1,'glass');
  for(let j=0;j<6;j++){
    const y=1.52+j*3;
    for(let i=-12;i<=12;i++){
      const x=i*1.48;
      block(x,y,-.55,1.31,2.27,.12,rng()<.27?'desk':'glass');
      block(x,y,-.64,.045,2.3,.12,'stone');
      block(x,y+.55,-.64,1.4,.047,.12,'stone');
      block(x+.72,y,-.71,.14,3,.43);
    }
    block(0,y-1.42,-.68,38,.35,.54);
    block(0,y-1.28,-.85,38,.089,.4,'stone');
    for(const side of [-1,1])for(let i=0;i<6;i++){
      block(side*20.01,y,.8+i*1.57,.1,2.31,1.18,'glass');
      block(side*20.07,y,.8+i*1.57,.1,.06,1.22,'stone');
    }
  }
  for(const s of [-1,1]){
    block(s*15.9,10,-1.5,6.6,20,4.2);
    block(s*18.69,10,-3.65,.71,19.96,.15,'glass');
    block(s*14.15,10,-3.65,1.28,16.6,.16,'glass');
    for(let j=0;j<28;j++)block(s*18.69,.4+j*.71,-3.77,.73,.044,.14,'stone');
    for(let j=0;j<6;j++)block(s*14.15,2.7+j*2.84,-3.76,1.4,.12,.14,'stone');
    for(let j=0;j<3;j++)block(s*(6.4+j*2.85),8.45,-3.21,.84,16.9,1.32);
    block(s*12.17,9.3,-3.73,.07,18.6,.09,s>0?'ion':'pulse');
  }
  for(const y of [4.5,10.53,16.7]){
    block(0,y,-2.12,25.5,.65,4.74,'stone');
    block(0,y+.44,-4.48,25.5,.48,.18);
    block(0,y-.35,-4.49,25.5,.063,.14,'ion');
  }
  block(0,17.98,-2.11,25.4,2.43,4.85);
  for(let i=0;i<8;i++)block(0,.045+i*.085,-5.44+.29*i,11,.09,.33,'stone');
  for(const s of [-1,1]){
    block(s*4.38,2.32,-3.21,.86,4.6,.86,'stone');
    block(s*4.38,2.32,-3.66,.045,4.6,.045,'pulse');
  }
  for(const s of [-1,1]){
    for(let j=0;j<6;j++){
      for(let i=0;i<6;i++){
        const z=.8+i*1.57;
        block(s*20.08,1.4+j*3,z,.07,2.36,.054,'stone');
        block(s*20.1,2.84+j*3,z,.26,.106,1.57,'stone');
      }
    }
  }
  const root=k.finish();
  if(signage){
    const sign=new T.Mesh(new T.PlaneGeometry(19,2.1),calligraphy('中山大学  计算机学院',{width:2048,height:256,size:190,color:'#fcf5c8',background:null}));
    sign.position.set(0,17.96,-4.59);sign.rotation.y=Math.PI;root.add(sign);
  }
  return root;
}

export function bronze(m){
  const root=new T.Group(),k=kit(m,'Twined bronze'),birds=[];
  for(let i=0;i<3;i++){
    const points=Array.from({length:32},(_,j)=>{
      const a=TAU*i/3+j*.31;return [.14*Math.sin(a),j*.242,.14*Math.cos(a)];
    });
    k.path('bronze',points,t=>.135-.085*t,58);
    k.path('gold',points.map(([x,y,z])=>[x*1.52,y,z*1.52]),.025,46,6);
  }
  for(let i=0;i<9;i++){
    const level=Math.floor(i/3),a=i*TAU/3-.45+level*.49,h=1.12+level*1.81,r=3.6-level*.59;
    const v=(x,y,d=0)=>[Math.cos(a)*x-Math.sin(a)*d,h+y,Math.sin(a)*x+Math.cos(a)*d];
    k.path('bronze',[v(.09,0),v(.49,.22),v(r*.52,.95),v(r,.74),v(r*1.12,.16)],t=>.134-t*.08,24);
    k.path('ion',[v(.1,.107),v(.49,.34),v(r*.52,1.05),v(r,.824),v(r*1.12,.2)],.022,24,5);
    k.path('gold',[v(r*.72,.88),v(r*.84,1.22),v(r*.86,1.58)],.063,14);
    k.orb('bronze',...v(r*1.12,.06),.182,.3,.182);
    for(let j=0;j<5;j++){
      const b=j*TAU/5;
      k.mesh(new T.OctahedronGeometry(1),'gold',...v(r*1.12+.14*Math.cos(b),.03,.14*Math.sin(b)),.064,.29,.064);
    }
    const bird=kit(m,'Golden crow '+i);
    bird.orb('gold',0,0,0,.244,.19,.14);
    bird.orb('bronze',.184,.17,0,.127,.138,.125);
    bird.orb('ion',.203,.205,-.11,.027);
    bird.mesh(new T.ConeGeometry(.062,.257,8),'gold',.39,.172,0,1,1,1,0,0,-Math.PI/2);
    for(const s of [-1,1])for(let j=0;j<5;j++)
      bird.mesh(new T.OctahedronGeometry(1,1),j%2?'bronze':'gold',-.13+j*.055,.19-j*.04,s*.24,.072,.52-j*.05,.052,s*1.04,0,.8-j*.18);
    for(let j=-1;j<=1;j++)bird.mesh(new T.OctahedronGeometry(1),'gold',-.416,-.12,j*.073,.062,.39,.044,0,0,-1.09);
    const b=bird.finish();b.position.set(...v(r*.86,1.69));b.rotation.y=-a;root.add(b);birds.push(b);
  }
  for(const y of [.23,1.02,2.82,4.64,6.38,7.07]){
    k.mesh(new T.CylinderGeometry(.23,.29,.22,14),'gold',0,y,0);
    k.mesh(new T.TorusGeometry(.302,.024,6,32),'pulse',0,y,0,1,1,1,Math.PI/2);
  }
  const trunk=k.finish();root.add(trunk);
  const disc=kit(m,'Solar archive');
  disc.orb('glow',0,0,0,.58,.58,.21);
  for(let i=0;i<72;i++){
    const a=i*TAU/72;
    disc.box(i%6?'gold':'ion',Math.sin(a),Math.cos(a),0,.04,i%6 ? .12 : .53,.04,0,0,-a);
  }
  for(const r of [.73,.86,1.32])disc.mesh(new T.TorusGeometry(r,.019,6,80),r===.86?'pulse':'gold');
  const sun=disc.finish();sun.position.y=7.58;root.add(sun);
  return {root,trunk,birds,sun};
}

export function skyline(m){
  const k=kit(m,'Guangzhou 2124'),random=seeded(2124);
  for(let i=0;i<50;i++){
    const a=i*TAU/50,r=48+random()*26,h=13+random()*49,x=r*Math.sin(a),z=r*Math.cos(a),color=i%3?'ion':'pulse';
    k.box('tower',x,h/2,z,5.3,h,5.1,a);
    k.box(color,x,h,z,5.4,.18,5.2,a);
    k.box('glass',x,h+1.5,z,3.4,3,3.4);
    k.box(color,x,h+4,z,.09,5,.09);
    for(const sign of [-1,1]){
      const px=x+2.55*sign*Math.cos(a)-2.61*Math.sin(a),pz=z-2.55*sign*Math.sin(a)-2.61*Math.cos(a);
      k.box(color,px,h*.6,pz,.091,h*.8,.115,a);
    }
    for(let y=4;y<h;y+=1.52){
      if(random()<.28)continue;
      const u=random()*2-1;
      k.box(random()<.11?color:'pane',x-2.6*Math.sin(a)+u*Math.cos(a),y,z-2.6*Math.cos(a)-u*Math.sin(a),2.3,.22,.081,a);
    }
  }
  return k.finish();
}
