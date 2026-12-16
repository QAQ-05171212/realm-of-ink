import './adventure.css';
import {viewHands} from './art/hands.mjs';
import {recognize} from './sigil.mjs';
import model from '../code/Assets/RealmOfInk/Combat/Resources/KangyuanSigil.json';
import {awaken} from './sky-rift.mjs';
import {startFlight,advanceFlight,sketchBoard} from './sketch.mjs';
import * as T from 'three';
import {basis,rayAt} from './space.mjs';
import {STEP} from './combat-adapter.mjs';
import {newJourney,chapter,pages,lanterns,relics,marks,obstacles,ARENA_Z,moveJourney,changeWorld,updateWorld,nearby,interact,sealOrder,align,finishFight,retry,save,restore} from './adventure-flow.mjs';
import {buildWorld} from './adventure-world.mjs';
import {blend} from './adventure-flow.mjs';
import {RoomEnvironment} from 'three/addons/environments/RoomEnvironment.js';
import {createArtPipeline} from './art/postprocessing.mjs';
import {culture,unlockedCulture} from './culture.mjs';

const get=id=>document.getElementById(id),app=get('journey'),canvas=get('journey-view'),dialog=get('journey-dialog');
const trail=get('gesture-trail'),pen=trail.getContext('2d');
const bars=Array.from({length:12},()=>get('activation').appendChild(document.createElement('i')));
let drawing=null,casting=0;
function readGesture(points){
  const prediction=recognize(points,model);
  const label=get('sigil-output');
  if(!prediction){label.textContent='笔迹未识别，放大一些再画';return;}
  const {index,scores,hidden}=prediction;
  const match=index+1===state.sky.wave;
  if(match)casting=index+1;
  for(let i=0;i<12;i++)bars[i].style.height=(10+88*Math.abs(hidden[i]))+'%';
  label.textContent='AI  '+['引雷','展翼','补日'][index]+'  '+(scores[index]*100).toFixed(1)+'%'+(match?'  ·  共鸣':'  ·  请按次序');
}
function endStroke(){drawing=null;trail.hidden=true;}
const SLOT='realm-of-ink-journey-v1',titles=['康园 · 第十日','一笔凌云','视界机关','红棉试炼','万象归元'];
const elementNames=['金 · 穿甲','木 · 破甲','水 · 缓行','火 · 克生灵','土 · 双重结界'];
let state=newJourney(),started=false,paused=true,seenCombat=false,ended=false,deathShown=false;
let yaw=0,pitch=.26,cameraDistance=7.2,previous=performance.now(),accumulator=0,facing=0,noticeUntil=0,lastSave=0;
let pointer=null,ritual=[],audio=null,muted=false,hurtUntil=0,walking=false;
let graph=false,pencil=false;
let firstPerson=new URLSearchParams(location.search).get('view')==='first',eyePitch=0,snapView=false;
let bob=true,lookX=0,lookY=0,freeCursor=false;
const tracking=()=>started&&!paused&&!photo&&firstPerson&&!state.observing&&!ended&&!freeCursor;
function releaseMouse(){
  if(document.pointerLockElement===canvas)document.exitPointerLock();
  pointer=null;endStroke();lookX=lookY=0;
}
function engageMouse(){
  if(!tracking()||document.pointerLockElement||!matchMedia('(any-pointer:fine)').matches)return;
  try{canvas.requestPointerLock?.()?.catch(()=>{});}catch{}
}
document.addEventListener('pointerlockchange',()=>{
  if(document.pointerLockElement===canvas){if(!tracking())releaseMouse();}
  else {endStroke();pointer=null;if(tracking())freeCursor=true;}
});
function toggleView(){
  if(!started||paused||state.observing)return;
  firstPerson=!firstPerson;snapView=true;freeCursor=false;
  releaseMouse();engageMouse();
}
get('view-mode').addEventListener('click',toggleView);
let photo=false,captureRequested=false;
const keys=new Set(),pending={};
const storage={get(){try{return localStorage.getItem(SLOT);}catch{return null;}},set(value){try{localStorage.setItem(SLOT,value);}catch{}}};
const checkpoint=()=>storage.set(save(state));
function announce(text,seconds=3){get('notice').textContent=text;noticeUntil=performance.now()+seconds*1000;}
function tone(frequency=440,length=.12){
  if(muted||!audio||audio.state!=='running')return;
  const oscillator=audio.createOscillator(),gain=audio.createGain();oscillator.type='sine';oscillator.frequency.value=frequency;
  gain.gain.setValueAtTime(.045,audio.currentTime);gain.gain.exponentialRampToValueAtTime(.0001,audio.currentTime+length);
  oscillator.connect(gain).connect(audio.destination);oscillator.start();oscillator.stop(audio.currentTime+length);
}
function closeDialog(){dialog.close();document.activeElement?.blur();paused=false;engageMouse();keys.clear();Object.keys(pending).forEach(k=>delete pending[k]);previous=performance.now();}
function button(label,action,primary=false){const b=document.createElement('button');b.textContent=label;if(primary)b.className='gold';b.addEventListener('click',action);return b;}
function modal(title,text,actions=[['继续旅程',closeDialog]],kicker='康园手札'){
  paused=true;releaseMouse();keys.clear();checkpoint();get('dialog-title').textContent=title;get('dialog-kicker').textContent=kicker;
  get('dialog-content').textContent=text;get('dialog-actions').replaceChildren(...actions.map(([label,fn],i)=>button(label,fn,i===0)));
  if(!dialog.open)dialog.showModal();
}
dialog.addEventListener('cancel',event=>{event.preventDefault();if(!ended&&!deathShown)closeDialog();});
function journal(){
  modal('一路所得',state.collected.length?pages.filter(p=>state.collected.includes(p.id)).map(p=>p.title+'\n'+p.text).join('\n\n'):'手札还是空白。靠近发光册页，按 E 查看。');
  const line=document.createElement('p');line.className='tip-detail';
  const a=document.createElement('a');a.href='https://www.sysu.edu.cn/xxg/zdjj1.htm';a.target='_blank';a.rel='noopener';a.textContent='校训出处 · 中山大学';line.append(a);get('dialog-content').append(line);
  if(state.relics.length){const p=document.createElement('p');p.textContent='藏品：'+relics.filter(r=>state.relics.includes(r.id)).map(r=>r.title).join('、');get('dialog-content').append(p);}
}
function cultureBook(){
  if(photo)togglePhoto();
  const entries=unlockedCulture(state);
  modal('康园山海图志',`已寻访 ${entries.length} / ${culture.length} 篇。沿途收集文脉与藏品，续写你的图志。`,[['返回旅程',closeDialog]],'文脉 · 造物 · 新知');
  const layout=document.createElement('div');layout.className='culture-layout';
  const tabs=document.createElement('nav');tabs.className='culture-tabs';tabs.setAttribute('aria-label','图志篇目');
  const article=document.createElement('article');article.className='culture-article';
  const select=entry=>{
    article.replaceChildren();
    const group=document.createElement('p');group.className='eyebrow';group.textContent=entry.group;
    const title=document.createElement('h3');title.textContent=entry.title;const subtitle=document.createElement('p');subtitle.className='culture-subtitle';subtitle.textContent=entry.subtitle;
    const body=document.createElement('p');body.textContent=entry.body;const source=document.createElement(entry.link?'a':'p');source.textContent=entry.source;source.className='culture-source';
    if(entry.link){source.href=entry.link;source.target='_blank';source.rel='noopener';}
    article.append(group,title,subtitle,body,source);tabs.querySelectorAll('button').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.entry===entry.id)));
  };
  entries.forEach(entry=>{const b=button(entry.title,()=>select(entry));b.dataset.entry=entry.id;tabs.append(b);});
  layout.append(tabs,article);get('dialog-content').append(layout);dialog.classList.add('culture-dialog');select(entries[0]);
}
dialog.addEventListener('close',()=>dialog.classList.remove('culture-dialog'));
function togglePhoto(){
  if(!started||paused||dialog.open)return;
  photo=!photo;app.dataset.photo=String(photo);get('photo-tools').hidden=!photo;keys.clear();Object.keys(pending).forEach(k=>delete pending[k]);
  if(photo){releaseMouse();checkpoint();}else engageMouse();
}
get('culture').addEventListener('click',cultureBook);get('photo').addEventListener('click',togglePhoto);get('leave-photo').addEventListener('click',togglePhoto);
get('capture-photo').addEventListener('click',()=>{captureRequested=true;});
function pauseMenu(){
  if(!started||ended||deathShown)return;
  modal('暂歇片刻','进度已保存。可从最近的章节节点继续。',[
    ['继续旅程',closeDialog],['查看操作',help],['回到检查点',()=>{retry(state);deathShown=false;closeDialog();resetCamera();checkpoint();}],
    [muted?'开启声音':'关闭声音',()=>{muted=!muted;pauseMenu();}],['返回封面',()=>{dialog.close();started=false;paused=true;get('journey-intro').hidden=false;get('journey-hud').hidden=true;get('continue').hidden=false;}],
  ]);
}
function help(){modal('执笔入园','守印人：按住 J 引雷，K 反击金星，L 召应龙。过门后按 B 手绘飞行路径，G 查看渲染数据，H 切换彩铅。\n\n探索：WASD 或方向键移动，Shift 疾行；I 切换第一、第三人称，第一人称移动鼠标转头，按 Alt 切换光标，N 开关步伐起伏，第三人称拖动转向、滚轮缩放。靠近物件按 E，按 R 切换现实与画境。\n\n观测：进入视界观测台后，按提示点击场景中的字环；P 切换透视与正交。\n\n试炼：按住 J 连续挥笔，按住 F 蓄力后松开；空格闪避，Z 飞剑，X 结界，1–5 换元素。第一阶段用木破甲，第二阶段用火反击。红圈表示攻击落点。\n\nC 康园山海图志，Tab 手札，F6 留影，Esc 暂停。手机可使用屏幕按钮和方向键。');}
function sketch(){
  if(paused||chapter(state)!==2||state.flight||state.transition)return;
  if(state.z<13||state.z>15){announce('到第一道门北侧的金线处起笔，距院门一至三步。');return;}
  modal('一笔凌云','用鼠标或手指画一条飞行曲线。横向是前进距离，纵向是飞行高度。松手后沿你的曲线飞越回廊。',[['返回庭院',closeDialog]],'中山大学计算机学院 · 自由手绘场景');
  sketchBoard(get('dialog-content'),points=>{
    if(!startFlight(state,points))return false;
    closeDialog();yaw=0;graph=true;tone(523,.48);return true;
  });
}
function togglePencil(){pencil=!pencil;announce(pencil?'彩铅分层 · 轮廓、明暗、排线':'恢复场景原色');}
get('sketch').onclick=sketch;get('pencil').onclick=togglePencil;get('lab').onclick=()=>{graph=!graph;};
function resetCamera(){casting=0;endStroke();snapView=true;eyePitch=0;yaw=0;pitch=.26;cameraDistance=7.2;accumulator=0;}
function begin(resume=false){
  state=resume?restore(storage.get())||newJourney():newJourney();started=true;paused=false;ended=false;deathShown=false;seenCombat=false;
  photo=false;app.dataset.photo='false';get('photo-tools').hidden=true;
  freeCursor=false;resetCamera();engageMouse();get('journey-intro').hidden=true;get('journey-hud').hidden=false;get('continue').hidden=true;
  if(window.AudioContext){audio??=new AudioContext();audio.resume();}
  checkpoint();previous=performance.now();noticeUntil=0;if(resume)announce('已回到最近的章节节点');
}
get('begin').addEventListener('click',()=>begin(false));get('continue').addEventListener('click',()=>begin(true));
get('journal').addEventListener('click',journal);get('pause').addEventListener('click',pauseMenu);
function ritualMenu(){
  ritual=[];
  modal('归卷铜印','以学始，以思明，以行成。\n依次点亮三枚印记，续上篇章。',[]);
  const slots=document.createElement('p');slots.className='ritual-slots';slots.id='ritual-slots';slots.textContent='○　○　○';get('dialog-content').append(slots);
  for(const p of [pages[2],pages[0],pages[1]])get('dialog-actions').append(button(p.title,()=>{
    ritual.push(p.id);slots.textContent=ritual.map(id=>pages.find(item=>item.id===id).title).join(' · ');
    if(ritual.length===3){
      if(sealOrder(state,ritual)){closeDialog();checkpoint();tone(587,.7);announce('铜印归位。沿中轴进入两界回廊。',5);}
      else{ritual=[];slots.textContent='次序未合，再读一遍提示。';tone(180,.2);}
    }
  }));
  get('dialog-actions').append(button('稍后再解',closeDialog));
}
function use(){
  if(!started||paused)return;
  const p=interact(state);if(!p)return;
  tone(660,.2);checkpoint();
  if(p.type==='page'||p.type==='relic')modal(p.title,p.text);
  if(p.type==='ritual'){
    if(state.collected.length<3)announce('铜印缺少三页文脉。现实与画境中都留有册页。',4);
    else ritualMenu();
  }
  if(p.type==='lamp')announce(state.lamps.length===2?'两盏灯同时亮起，回廊尽头的院门已开。':'灯火已续。另一盏灯留在另一重世界。',4);
  if(p.type==='observatory')releaseMouse();
  if(p.type==='observatory')announce('先在透视中点「天」，再按 P 切为正交点「地」，最后回透视点「人」。',7);
}
get('interact').addEventListener('click',use);
function realm(){if(!changeWorld(state))announce(state.fight&&!state.fight.finished?'试炼中凝神应战，暂时无法切换两界。':'先走到开阔位置，再切换两界。');else tone(state.ink?294:440,.4);}
get('realm-button').addEventListener('click',realm);
function projection(){if(state.observing){state.projection=state.projection==='perspective'?'orthographic':'perspective';tone(523,.12);}}
get('projection-button').addEventListener('click',projection);
get('element-button').addEventListener('click',()=>{if(state.fight)state.fight.affinity=(state.fight.affinity+1)%5;});
const aliases={arrowup:'w',arrowdown:'s',arrowleft:'a',arrowright:'d'};
const actionKeys={' ':'dodge',z:'sword',x:'shield',j:'light',k:'surge',l:'dragon'};
function down(key){keys.add(key);if(actionKeys[key])pending[actionKeys[key]]=true;}
function key(event){
  if(!started)return;
  const k=aliases[event.key.toLowerCase()]||event.key.toLowerCase();
  if(event.type==='keyup'){keys.delete(k);return;}
  if(k==='f6'){event.preventDefault();if(!event.repeat)togglePhoto();return;}
  if(k==='escape'){event.preventDefault();if(photo)togglePhoto();else if(dialog.open){if(!ended&&!deathShown)closeDialog();}else if(state.observing){state.observing=false;engageMouse();}else pauseMenu();return;}
  if(paused)return;
  if(photo)return;
  if(['w','a','s','d','j','k','l','b','g','h','f',' ','z','x','e','r','p','tab','shift','1','2','3','4','5'].includes(k))event.preventDefault();
  down(k);if(event.repeat)return;
  if(k==='alt'&&firstPerson&&!state.observing){
    event.preventDefault();freeCursor=!freeCursor;
    if(freeCursor)releaseMouse();else engageMouse();
  }
  if(k==='n'){bob=!bob;announce(bob?'步伐起伏开启':'步伐起伏关闭');}
  if(k==='q'&&state.fight&&!firstPerson)state.fight.locked=!state.fight.locked;
  if(k==='i')toggleView();if(k==='b')sketch();if(k==='g')graph=!graph;if(k==='h')togglePencil();
  if(k==='e')use();if(k==='r')realm();if(k==='p')projection();if(k==='tab')journal();if(k==='c')cultureBook();
  if(state.fight&&/^[1-5]$/.test(k))state.fight.affinity=Number(k)-1;
}
window.addEventListener('keydown',key);window.addEventListener('keyup',key);
for(const element of document.querySelectorAll('[data-control]')){
  element.addEventListener('pointerdown',event=>{event.preventDefault();element.setPointerCapture(event.pointerId);if(!paused)down(element.dataset.control);});
  element.addEventListener('lostpointercapture',()=>keys.delete(element.dataset.control));
}
window.addEventListener('blur',()=>{keys.clear();if(started&&!paused&&!ended&&!deathShown)pauseMenu();});
document.addEventListener('visibilitychange',()=>{if(document.hidden){checkpoint();keys.clear();if(started&&!paused&&!ended&&!deathShown)pauseMenu();}});

