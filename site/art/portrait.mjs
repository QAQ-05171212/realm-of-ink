import * as T from 'three';
import {kit, sweep, TAU} from './geometry.mjs';

// Cross sections from the point of the chin to the crown. Width, front and back
// are independent so the lower face can taper without flattening the profile.
const rings=[
  [-.218,.008,.138,.13],[-.213,.033,.154,.093],[-.198,.061,.16,.038],
  [-.173,.084,.16,-.012],[-.142,.11,.165,-.056],[-.107,.131,.17,-.099],
  [-.072,.144,.175,-.132],[-.036,.157,.179,-.153],[0,.164,.177,-.168],
  [.035,.164,.185,-.18],[.078,.17,.187,-.19],[.136,.171,.171,-.195],
  [.19,.148,.14,-.177],[.224,.115,.104,-.139],[.251,.065,.052,-.086],[.26,.002,-.01,-.015]
];
function section(y,i){
  let j=1;
  while(j<rings.length-1&&y>rings[j][0])j++;
  const a=rings[j-1],b=rings[j];
  return T.MathUtils.lerp(a[i],b[i],(y-a[0])/(b[0]-a[0]));
}
const bump=(x,r)=>Math.exp(-x*x/(r*r));
function front(x,y){
  const w=section(y,1),z=section(y,2),back=section(y,3),a=Math.abs(x);
  const base=z-(z-back)*.5*(1-Math.max(0,1-(x/w)**2)**.41);
  const nose=.044*bump(x,.026)*bump(y+.033,.076)+.019*bump(x,.023)*bump(y+.066,.022)
    +.012*bump(a-.023,.013)*bump(y+.074,.013);
  const cheek=.011*bump(a-.093,.044)*bump(y+.043,.033);
  const brow=.009*bump(a-.073,.05)*bump(y-.038,.017);
  const socket=-.016*bump(a-.07,.043)*bump(y,.02);
  return base+nose+cheek+brow+socket+.009*bump(x,.047)*bump(y+.129,.024);
}

function patch(cols,rows,sample,flip=false){
  const v=[],uv=[],ids=[];
  for(let j=0;j<=rows;j++)for(let i=0;i<=cols;i++){
    const u=i/cols,t=j/rows;
    v.push(...sample(u,t));uv.push(u,t);
    if(j<rows&&i<cols){
      const a=j*(cols+1)+i,b=a+cols+1;
      ids.push(...(flip?[a,b,a+1,b,b+1,a+1]:[a,a+1,b,b,a+1,b+1]));
    }
  }
  const g=new T.BufferGeometry();
  g.setAttribute('position',new T.Float32BufferAttribute(v,3));
  g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
  g.setIndex(ids);g.computeVertexNormals();
  // Coincident end points of thin eyelids share the adjacent surface normal.
  const n=g.attributes.normal;
  for(let i=0;i<n.count;i++){
    if(Math.hypot(n.getX(i),n.getY(i),n.getZ(i))<.1)n.copyAt(i,n,i%(cols+1)===0?i+1:i-1);
  }
  return g;
}

