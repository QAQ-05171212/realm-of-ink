// Arc-length sampling keeps mouse and touch speeds independent of the classifier.
export function features(points){
  if(points.length<3||points.some(p=>!p.every(Number.isFinite)))return null;
  const distances=[0],lo=[Infinity,Infinity],hi=[-Infinity,-Infinity];
  for(const [i,p] of points.entries()){
    for(let j=0;j<2;j++){lo[j]=Math.min(lo[j],p[j]);hi[j]=Math.max(hi[j],p[j]);}
    if(i)distances.push(distances[i-1]+Math.hypot(p[0]-points[i-1][0],p[1]-points[i-1][1]));
  }
  const span=hi.map((v,j)=>v-lo[j]),length=distances.at(-1);
  if(Math.min(...span)<18||Math.min(...span)<.21*Math.max(...span)||length>6*Math.max(...span))return null;
  const output=[];
  for(let i=0,k=1;i<16;i++){
    const d=i*length/15;
    while(k<points.length-1&&distances[k]<d)k++;
    const t=(d-distances[k-1])/Math.max(.00001,distances[k]-distances[k-1]);
    for(let j=0;j<2;j++)output.push(2*((1-t)*points[k-1][j]+t*points[k][j]-lo[j])/span[j]-1);
  }
  return output;
}

export function infer(x,net){
  const layer=(input,w,b)=>b.map((bias,i)=>input.reduce((a,v,j)=>a+v*w[i*input.length+j],bias));
  const hidden=layer(x,net.w,net.b).map(Math.tanh);
  const logits=layer(hidden,net.v,net.c);
  const exp=logits.map(l=>Math.exp(l-Math.max(...logits))),sum=exp.reduce((a,b)=>a+b);
  const scores=exp.map(p=>p/sum);
  return {hidden,scores,index:scores.indexOf(Math.max(...scores))};
}

export function recognize(points,net){
  const x=features(points);
  if(!x)return null;
  const result=infer(x,net);
  if(result.index>2||result.scores[result.index]<.75)return null;
  return result;
}
