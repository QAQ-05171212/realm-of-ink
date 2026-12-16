import * as T from 'three';
import {kit,seeded,TAU} from './geometry.mjs';

// A branch carries several clusters of individually folded leaves. Store the
// central rib and silhouette together to keep the same shape at grazing angles.
function foliage(name) {
  const vertices=[],colors=[],ids=[];
  const push=(p,c,v)=>{vertices.push(...p);colors.push(c.r*v,c.g*v,c.b*v);};
  function leaf(base,angle,rise,length,width,curve,tint,twist=0){
    const c=new T.Color(tint),u=Math.cos(angle),v=Math.sin(angle),idx=vertices.length/3;
    const point=(t,w,h)=>[base[0]+length*t*u-width*w*v,base[1]+rise*t+curve*t*(1-t)*4+width*(h+w*twist),base[2]+length*t*v+width*w*u];
    push(base,c,.41);push(point(.44,1,0),c,.92);push(point(.52,0,.32),c,1.28);
    push(point(.44,-1,0),c,.78);push(point(1,0,0),c,1.35);
    for(const n of [0,1,2,0,2,3,1,4,2,2,4,3])ids.push(idx+n);
  }
  function finish(){
    const geo=new T.BufferGeometry();
    geo.setAttribute('position',new T.Float32BufferAttribute(vertices,3));
    geo.setAttribute('color',new T.Float32BufferAttribute(colors,3));geo.setIndex(ids);geo.computeVertexNormals();
    const mat=new T.MeshStandardMaterial({name,vertexColors:true,roughness:.49,side:T.DoubleSide});
    const obj=new T.Mesh(geo,mat);obj.name=name;obj.castShadow=obj.receiveShadow=true;
    return obj;
  }
  return {leaf,finish};
}

export function silkCotton(m,seed=1924){
  const random=seeded(seed),arms=kit(m,'Kapok boughs'),crown=foliage('Scarlet canopy');
  const p=(v,a,r,y)=>[v[0]+Math.cos(a)*r,v[1]+y,v[2]+Math.sin(a)*r];
  const diameter=t=>.45*(1-t)**1.2+.052+.11*Math.exp(-18*t);
  const stem=[[0,-.24,0],[.06,1.3,.12],[-.22,3.05,.04],[.15,4.5,-.22],[.34,6.6,.04],[.54,8.42,.13]];
  arms.path('wood',stem,diameter,36,14);
  for(let n=0;n<10;n++){
    const a=n*TAU/10;
    arms.path('wood',[p(stem[1],a,.27,.45),p(stem[1],a,.38,-.61),p([0,0,0],a,.65,.23),p([0,0,0],a,1.52,-.05)],t=>.12*(1-t)+.025,11,6);
  }
  const coral=[0xc11e19,0xf84021,0xff6932,0x9a1220,0xfc9d3d],green=[0x2c624a,0x577839,0x5f992f,0x123939,0x789438];
  for(let j=0;j<16;j++){
    const a=j*2.399+random()*.35,len=3.7-j*.108+random()*.7;
    const base=[-.15+Math.max(0,j-7)*.07,2.04+j*.343,0];
    const mid=p(base,a+.2,len*.34,1.22),elbow=p(base,a-.06,len*.68,1.65+random()*.68);
    arms.path('wood',[base,mid,elbow,p(elbow,a,len*.32,.87)],t=>(.17-j*.005)*(1-t)**1.2+.016,17,7);
    for(let i=0;i<6;i++){
      const tilt=a+(i%2?1:-1)*(.32+random()),q=p(elbow,tilt,.38+random()*1.16,random()*1.2+.15);
      arms.path('wood',[i<2?mid:elbow,p(q,tilt,-.31,-.29),q],t=>.042*(1-t)+.006,7,5);
      for(let k=0;k<5;k++){
        const theta=a+TAU*k/5,tip=p(q,theta,.2+random()*.57,random()*.57-.16);
        for(let l=0;l<12;l++){
          const b=theta+l*2.4,r=random()*.39;
          crown.leaf(p(tip,b,r,random()*.2),b,random()*.23-.165,.22+random()*.28,.068+random()*.059,.05,green[Math.floor(random()*5)],random()-.5);
        }
        if(random()<.78){
          const pos=p(tip,theta,.3,.16);
          for(let h=0;h<5;h++)crown.leaf(pos,h*TAU/5+theta,.085+random()*.078,.17,.098,-.035,coral[Math.floor(random()*5)],.25);
          crown.leaf(pos,theta,.206,.014,.034,.024,0xffd479);
        }
      }
    }
  }
  const root=arms.finish();root.add(crown.finish());return root;
}

export function verge(){
  const garden=foliage('Fern bank'),rng=seeded(2209);
  for(let j=0;j<128;j++){
    const p=[(rng()-.5)*1.37,0,(rng()-.5)*5.72];
    for(let i=0;i<16;i++){
      const a=i*2.4+j,r=.09+rng()*.53;
      garden.leaf(p,a,.04+rng()*.38,r,.019+rng()*.042,r*.43,[0x275335,0x246259,0x548446,0x94aa54][i%4],.14);
    }
    if(j%4===0){
      const q=[p[0],.27,p[2]];
      for(let i=0;i<6;i++)garden.leaf(q,i*TAU/6,.09,.092,.053,-.02,i%3?0xff613b:0xffb85a);
    }
  }
  return garden.finish();
}

export function lanterns(m){
  const k=kit(m,'Lacquer lantern');
  const body=new T.LatheGeometry([[.08,-.26],[.24,-.19],[.307,-.09],[.32,0],[.307,.09],[.24,.19],[.08,.26]].map(([x,y])=>new T.Vector2(x,y)),24);
  k.mesh(body,'glow');
  for(const sign of [-1,1]){
    for(let j=0;j<3;j++)k.mesh(new T.TorusGeometry(.142+j*.017,.012,5,24),j===1?'gold':'wood',0,sign*(.257-j*.018),0,1,1,1,Math.PI/2);
  }
  for(let i=0;i<12;i++){
    const a=i*TAU/12;
    k.path('red',[-1,-.72,0,.72,1].map(h=>[Math.sin(a)*(.33-.18*h*h),h*.247,Math.cos(a)*(.33-.18*h*h)]),.008,10,4);
  }
  k.mesh(new T.CylinderGeometry(.007,.007,1.86,5),'gold',0,1.17,0);
  k.orb('gold',0,-.33,0,.049,.08,.049);
  for(let j=-2;j<=2;j++)k.path('red',[[0,-.39,0],[j*.016,-.63,.05],[j*.03+.06,-.86,.04]],.011,7,4);
  return k.finish();
}