export function portrait(materials){
  const p=kit(materials,'Kangyuan portrait');
  p.mesh(patch(104,84,(u,v)=>{
    const y=-.218+.478*v,a=(u-.5)*TAU,x=section(y,1)*Math.sin(a);
    const z=section(y,2),b=section(y,3);
    return [x,y,Math.cos(a)>=0?front(x,y):(z+b+(z-b)*Math.cos(a))*.5];
  }),'porcelain');
  p.mesh(new T.CylinderGeometry(.083,.096,.197,24),'porcelain',0,-.219,-.016);
  for(const s of [-1,1]){
    p.orb('porcelain',s*.166,-.026,-.005,.032,.061,.036);
    p.orb('ear',s*.177,-.025,.018,.013,.035,.012);
    p.path('gold',[[s*.172,-.077,.008],[s*.18,-.112,.012],[s*.176,-.152,.01]],.003,9);
    p.mesh(new T.OctahedronGeometry(1),'jade',s*.176,-.15,.01,.012,.033,.012);
    const point=(x,y,offset)=>[s*x,y,front(x,y)+offset];
    const curve=(mat,coords,width,z)=>p.path(mat,coords.map(([x,y])=>point(x,y,z)),width,18,6);
    const eye=(u,v)=>{
      const x=.028+.089*u,center=-.008+.013*u;
      const y=center+Math.sin(Math.PI*u)**.72*(-.01+.024*v);
      return point(x,y,.003+.008*Math.sin(Math.PI*u));
    };
    p.mesh(patch(30,7,eye,s<0),'sclera');
    for(const [r,depth,mat] of [[.015,.013,'lash'],[.011,.014,'amber'],[.008,.015,'lash']]){
      p.mesh(patch(22,6,(u,v)=>{
        const x=.071+r*(2*u-1),h=Math.sqrt(Math.max(0,r*r-(x-.071)**2));
        const y=.001+T.MathUtils.lerp(-Math.min(.0105,h),Math.min(.009,h),v);
        return point(x,y,depth);
      },s<0),mat);
    }
    p.orb('sclera',...point(.071+s*.004,.006,.017),.0027,.0027,.0018);
    curve('lash',[[.028,-.008],[.046,.006],[.074,.012],[.103,.01],[.117,.006],[.124,.012]],t=>.0005+.0044*Math.sin(t*Math.PI),.012);
    curve('lash',[[.073,-.011],[.101,-.005],[.117,.005]],t=>.0005+.0017*t,.009);
    curve('ear',[[.035,.01],[.067,.024],[.104,.022],[.124,.019]],t=>.0005+.0012*Math.sin(t*Math.PI),.004);
    curve('lash',[[.021,.029],[.044,.033],[.083,.045],[.108,.047],[.138,.039]],t=>.0003+.008*Math.sin(Math.PI*t)**.6*(1.6-t),.005);
    curve('ear',[[.008,-.081],[.019,-.079],[.027,-.082]],t=>.0005+.002*Math.sin(t*Math.PI),.001);
  }
  for(const upper of [true,false]){
    p.mesh(patch(40,5,(u,v)=>{
      const x=.104*(u-.5),a=Math.abs(2*u-1),line=-.128+.002*a**2;
      const h=(1-a**1.6)*(upper ? .006+.002*bump(a-.27,.17) : .009);
      const y=line+h*(upper?v:v-1);
      return [x,y,front(x,y)+.001+.004*(1-a)*Math.sin(Math.PI*v)];
    }),upper?'lip':'rose');
  }
  p.path('smile',Array.from({length:11},(_,i)=>{
    const x=.0104*(i-5),y=-.128+.002*(x/.052)**2;return [x,y,front(x,y)+.002];
  }),t=>.0004+.0015*Math.sin(Math.PI*t),24,6);
  p.orb('hair',0,.101,-.069,.19,.195,.174);
  p.orb('hair',0,.159,.03,.181,.126,.156);
  p.orb('hair',0,.17,.096,.132,.084,.101);
  p.orb('hair',0,.025,-.139,.17,.238,.096);
  for(const s of [-1,1]){
    p.orb('hair',s*.133,.108,.031,.06,.125,.098);
    p.orb('hair',s*.119,.025,-.064,.067,.122,.129);
  }
  p.orb('hair',0,.259,-.112,.089,.098,.089);
  p.mesh(new T.TorusGeometry(.088,.014,8,36),'gold',0,.272,-.105,1,1,1,Math.PI/2);
  function lock(nodes,r,mat='hair'){
    const g=sweep(nodes,t=>.0005+r*(1-t**1.7),20,8);
    p.mesh(g,mat);
  }
  for(const s of [-1,1]){
    for(let i=0;i<6;i++){
      const x=.059+i*.021;
      lock([[s*x,.132,-.089],[s*x,-.043,-.137],[s*(x+.024),-.26,-.172],[s*(x+.1),-.407-i*.018,-.314]],.052,i%2?'hair':'silk');
      lock([[s*.011,.224,-.115],[s*(.055+.017*i),.255-.013*i,.057],[s*(.122+.008*i),.176-.015*i,.092],[s*(.17+.005*i),.077-.017*i,-.035]],.046,i%2?'hair':'silk');
    }
    for(let i=0;i<6;i++){
      lock([[s*.015,.229,.067],[s*(.072+.005*i),.185+.009*i,.159-i*.012],[s*(.154+.006*i),.103,.111-i*.015],[s*.181,.024,-.029]],.014,i%2?'hair':'silk');
    }
    lock([[s*.138,.156,.076],[s*.161,.052,.075],[s*.149,-.076,.088],[s*.174,-.241,.067]],.033);
    lock([[s*.139,.131,.101],[s*.16,.044,.075],[s*.154,-.092,.091],[s*.18,-.211,.07]],.012,'silk');
    for(let i=0;i<4;i++){
      const k=i*.011;
      lock([[s*.045,.214,.062],[s*(.068+k),.18,.144],[s*(.127+k),.098,.138-k],[s*(.137+k*.6),-.012-k,.105-k]],.028-i*.003,i%2?'hair':'silk');
    }
  }
  lock([[-.092,.196,.114],[-.052,.166,.18],[-.081,.105,.184],[-.131,.024,.142]],.02,'hair');
  lock([[-.079,.196,.133],[-.034,.151,.186],[-.041,.1,.192],[-.073,.061,.182]],.012,'silk');
  return p.finish();
}