function boot(){
  const requestedQuality=new URLSearchParams(location.search).get('quality');
  let quality=['cinematic','balanced','performance'].includes(requestedQuality)?requestedQuality:matchMedia('(max-width:650px)').matches?'performance':'balanced';
  const renderer=new T.WebGLRenderer({canvas,antialias:true,powerPreference:'high-performance'});
  renderer.setPixelRatio(Math.min(devicePixelRatio,quality==='cinematic'?1.8:quality==='balanced'?1.25:.7));renderer.toneMapping=T.ACESFilmicToneMapping;renderer.toneMappingExposure=.91;
  renderer.info.autoReset=false;
  renderer.shadowMap.enabled=quality!=='performance';renderer.shadowMap.type=T.PCFShadowMap;renderer.shadowMap.autoUpdate=false;
  const scene=new T.Scene();scene.background=new T.Color(0x82968b);scene.fog=new T.FogExp2(0x82968b,.009);
  const pmrem=new T.PMREMGenerator(renderer),room=new RoomEnvironment();
  const environmentMap=pmrem.fromScene(room,.04);scene.environment=environmentMap.texture;scene.environmentIntensity=.52;room.dispose();pmrem.dispose();
  const sun=new T.DirectionalLight(0xffd4a0,3.1);sun.castShadow=true;
  Object.assign(sun.shadow.camera,{left:-22,right:22,top:24,bottom:-24,near:.1,far:100});sun.shadow.mapSize.set(quality==='cinematic'?2048:1024,quality==='cinematic'?2048:1024);sun.shadow.normalBias=.035;
  scene.add(sun,sun.target,new T.HemisphereLight(0xb2cfcc,0x3e4639,1.05));
  const world=buildWorld(scene,quality),hands=viewHands(scene,world.materials);
  const perspective=new T.PerspectiveCamera(53,1,.12,420),orthographic=new T.OrthographicCamera(-6,6,6,-6,.12,420);
  const pipeline=createArtPipeline(renderer,scene,perspective,quality),inkCenter=new T.Vector2(.5,.45);
  get('art-quality').value=quality;
  get('art-quality').addEventListener('change',()=>{
    quality=get('art-quality').value;renderer.setPixelRatio(Math.min(devicePixelRatio,quality==='cinematic'?1.8:quality==='balanced'?1.25:.7));renderer.shadowMap.enabled=quality!=='performance';
    const size=quality==='cinematic'?2048:1024;sun.shadow.map?.dispose();sun.shadow.map=null;sun.shadow.mapSize.set(size,size);renderer.shadowMap.needsUpdate=true;
    pipeline.setQuality(quality);world.setQuality(quality);resize();get('art-quality').blur();
  });
  let camera=perspective,shadowTime=-1,lastHP=100,lastChapter=1;
  let lastHits=0,impact=0;
  const rival=new T.Vector3();
  const aim=new T.Vector3(),destination=new T.Vector3(),cameraOffset=new T.Vector3(),cameraHit=new T.Vector3(),cameraBox=new T.Box3(),raycaster=new T.Raycaster(),cameraRay=new T.Raycaster();
  const map=get('mini-map'),ctx=map.getContext('2d');
  function resize(){
    const w=app.clientWidth,h=Math.max(1,app.clientHeight),aspect=w/h;
    perspective.aspect=aspect;perspective.fov=aspect<.7?66:53;perspective.updateProjectionMatrix();
    const half=Math.max(4.2,5.5/aspect);orthographic.top=half;orthographic.bottom=-half;orthographic.left=-half*aspect;orthographic.right=half*aspect;orthographic.updateProjectionMatrix();
    renderer.setSize(w,h,false);
    pipeline.resize(w,h);
  }
  function updateCamera(dt){
    camera=state.observing&&state.projection==='orthographic'?orthographic:perspective;
    const eye=started&&firstPerson&&!state.observing;
    world.hero.root.visible=!eye;
    const lift=hands.update(state,dt,eye&&!photo&&!paused&&!drawing,bob,lookX,lookY,perspective.aspect);
    lookX=lookY=0;
    const duel=started&&state.fight&&!state.fight.finished?state.fight:null;
    if(duel&&duel.hits>lastHits)impact=duel.descent>0?1:.5;
    lastHits=duel?.hits||0;
    impact=Math.max(0,impact-dt*3.3);
    if(duel)rival.set(duel.boss.x,1.65,ARENA_Z+duel.boss.z);
    if(duel?.locked&&!eye)yaw=Math.atan2(rival.x-state.x,rival.z-state.z);
    const fov=eye?75:53+impact*5;
    if(perspective.fov!==fov){perspective.fov=fov;perspective.updateProjectionMatrix();}
    if(snapView){dt=1;snapView=false;}
    if(!started){const t=performance.now()*.000018;camera.position.set(12+Math.sin(t)*1.4,4,-20);aim.set(6,4.9,2);}
    else if(state.observing){destination.set(0,4.8,40);aim.set(0,1.4,49);camera.position.copy(destination);}
    else if(eye){
      const tilt=T.MathUtils.clamp(eyePitch-(!state.ritual&&!state.collected.length ? .17 : 0)+(state.flight ? .22 : 0),-1.49,1.49);
      camera.position.set(state.x,1.74+lift+(state.height||0),state.z);
      aim.set(Math.sin(yaw)*Math.cos(tilt),-Math.sin(tilt),Math.cos(yaw)*Math.cos(tilt)).add(camera.position);
    }
    else{
      aim.set(state.x,1.25+(state.height||0),state.z);
      if(!state.ritual&&!state.collected.length)aim.y=2.75;
      if(duel)aim.lerp(rival,.36);
      const horizontal=cameraDistance*Math.cos(pitch);
      destination.set(state.x-Math.sin(yaw)*horizontal,Math.max(.6,1.15+cameraDistance*Math.sin(pitch))+(state.height||0),state.z-Math.cos(yaw)*horizontal);
      if(duel&&duel.locked){
        // Both actors stay in view while the player circles the guardian.
        const angle=Math.atan2(rival.x-state.x,rival.z-state.z)-.54;
        const separation=Math.hypot(rival.x-state.x,rival.z-state.z);
        const distance=T.MathUtils.clamp(cameraDistance*.83+separation*.26,5.6,12);
        destination.set(aim.x-Math.sin(angle)*distance,3.68+.16*separation,aim.z-Math.cos(angle)*distance);
      }
      camera.position.lerp(destination,dt>=1?1:1-Math.exp(-10*dt));
      cameraOffset.copy(camera.position).sub(aim);
      const distance=cameraOffset.length();
      if(distance>.01){
        scene.updateMatrixWorld();cameraRay.set(aim,cameraOffset.divideScalar(distance));
        let clear=distance;
        for(const solid of world.cameraObstacles){
          if(!solid.visible)continue;
          if(!solid.geometry.boundingBox)solid.geometry.computeBoundingBox();
          cameraBox.copy(solid.geometry.boundingBox).applyMatrix4(solid.matrixWorld).expandByScalar(.45);
          if(cameraRay.ray.intersectBox(cameraBox,cameraHit))clear=Math.min(clear,Math.max(.4,cameraHit.distanceTo(aim)-.22));
        }
        camera.position.copy(aim).addScaledVector(cameraOffset,clear);
      }
    }
    camera.lookAt(aim);camera.updateMatrixWorld();
    if(eye){hands.root.position.copy(camera.position);hands.root.quaternion.copy(camera.quaternion);}
  }
  function aimMark(event){
    const rect=canvas.getBoundingClientRect(),uv=[2*(event.clientX-rect.left)/rect.width-1,1-2*(event.clientY-rect.top)/rect.height];
    const frame={...basis(camera.position.toArray(),aim.toArray()),aspect:rect.width/rect.height,ortho:camera===orthographic,
      halfHeight:orthographic.top,tangent:Math.tan(perspective.fov*Math.PI/360),near:camera.near,far:camera.far};
    const ray=rayAt(frame,uv);raycaster.set(new T.Vector3(...ray.origin),new T.Vector3(...ray.direction));
    const hit=raycaster.intersectObjects(world.marks,false)[0];
    if(hit){const correct=align(state,hit.object.userData.mark);tone(correct?660:196,.2);if(state.calibrated){engageMouse();checkpoint();announce('第十道光困在镇灵兽的石甲里。到怀士堂前解开它。',5);}else if(!correct)announce('留意次序与投影方式，再观察一次。');}
  }
  function inkPoint(x,y){
    if(drawing.points.length>=2048)return;
    drawing.points.push([x,y]);pen.lineTo(x,y);pen.stroke();
  }
  // Pointer lock supplies relative movement even past a display edge.
  document.addEventListener('mousemove',event=>{
    if(!tracking())return;
    const locked=document.pointerLockElement===canvas;
    if(!locked&&event.target!==canvas)return;
    const dx=event.movementX,dy=event.movementY;
    if(drawing){
      if(locked){const [x,y]=drawing.points.at(-1);inkPoint(x+dx,y+dy);}
      return;
    }
    yaw-=dx*.0028;eyePitch=T.MathUtils.clamp(eyePitch+dy*.0028,-1.32,1.32);
    lookX+=dx*.031;lookY+=dy*.031;
  });
  canvas.addEventListener('pointerdown',event=>{
    if(!started||paused)return;
    if(state.observing){if(event.button===0)aimMark(event);return;}
    const locked=document.pointerLockElement===canvas;
    if(firstPerson&&event.pointerType==='mouse'&&!photo&&!locked&&freeCursor&&event.button===2){
      freeCursor=false;engageMouse();return;
    }
    if(!photo&&!state.ritual&&!state.collected.length&&event.button===0&&event.isPrimary){
      const x=locked?innerWidth/2:event.clientX,y=locked?innerHeight/2:event.clientY;
      drawing={id:event.pointerId,points:[[x,y]]};if(!locked)canvas.setPointerCapture(event.pointerId);
      trail.hidden=false;trail.width=innerWidth;trail.height=innerHeight;
      pen.strokeStyle='#98ffff';pen.lineWidth=4;pen.shadowBlur=14;pen.shadowColor='#00faff';pen.lineJoin='round';
      pen.beginPath();pen.moveTo(x,y);return;
    }
    if(tracking()&&event.pointerType==='mouse'){
      if(event.button===0&&state.fight)pending.light=true;
      if(!locked)engageMouse();
      return;
    }
    pointer={id:event.pointerId,x:event.clientX,y:event.clientY,yaw,pitch:firstPerson?eyePitch:pitch,moved:false,button:event.button};canvas.setPointerCapture(event.pointerId);
  });
  canvas.addEventListener('pointermove',event=>{
    if(drawing?.id===event.pointerId){
      if(document.pointerLockElement!==canvas)inkPoint(event.clientX,event.clientY);
      return;
    }
    if(!pointer||pointer.id!==event.pointerId)return;
    if(state.fight&&!firstPerson)state.fight.locked=false;
    const dx=event.clientX-pointer.x,dy=event.clientY-pointer.y;pointer.moved ||= Math.hypot(dx,dy)>5;
    if(pointer.moved){yaw=pointer.yaw-dx*.006;if(firstPerson)eyePitch=T.MathUtils.clamp(pointer.pitch+dy*.005,-1.32,1.32);
      else pitch=T.MathUtils.clamp(pointer.pitch+dy*.005,-.08,1.1);}
  });
  canvas.addEventListener('pointerup',event=>{
    if(drawing?.id===event.pointerId){
      if(document.pointerLockElement!==canvas)drawing.points.push([event.clientX,event.clientY]);
      if(!paused&&!state.ritual)readGesture(drawing.points);
      endStroke();return;
    }
    if(pointer?.id===event.pointerId&&!pointer.moved&&pointer.button===0&&state.fight)pending.light=true;});
  canvas.addEventListener('lostpointercapture',()=>{pointer=null;endStroke();});canvas.addEventListener('contextmenu',event=>event.preventDefault());
  canvas.addEventListener('wheel',event=>{if(started&&!paused&&!firstPerson){event.preventDefault();cameraDistance=T.MathUtils.clamp(cameraDistance*Math.exp(event.deltaY*.001),4.7,11);}}, {passive:false});
  function direction(){
    let a=Number(keys.has('a'))-Number(keys.has('d')),w=Number(keys.has('w'))-Number(keys.has('s'));
    const n=Math.max(1,Math.hypot(a,w));a/=n;w/=n;
    return {x:Math.sin(yaw)*w+Math.cos(yaw)*a,z:Math.cos(yaw)*w-Math.sin(yaw)*a};
  }
  function quest(){
    const c=chapter(state);
    if(c===1&&(!state.collected.length||state.sky.started)){
      const r=state.sky;
      return '天隙 '+r.wave+'/3  ·  '+r.broken+'/6   '+(r.started?(r.window-r.age).toFixed(1)+' 秒':'')+'\n'+r.hint;
    }
    if(c===1){const next=pages.find(p=>!state.collected.includes(p.id));return next?`寻回「${next.title}」 · ${next.ink?'画境':'现实'}\n沿小地图的金色标记寻找发光册页。`:'三页已齐。回到院门铜印，依序续卷。';}
    if(c===2&&state.sky.clear){
      if(state.flight)return '正在沿手绘曲线飞越两界回廊';
      if(state.z<13)return '向前穿过院门，在金色起飞带按 B 画云路。';
      if(state.z<=15)return '按 B 绘出云路，展翼飞越三道院墙。';
      return '回门口按 B 飞越，或切换两界，用 J 引雷点亮两盏灯。';
    }
    if(c===2)return state.lamps.includes('ink-lamp')?'寻找东侧现实灯。留意两界中不同的石墙。':'在画境点亮西侧灯盏，再去现实寻找另一盏。';
    if(c===3)return state.observing?`观测「${marks[state.alignment]?.title||'人'}」 · ${state.projection==='perspective'?'透视':'正交'}\n点击场景字环。P 切换投影，Esc 离开观测。`:'前往视界观测台，辨明天、地、人。';
    if(c===4)return state.fight?'观察预警，闪避或展开结界。第一阶段用木，第二阶段用火。':'穿过最后一道院门，进入红棉试炼。';
    return '画卷已续。穿过尽头的光环，完成归卷。';
  }
  function drawMap(){
    const x=v=>90-v*8,y=v=>90-(v-state.z)*5.5;
    ctx.clearRect(0,0,180,180);ctx.fillStyle='#15383d';ctx.fillRect(0,0,180,180);
    ctx.strokeStyle='#749487';ctx.lineWidth=2;ctx.strokeRect(18,y(state.z+15),144,165);
    ctx.fillStyle='#c8b88a';ctx.fillRect(77,0,26,180);
    ctx.fillStyle='#615f51';obstacles.filter(b=>b.ink===state.ink).forEach(b=>ctx.fillRect(x(b.x1),y(b.z1),8*(b.x1-b.x0),Math.max(4,(b.z1-b.z0)*5.5)));
    const targets=chapter(state)===1&&!state.collected.length?[]:chapter(state)===1?pages.filter(p=>!state.collected.includes(p.id)):chapter(state)===2?lanterns.filter(p=>!state.lamps.includes(p.id)):[{x:0,z:chapter(state)===3?44:chapter(state)===4?62:78}];
    for(const p of targets){if(Math.abs(p.z-state.z)>15)continue;ctx.beginPath();ctx.arc(x(p.x),y(p.z),4,0,Math.PI*2);ctx.fillStyle='ink'in p&&p.ink!==state.ink?'#7596a4':'#ffdb8a';ctx.fill();}
    ctx.save();ctx.translate(x(state.x),90);ctx.rotate(yaw);ctx.beginPath();ctx.moveTo(0,-7);ctx.lineTo(5,5);ctx.lineTo(-5,5);ctx.closePath();ctx.fillStyle='#ffefe0';ctx.fill();ctx.restore();
    ctx.fillStyle='#b4d9cb';ctx.font='12px sans-serif';ctx.textAlign='center';ctx.fillText('前',90,17);
  }
  function ui(now){
    const c=chapter(state),f=state.fight,active=Boolean(f&&!f.finished),p=nearby(state);
    app.dataset.state=!started?'menu':paused?'paused':state.won?'complete':state.observing?'observing':f?.hp<=0?'defeated':active?'combat':'exploring';
    app.dataset.chapter=c;app.dataset.x=state.x.toFixed(3);app.dataset.z=state.z.toFixed(3);
    get('journey-hud').hidden=!started;get('journey-intro').hidden=started;
    get('chapter-count').textContent=`第 ${c} / 5 章`;get('chapter-name').textContent=titles[c-1];get('quest').textContent=quest();
    get('realm').textContent=state.ink?'水墨画境':'现实庭院';get('journey-time').textContent=`${Math.floor(state.elapsed/60)}:${String(Math.floor(state.elapsed%60)).padStart(2,'0')} · 藏品 ${state.relics.length}/3`;
    get('journal-count').textContent=state.collected.length;get('realm-button').textContent=state.ink?'R 还真':'R 入画';get('realm-button').hidden=active||state.observing;
    get('culture-count').textContent=unlockedCulture(state).length;get('location-name').textContent=['东校园 · 计算机学院','云水 · 两界回廊','观象 · 天地人和','红棉 · 镇灵试炼','归卷 · 山河新章'][c-1];
    get('view-mode').hidden=state.observing;
    get('view-mode').textContent=firstPerson?'I 第三人称':'I 第一人称';
    get('projection-button').hidden=!state.observing;get('projection-button').textContent=state.projection==='perspective'?'P 切为正交':'P 切为透视';
    get('interact').hidden=!p||state.observing;get('interact').textContent=p?`E ${p.type==='lamp'?'点亮':p.type==='ritual'?'续卷':p.type==='observatory'?'开始观测':'查看'}`:'E 查看';
    get('near-label').textContent=p&&!state.observing?p.title:'';get('notice').hidden=now>noticeUntil;
    get('recognition').hidden=state.ritual||state.collected.length>0;
    get('sigil-hint').textContent='左键画 '+(['Z   /   引雷','V   /   展翼','○   /   补日'][state.sky.wave-1]||'')+'   ·   金乌 '+Math.min(9,3*(state.sky.wave-1))+'/9';
    get('super-actions').hidden=state.observing||!!state.flight||state.bossDefeated;
    get('surge').textContent=(f?.surgeCooldown||state.dashCooldown)>0?'K '+(f?.surgeCooldown||state.dashCooldown).toFixed(1)+'s':'K 逐电';
    get('dragon').textContent=active&&f.spirit<100?'L '+Math.floor(f.spirit)+'%':'L 应龙';
    get('dragon').classList.toggle('gold',active?f.spirit>=100:!state.ritual&&state.sky.wave===3);
    get('sketch').hidden=c!==2||state.z<13||state.z>15||!!state.flight;
    get('graph').hidden=!graph;
    if(graph)get('graph').textContent='中山大学计算机学院 · 图形学实验\n'+
      '采样 '+(state.samples||0)+' 点   云路 '+(state.path?512:0)+' 三角形\n'+
      '帧绘制 '+renderer.info.render.triangles.toLocaleString()+' 三角形\n'+
      'H '+(pencil?'轮廓 + 明暗 + 排线':'彩铅着色')+'   C 研究图志\n高成英等 · SketchyCOCO / PencilArt';
    get('boss-status').hidden=!active;get('hero-status').hidden=!active;get('combat-actions').hidden=!active;
    if(f){
      get('hp').value=f.hp;get('energy').value=f.energy;get('ink').value=f.ink;get('affinity').textContent=elementNames[f.affinity]+'　1–5 切换';
      get('boss-health').style.width=100*f.health/360+'%';get('boss-phase').textContent='连击 ×'+f.combo+'　'+(f.second?'生灵 · 火系反击':'镇山 · 木系破甲')+`　${Math.ceil(f.health)} / 360`;
      get('combat-warning').hidden=!active||!['Warn','Transform'].includes(f.state);
      get('combat-warning').textContent=f.state==='Warn'&&f.warning-f.clock<=.34&&f.surgeCooldown<=0?'此刻按 K 反击 · 龙气充满':f.state==='Transform'?'石甲碎裂 · 生灵苏醒':`${f.second?'藤蔓将落在预警位置':'地震即将释放'} · ${(Math.max(0,f.warning-f.clock)).toFixed(1)}s`;
    }else get('combat-warning').hidden=true;
    get('super-actions').firstElementChild.textContent=active?'J 连击':'J 引雷';
    get('bottom-tip').textContent=firstPerson&&!state.observing?(freeCursor?'右键恢复转头　Alt 切换光标　I 第三人称':'移动鼠标转头　Alt 光标　N 起伏　I 视角　'+(active?'J 连击　K 反击　L 应龙　F 蓄力':'WASD 移动　Shift 疾行　E 交互　R 入画')):active?'J 连击　K 突进 / 反击　L 应龙　Q 锁定　F 蓄力　空格 闪避　Z 飞剑　X 结界　1–5 元素':'WASD 移动　右拖环视　Shift 疾行　E 交互　R 入画　G 实验　H 彩铅　C 图志';
    app.classList.toggle('hurt',now<hurtUntil);drawMap();
    if(c!==lastChapter){lastChapter=c;checkpoint();tone(587,.6);}
  }
  function frame(now){
    const dt=Math.min(.12,Math.max(0,(now-previous)/1000));previous=now;walking=false;
    if(started&&!paused&&!photo&&!state.won){
      updateWorld(state,dt);const d=direction();walking=Math.hypot(d.x,d.z)>.05;
      if(walking)facing=Math.atan2(d.x,d.z);
      if(state.fight&&!state.fight.finished){
        const f=state.fight;accumulator+=dt;
        while(accumulator>=STEP&&!f.finished){
          f.tick({direction:d,light:keys.has('j')||pending.light,charge:keys.has('f'),dodge:pending.dodge,surge:pending.surge,dragon:pending.dragon,sword:pending.sword,shield:pending.shield});
          Object.keys(pending).forEach(k=>delete pending[k]);accumulator-=STEP;
        }
        state.x=f.player.x;state.z=ARENA_Z+f.player.z;
        if(f.hp<lastHP){hurtUntil=now+350;tone(150,.18);}lastHP=f.hp;
        if(finishFight(state)){yaw=eyePitch=0;checkpoint();announce('万象归元。前往尽头的光环，带画卷离园。',6);tone(784,1);}
        else if(f.hp<=0&&!deathShown){deathShown=true;modal('再执山河笔','试炼会保留此前的解谜进度。观察红圈与预警，第一阶段用木破甲，第二阶段切火反击。',[
          ['重返试炼',()=>{retry(state);lastHP=100;deathShown=false;resetCamera();closeDialog();checkpoint();}],
        ],'红棉试炼');}
      }else if(state.flight){
        advanceFlight(state,dt);
        if(!state.flight){checkpoint();announce('光路接通，但倒影里有两个太阳。到观测台按 E 校准投影。');}
      }else {
        const input=new Set(keys);
        if(pending.surge)input.add('k');if(pending.dragon)input.add('l');if(pending.light)input.add('j');
        pending.light=pending.surge=pending.dragon=false;
        if(casting!==state.sky.wave)casting=0;
        if(casting)input.add(casting===3?'l':state.sky.gold?'k':'j');
        const event=awaken(state,Math.min(dt,.1),input,moveJourney,walking?d:{x:Math.sin(yaw),z:Math.cos(yaw)});
        if(event==='thunder'){tone(330+state.sky.last*65,.2);noticeUntil=0;}
        if(event==='dragon'){yaw=eyePitch=0;tone(110,1.2);tone(660,1);announce('九只金乌回到了树上。第十道光落在康乐园。穿门后，在金线上按 B。');checkpoint();}
        if(event==='dash')tone(260,.2);
        if(event?.endsWith('lamp')){tone(770,.4);announce('雷光入灯 · '+state.lamps.length+'/2');}
        moveJourney(state,d.x*(keys.has('shift')?6:4.2)*dt,d.z*(keys.has('shift')?6:4.2)*dt);
      }
      if(state.fight&&!seenCombat){eyePitch=0;seenCombat=true;lastHP=100;yaw=firstPerson?0:-.3;modal('红棉试炼','石甲下传来心跳。你在东校园画出的第十个太阳，正烧灼守护康园的木棉。破甲，让光回到树上。\n\nK 突进，预警结束前按 K 可反击并充满龙气。L 召应龙。\n\n按住 J 挥笔，F 蓄力重击，空格闪避。Z 飞剑，X 结界。\n第一阶段默认木系，破甲后反击；半血转为生灵，按 4 切火。\n预警圈会提示攻击落点，结界可挡伤害，闪避需要体力。', [['执笔应战',closeDialog]],'第四章');}
      if(state.won&&!ended){ended=true;checkpoint();tone(880,1.5);modal('万象归元',`镇灵兽低下头，吐出一颗木棉种子。回到东校园，你发现昨夜的笔迹还在屏幕上，窗外第一朵木棉已经开了。\n\n行旅用时 ${Math.floor(state.elapsed/60)} 分 ${Math.floor(state.elapsed%60)} 秒\n最高连击 ${state.fight?.bestCombo||0}　手札 ${state.collected.length}/3　藏品 ${state.relics.length}/3\n重返检查点 ${state.losses} 次　机关尝试失误 ${state.mistakes} 次\n\n传统由记忆走向创造，归卷之后，仍有新的篇章。`,[
        ['再游康园',()=>{dialog.close();begin(false);}],['留步赏景',()=>{dialog.close();paused=false;}],
      ],'第五章 · 康园归卷');}
      if(now-lastSave>4000){checkpoint();lastSave=now;}
    }
    updateCamera(started?dt:1);world.update(state,dt,now/1000,walking,facing,camera.position,camera);
    sun.position.set(state.x-16,26,state.z-8);sun.target.position.set(state.x,0,state.z);
    if(now-shadowTime>90){renderer.shadowMap.needsUpdate=true;shadowTime=now;}
    ui(now);renderer.info.reset();pipeline.render(camera,blend(state),now/1000,inkCenter,pencil);
    if(captureRequested){captureRequested=false;canvas.toBlob(blob=>{if(!blob)return;const url=URL.createObjectURL(blob),a=document.createElement('a');a.href=url;a.download='山河入墨-康园留影.png';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);});}
    requestAnimationFrame(frame);
  }
  // Read-only instrumentation, used by browser verification without bypassing controls.
  window.journey={snapshot:()=>({casting,sky:{...state.sky},pencil,graph,height:state.height||0,flight:!!state.flight,samples:state.samples||0,x:state.x,z:state.z,yaw,ink:state.ink,transition:state.transition?{...state.transition}:null,chapter:chapter(state),collected:[...state.collected],lamps:[...state.lamps],ritual:state.ritual,
    calibrated:state.calibrated,observing:state.observing,alignment:state.alignment,projection:state.projection,won:state.won,elapsed:state.elapsed,losses:state.losses,
    fight:state.fight?{spirit:state.fight.spirit,combo:state.fight.combo,ascent:state.fight.ascent,descent:state.fight.descent,player:{...state.fight.player},boss:{...state.fight.boss},state:state.fight.state,clock:state.fight.clock,warning:state.fight.warning,
      health:state.fight.health,hp:state.fight.hp,ward:state.fight.ward,ink:state.fight.ink,energy:state.fight.energy,second:state.fight.second,affinity:state.fight.affinity}:null}),
    targets:()=>marks.map(p=>{const v=new T.Vector3(p.x,p.y,p.z).project(camera);return{id:p.id,x:(v.x+1)*app.clientWidth/2,y:(1-v.y)*app.clientHeight/2};}),
    art:()=>({shards:world.impact.active,models:world.inspect(),renderer:renderer.info.render,programs:renderer.info.programs.length,quality,camera:camera.position.toArray(),heroVisible:world.hero.root.visible,hands:hands.root.visible,magic:hands.root.visible&&hands.seal.visible,locked:document.pointerLockElement===canvas,eyePitch,bob,forward:camera.getWorldDirection(new T.Vector3()).toArray(),fov:camera.fov})};
  window.addEventListener('resize',resize);resize();updateCamera(1);get('begin').disabled=false;get('journey-loading').textContent='';
  const saved=restore(storage.get());get('continue').hidden=!saved||saved.won;if(saved&&!saved.won)get('begin').textContent='重新启程';app.dataset.ready='true';requestAnimationFrame(frame);
}
try{boot();}catch(error){get('journey-loading').textContent='画卷载入遇到问题，请刷新或换用支持 WebGL 2 的浏览器。';console.error(error);}
