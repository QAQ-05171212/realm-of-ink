import './shadow-lab.css';
import * as T from 'three';
import { CustomShadowMap, decodeDepth } from './shadow-map.mjs';

const get=id=>document.getElementById(id);
const app=get('shadow-app'), canvas=get('shadow-canvas'), status=get('status');
const nextFrame=()=>new Promise(resolve=>requestAnimationFrame(resolve));

async function openLab() {
  const renderer=new T.WebGLRenderer({canvas,antialias:true,preserveDrawingBuffer:true});
  renderer.setPixelRatio(Math.min(devicePixelRatio,1.5));
  renderer.shadowMap.enabled=false; // No Three.js shadows are used anywhere in this lab.
  const scene=new T.Scene(); scene.background=new T.Color(0x142922);
  const shadow=new CustomShadowMap(renderer);
  const materials=[];
  function solid(geometry,color,x,y,z) {
    const material=shadow.receiver(color); materials.push(material);
    const mesh=new T.Mesh(geometry,material); mesh.position.set(x,y,z); scene.add(mesh); return mesh;
  }
  solid(new T.BoxGeometry(14,.3,14),0x9b9c7e,0,-.15,0);
  const blocker=solid(new T.BoxGeometry(1.5,2.6,1.5),0xad563b,0,1.3,0);
  solid(new T.CylinderGeometry(.48,.55,3.6,24),0x408475,-3,1.8,1);
  solid(new T.BoxGeometry(4,.45,1),0xad563b,-1.5,3.7,1);
  solid(new T.SphereGeometry(.85,32,24),0xb59958,3,.85,1.5);
  // Thin posts make low-resolution aliasing and PCF softness easy to compare.
  for(let i=0;i<5;++i) solid(new T.BoxGeometry(.12,1.8,.12),0x547263,1+i*.7,.9,-3);
  const camera=new T.PerspectiveCamera(43,1,.1,80);
  let yaw=.66,pitch=.68,distance=19, light=-35, movingX=0, pointer=null, previous=0;
  let busy=false, frameCount=0, cpu=0, pendingQuery=null, gpu=null;
  const gl=renderer.getContext(), timer=gl.getExtension('EXT_disjoint_timer_query_webgl2');
  const debug=gl.getExtension('WEBGL_debug_renderer_info');
  const environment={
    userAgent:navigator.userAgent,
    renderer:debug?gl.getParameter(debug.UNMASKED_RENDERER_WEBGL):gl.getParameter(gl.RENDERER),
    vendor:debug?gl.getParameter(debug.UNMASKED_VENDOR_WEBGL):gl.getParameter(gl.VENDOR),
    webgl:gl.getParameter(gl.VERSION),pixelRatio:renderer.getPixelRatio(),
  };
  function syncCamera() {
    camera.position.set(distance*Math.cos(pitch)*Math.sin(yaw),1+distance*Math.sin(pitch),distance*Math.cos(pitch)*Math.cos(yaw));
    camera.lookAt(0,1,0); camera.updateMatrixWorld();
  }
  function resize() {
    const bounds=canvas.parentElement.getBoundingClientRect();
    renderer.setSize(bounds.width,bounds.height,false);
    camera.aspect=bounds.width/bounds.height; camera.updateProjectionMatrix(); syncCamera();
  }
  function pollTimer() {
    if (!pendingQuery) return;
    const disjoint=gl.getParameter(timer.GPU_DISJOINT_EXT);
    if (disjoint || gl.getQueryParameter(pendingQuery,gl.QUERY_RESULT_AVAILABLE)) {
      if (!disjoint) gpu=gl.getQueryParameter(pendingQuery,gl.QUERY_RESULT)/1e6;
      gl.deleteQuery(pendingQuery); pendingQuery=null;
    }
  }
  const previewScene=new T.Scene(), previewCamera=new T.Camera();
  previewCamera.position.z=1;
  const previewUniform={value:shadow.target.texture};
  previewScene.add(new T.Mesh(new T.PlaneGeometry(2,2),new T.ShaderMaterial({
    uniforms:{depthMap:previewUniform},depthTest:false,depthWrite:false,toneMapped:false,
    vertexShader:'varying vec2 uv0; void main(){uv0=uv;gl_Position=vec4(position.xy,0.0,1.0);}',
    fragmentShader:`uniform sampler2D depthMap; varying vec2 uv0; void main(){
      float d=dot(texture2D(depthMap,uv0).rgb,vec3(65536.0,256.0,1.0))*255.0/16777215.0;
      gl_FragColor=vec4(vec3(d),1.0); }`,
  })));
  // One context: render preview offscreen, then copy genuine pixels to the 2D canvas.
  const previewTarget=new T.WebGLRenderTarget(256,256,{depthBuffer:false});
  const previewBytes=new Uint8Array(256*256*4);
  const previewContext=get('depth-preview').getContext('2d');
  function preview() {
    if (get('depth-preview').hidden) return;
    previewUniform.value=shadow.target.texture;
    renderer.setRenderTarget(previewTarget); renderer.render(previewScene,previewCamera);
    renderer.readRenderTargetPixels(previewTarget,0,0,256,256,previewBytes);
    renderer.setRenderTarget(null);
    const topDown=new Uint8ClampedArray(previewBytes.length);
    for(let y=0;y<256;++y) topDown.set(previewBytes.subarray(y*1024,(y+1)*1024),(255-y)*1024);
    previewContext.putImageData(new ImageData(topDown,256,256),0,0);
  }
  function render(measure=true) {
    shadow.updateLight(light); blocker.position.x=movingX;
    let query=null;
    if (timer && measure && !pendingQuery) { query=gl.createQuery(); gl.beginQuery(timer.TIME_ELAPSED_EXT,query); }
    const start=performance.now();
    shadow.render(scene);
    if (query) {gl.endQuery(timer.TIME_ELAPSED_EXT);pendingQuery=query;}
    renderer.render(scene,camera);
    cpu=performance.now()-start;
    ++frameCount;
  }
  function refreshReadouts() {
    get('light-value').value=light.toFixed(0)+'°'; get('blocker-value').value=movingX.toFixed(1)+' m';
    get('cpu').textContent=cpu.toFixed(3)+' ms';
    get('gpu').textContent=timer?(gpu===null?'等待计时':gpu.toFixed(3)+' ms'):'当前设备不支持';
    get('samples').textContent=(2*shadow.uniforms.roiRadius.value+1)**2;
    app.dataset.frames=String(frameCount);
  }
  get('resolution').addEventListener('change',e=>shadow.resize(Number(e.target.value)));
  get('filter').addEventListener('change',e=>{shadow.uniforms.roiRadius.value=Number(e.target.value);});
  for (const [id,uniform] of [['bias','roiBias'],['slope','roiSlopeBias']])
    get(id).addEventListener('input',e=>{shadow.uniforms[uniform].value=Number(e.target.value);get(id+'-value').value=Number(e.target.value).toFixed(4);});
  get('light').addEventListener('input',e=>{light=Number(e.target.value);get('animate-light').checked=false;});
  get('blocker').addEventListener('input',e=>{movingX=Number(e.target.value);get('animate-blocker').checked=false;});
  get('shadow-enabled').addEventListener('change',e=>{shadow.uniforms.roiEnabled.value=e.target.checked;});
  get('visibility').addEventListener('change',e=>{for(const m of materials)m.uniforms.roiView.value=e.target.checked?1:0;});
  get('depth-visible').addEventListener('change',e=>{get('depth-preview').hidden=!e.target.checked;});
  window.addEventListener('keydown',e=>{if(e.key==='F8'){e.preventDefault();get('depth-visible').click();}});
  get('reset').addEventListener('click',()=>{
    [yaw,pitch,distance,light,movingX]=[.66,.68,19,-35,0];syncCamera();
    for(const id of ['animate-light','animate-blocker','visibility']){get(id).checked=false;get(id).dispatchEvent(new Event('change'));}
    for(const [id,value] of [['resolution',1024],['filter',1],['bias',.001],['slope',.0015],['light',-35],['blocker',0]]) {
      get(id).value=value;get(id).dispatchEvent(new Event(['resolution','filter'].includes(id)?'change':'input'));
    }
    for(const id of ['shadow-enabled','depth-visible']){get(id).checked=true;get(id).dispatchEvent(new Event('change'));}
  });
  canvas.addEventListener('pointerdown',e=>{if(e.button!==0)return;pointer={id:e.pointerId,x:e.clientX,y:e.clientY,yaw,pitch};canvas.setPointerCapture(e.pointerId);});
  canvas.addEventListener('pointermove',e=>{if(pointer?.id!==e.pointerId)return;yaw=pointer.yaw-(e.clientX-pointer.x)*.006;pitch=T.MathUtils.clamp(pointer.pitch+(e.clientY-pointer.y)*.006,.18,1.4);syncCamera();});
  canvas.addEventListener('lostpointercapture',()=>{pointer=null;});
  canvas.addEventListener('wheel',e=>{e.preventDefault();distance=T.MathUtils.clamp(distance*Math.exp(e.deltaY*.001),9,30);syncCamera();},{passive:false});
  window.addEventListener('resize',resize);
  canvas.addEventListener('webglcontextlost',e=>{e.preventDefault();app.dataset.ready='false';status.textContent='图形连接中断，请刷新页面。';});
  canvas.addEventListener('webglcontextrestored',()=>location.reload());

  // Numerical oracle reads actual GPU depth, independently intersects scene triangles
  // along a light ray, and compares world-space receiver positions (not DOM flags).
  function probe(point,normal=[0,1,0]) {
    scene.updateMatrixWorld(true);
    const p=new T.Vector3(...point), uv=p.clone().applyMatrix4(shadow.uniforms.roiWorldToShadow.value);
    const pixels=shadow.readMap(), size=shadow.target.width;
    const b=shadow.uniforms.roiBias.value+shadow.uniforms.roiSlopeBias.value*(1-Math.max(0,new T.Vector3(...normal).dot(shadow.uniforms.roiLightDirection.value)));
    const outside=uv.x<0||uv.x>1||uv.y<0||uv.y>1||uv.z<0||uv.z>1;
    let lit=0,count=0;
    const radius=shadow.uniforms.roiRadius.value;
    for(let y=-radius;y<=radius;++y) for(let x=-radius;x<=radius;++x){
      const u=uv.x+x/size,v=uv.y+y/size;
      const offset=(Math.min(size-1,Math.max(0,Math.floor(v*size)))*size+Math.min(size-1,Math.max(0,Math.floor(u*size))))*4;
      lit+=outside||u<0||u>1||v<0||v>1||uv.z-b<=decodeDepth(pixels,offset)?1:0;++count;
    }
    const origin=new T.Vector3(uv.x*2-1,uv.y*2-1,-1).unproject(shadow.camera);
    const direction=new T.Vector3(0,0,-1).transformDirection(shadow.camera.matrixWorld);
    const hits=new T.Raycaster(origin,direction,0,shadow.camera.far).intersectObjects(scene.children,false);
    const reference=hits.length?hits[0].point.clone().applyMatrix4(shadow.uniforms.roiWorldToShadow.value).z:1;
    const offset=(Math.min(size-1,Math.max(0,Math.floor(uv.y*size)))*size+Math.min(size-1,Math.max(0,Math.floor(uv.x*size))))*4;
    return {uv:uv.toArray(),stored:decodeDepth(pixels,offset),reference,visibility:lit/count,expectedOccluded:!outside&&uv.z-b>reference};
  }
  async function measureOne(size,radius) {
    shadow.resize(size);shadow.uniforms.roiRadius.value=radius;
    const submissions=[],gpuDepth=[],gpuFrame=[];
    for(let i=0;i<12;++i){render(false);await nextFrame();}
    for(let i=0;i<24;++i){
      const q=timer?gl.createQuery():null;
      const qFrame=timer?gl.createQuery():null;
      const start=performance.now();
      shadow.updateLight(light);blocker.position.x=movingX;
      if(q)gl.beginQuery(timer.TIME_ELAPSED_EXT,q);
      shadow.render(scene);
      if(q){gl.endQuery(timer.TIME_ELAPSED_EXT);gl.beginQuery(timer.TIME_ELAPSED_EXT,qFrame);}
      renderer.render(scene,camera);
      if(q)gl.endQuery(timer.TIME_ELAPSED_EXT);
      submissions.push(performance.now()-start);
      if(q){
        let available=false;
        for(let wait=0;wait<120;++wait){await nextFrame();if(gl.getQueryParameter(qFrame,gl.QUERY_RESULT_AVAILABLE)){available=true;break;}}
        if(available&&!gl.getParameter(timer.GPU_DISJOINT_EXT)){
          gpuDepth.push(gl.getQueryParameter(q,gl.QUERY_RESULT)/1e6);
          gpuFrame.push(gl.getQueryParameter(qFrame,gl.QUERY_RESULT)/1e6);
        }
        gl.deleteQuery(q);gl.deleteQuery(qFrame);
      }else await nextFrame();
    }
    const mean=values=>values.length?values.reduce((a,b)=>a+b,0)/values.length:null;
    return {size,radius,taps:(radius*2+1)**2,samples:submissions.length,gpuSamples:gpuDepth.length,
      cpuSubmissionMs:mean(submissions),gpuDepthMs:mean(gpuDepth),gpuReceiverMs:mean(gpuFrame)};
  }
  async function experiment() {
    if(busy)throw new Error('Experiment already running');
    busy=true;
    for(const control of document.querySelectorAll('aside input, aside select, aside button')) control.disabled=true;
    const saved={size:shadow.target.width,radius:shadow.uniforms.roiRadius.value};
    try {
      // Retire an interactive timer before starting serial experiment queries.
      for(let wait=0;pendingQuery&&wait<120;++wait){await nextFrame();pollTimer();}
      if(pendingQuery){gl.deleteQuery(pendingQuery);pendingQuery=null;}
      const rows=[];
      for(const size of [256,512,1024,2048])for(const radius of [0,1,2]){
        status.textContent=`测量中：${size}² / ${(2*radius+1)} × ${(2*radius+1)}`;
        rows.push(await measureOne(size,radius));
      }
      return {environment:{...environment,canvas:[canvas.width,canvas.height],light,blockerX:movingX,bias:shadow.uniforms.roiBias.value,slopeBias:shadow.uniforms.roiSlopeBias.value,camera:{yaw,pitch,distance}},
        method:'12 warmup + 24 measured submissions per setting; GPU disjoint samples discarded; receiver timing excludes depth pass and preview; CPU excludes readback and preview',rows};
    } finally {
      shadow.resize(saved.size);shadow.uniforms.roiRadius.value=saved.radius;busy=false;
      for(const control of document.querySelectorAll('aside input, aside select, aside button')) control.disabled=false;
      status.textContent='独立深度贴图 → 接收点比较 → 直接光照';
    }
  }
  get('experiment').addEventListener('click',async()=>{
    try {
      const result=await experiment(),url=URL.createObjectURL(new Blob([JSON.stringify(result,null,2)],{type:'application/json'}));
      const a=document.createElement('a');a.href=url;a.download='task05-shadow-experiment.json';a.click();URL.revokeObjectURL(url);
    }catch(error){status.textContent=error.message;console.error(error);}
  });
  function readVisibility(point) {
    const target=new T.WebGLRenderTarget(canvas.width,canvas.height);
    const old=materials.map(m=>m.uniforms.roiView.value), pixel=new Uint8Array(4);
    try {
      for(const m of materials)m.uniforms.roiView.value=1;
      renderer.setRenderTarget(target);renderer.render(scene,camera);
      const p=new T.Vector3(...point).project(camera);
      renderer.readRenderTargetPixels(target,Math.floor((p.x+1)*target.width/2),Math.floor((p.y+1)*target.height/2),1,1,pixel);
      return [...pixel];
    } finally {
      materials.forEach((m,i)=>{m.uniforms.roiView.value=old[i];});renderer.setRenderTarget(null);target.dispose();
    }
  }
  window.shadowLab={probe,readVisibility,render:()=>{render(false);preview();},experiment,environment,
    snapshot:()=>({size:shadow.target.width,radius:shadow.uniforms.roiRadius.value,bias:shadow.uniforms.roiBias.value,light,blockerX:movingX,nativeShadows:renderer.shadowMap.enabled,frames:frameCount}),
  };
  resize();render();preview();refreshReadouts();
  app.dataset.ready='true';status.textContent='独立深度贴图 → 接收点比较 → 直接光照';
  function frame(now){
    const dt=Math.min((now-previous)/1000,.05);previous=now;
    if(!busy){
      pollTimer();
      if(get('animate-light').checked)light=((light+dt*22+180)%360)-180;
      if(get('animate-blocker').checked)movingX=2*Math.sin(now/1000);
      render();
      if(frameCount%15===0){preview();refreshReadouts();}
    }
    requestAnimationFrame(frame);
  }
  requestAnimationFrame(frame);
}
openLab().catch(error=>{status.textContent='实验台加载失败，请检查 WebGL 2 支持。';console.error(error);});
