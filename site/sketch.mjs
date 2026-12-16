// Reconstruct a flight profile at uniform longitudinal samples from a freehand stroke.
export function profile(points) {
  if(points.length<3 || !points.every(p=>p.length===2&&p.every(v=>Number.isFinite(v)&&v>=0&&v<=1)))return null;
  const path=points[0][0]>.5?[...points].reverse():points;
  if(path[0][0]>.1 || path.at(-1)[0]<.9 || path[0][1]<.65 || path.at(-1)[1]<.65)return null;
  let far=0;
  for(const [x] of path){if(x<far-.08)return null;far=Math.max(x,far);}
  const heights=Array.from({length:65},(_,i)=>{
    const x=i/64;
    let sum=0,weight=0;
    for(const [u,v] of path){
      const w=Math.exp(-650*(u-x)**2);weight+=w;sum+=w*(1-v);
    }
    return weight>1e-6?sum/weight:0;
  });
  if(Math.max(...heights)<.55)return null;
  // Maintain a safe vertical clearance over the three 2.5 m walls.
  return heights.map((h,i)=>Math.sin(Math.PI*i/64)**.6*(4.6+h*5));
}

export function startFlight(s,points){
  if(!s.ritual||s.lamps.length===2||s.z<13||s.z>15||s.transition||s.flight)return false;
  const path=profile(points);if(!path)return false;
  s.path=path;s.takeoff={x:s.x,z:s.z};s.samples=points.length;s.flight={t:0,from:s.x,start:s.z};
  return true;
}

export function advanceFlight(s,dt){
  if(!s.flight || !Number.isFinite(dt) || dt<=0)return;
  const f=s.flight;
  f.t=Math.min(1,f.t+dt/4);
  s.x=f.from*(1-f.t);s.z=f.start+(36-f.start)*f.t;
  const pos=f.t*64,i=Math.min(Math.floor(pos),63);
  s.height=s.path[i]+(s.path[i+1]-s.path[i])*(pos-i);
  if(f.t===1){
    s.height=0;s.flight=null;s.lamps=['ink-lamp','day-lamp'];s.checkpoint=2;
  }
}

export function sketchBoard(container,done){
  const canvas=document.createElement('canvas');canvas.width=720;canvas.height=260;
  canvas.className='sketch-board';container.append(canvas);
  const ctx=canvas.getContext('2d'),message=document.createElement('p');container.append(message);
  let points=[],pointer=null;
  function paint(){
    ctx.fillStyle='#10282d';ctx.fillRect(0,0,720,260);
    ctx.strokeStyle='#274448';ctx.lineWidth=1;
    for(let x=0;x<720;x+=24){ctx.beginPath();ctx.moveTo(x,0);ctx.lineTo(x,260);ctx.stroke();}
    for(let y=0;y<260;y+=24){ctx.beginPath();ctx.moveTo(0,y);ctx.lineTo(720,y);ctx.stroke();}
    ctx.strokeStyle='#c49751';ctx.lineWidth=3;
    for(const x of [42,678]){ctx.beginPath();ctx.arc(x,217,24,0,Math.PI*2);ctx.stroke();}
    ctx.fillStyle='#f1e1a8';ctx.font='20px sans-serif';ctx.fillText('↑  越过此线',300,96);
    ctx.setLineDash([6,8]);ctx.beginPath();ctx.moveTo(0,117);ctx.lineTo(720,117);ctx.stroke();ctx.setLineDash([]);
    ctx.strokeStyle='#8bf6d7';ctx.lineWidth=5;ctx.beginPath();
    for(const [x,y] of points)ctx.lineTo(x*720,y*260);ctx.stroke();
    message.textContent='轨迹采样 '+points.length+' 点';
  }
  function sample(e){
    const b=canvas.getBoundingClientRect();points.push([(e.clientX-b.left)/b.width,(e.clientY-b.top)/b.height]);paint();
  }
  canvas.onpointerdown=e=>{if(pointer!==null)return;pointer=e.pointerId;canvas.setPointerCapture(pointer);points=[];sample(e);};
  canvas.onpointermove=e=>{if(pointer===e.pointerId)sample(e);};
  canvas.onpointercancel=()=>{pointer=null;};
  canvas.onpointerup=e=>{
    if(pointer!==e.pointerId)return;
    sample(e);pointer=null;
    if(!done(points))message.textContent='从左下到右下连起两枚金环，向上越过虚线，保持向前。';
  };
  paint();
}
