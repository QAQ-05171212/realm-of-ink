// Train a small MLP from distorted vector glyphs. Fourth class rejects unrelated strokes.
import {writeFile} from 'node:fs/promises';
import {features,infer} from '../sigil.mjs';
import {seeded} from './geometry.mjs';
const random=seeded(1924),noise=()=>2*random()-1;
const net={w:Array.from({length:384},()=>noise()*.23),b:Array(12).fill(0),v:Array.from({length:48},()=>noise()*.34),c:[0,0,0,0]};
function sample(label){
  const theta=random()*Math.PI*2;
  const templates=[[[0,0],[1,.03],[.03,.97],[1,1]],[[0,0],[.48,1],[1,0]],
    Array.from({length:25},(_,i)=>[.5+.5*Math.cos(theta+i*Math.PI/12),.5+.5*Math.sin(theta+i*Math.PI/12)]),
    [[[0,1],[.5,0],[1,1]],[[0,0],[1,1]],[[1,0],[0,1]],[[0,0],[1,0],[1,1]],[[0,0],[0,1],[1,1]],Array.from({length:6},()=>[random(),random()])][Math.floor(random()*6)]];
  const pts=templates[label],angle=noise()*.22,scale=1+noise()*.24;
  if(random()<.5)pts.reverse();
  return features(pts.map(([x,y])=>[(x+angle*y+.07*noise())*150*scale,(y-angle*x+.07*noise())*150]));
}
for(let n=0;n<22000;n++){
  const label=n%4,x=sample(label);if(!x)continue;
  const {hidden,scores}=infer(x,net),lr=.032/(1+n/17000);
  scores[label]-=1;
  for(let i=0;i<12;i++){
    let delta=0;
    for(let j=0;j<4;j++){
      delta+=net.v[j*12+i]*scores[j];
      net.v[j*12+i]-=lr*scores[j]*hidden[i];
    }
    delta*=lr*(1-hidden[i]**2);net.b[i]-=delta;
    for(let j=0;j<32;j++)net.w[i*32+j]-=delta*x[j];
  }
  for(let j=0;j<4;j++)net.c[j]-=lr*scores[j];
}
await writeFile(new URL('../../code/Assets/RealmOfInk/Combat/Resources/KangyuanSigil.json',import.meta.url),JSON.stringify(net,(_,x)=>typeof x==='number'?+x.toFixed(7):x)+'\n');
