import { SkyRift } from './sky-rift.mjs';
import { Encounter } from './combat-adapter.mjs';

export const VERSION = 1;
export const ARENA_Z = 66;
export const pages = [
  { id:'learn', title:'博学', x:-6.5, z:-4, ink:false, text:'中山大学十字校训取自《礼记·中庸》。由学习进入追问，由思考走向辨明，再以行动验证所得。\n\n从怀士堂的双塔、砖柱与琉璃瓦看起，留意中西建筑语言怎样在同一座礼堂中相遇。按 C 打开「康园山海图志」，阅读建筑与文化的来源。\n\n学、思、行，是这段旅程的三个路标。' },
  { id:'think', title:'慎思', x:6.5, z:2, ink:true, text:'现实中的一砖一瓦，在画境中化作浓淡与留白。仰望云端，长翼应龙与白首赤喙的文鳐正穿过山海。\n\n古籍记录、后世注释与今天的创作各有来处。理解一种文化，需要辨明它们怎样相连。图志将分别记录经文依据与游戏演绎。\n\n两界保留着不同线索。按 R 往返观察，继续寻找散落的篇章。' },
  { id:'act', title:'笃行', x:-6.5, z:8, ink:false, text:'传统在今日的行动中继续生长。用数字技术保存建筑形貌，以三维空间表达古籍想象，再用亲自完成的探索理解它们。\n\nAI 时代的创作，也从细读、核对和判断开始。文化自信落在对自身文脉的理解，以及从理解走向创造的能力中。\n\n先学、再思、后行。回到院门前的铜印，续上散落的篇章。' },
];
export const lanterns = [
  { id:'ink-lamp', title:'画境灯', x:-6.5, z:22, ink:true },
  { id:'day-lamp', title:'现实灯', x:6.5, z:30, ink:false },
];
export const relics = [
  { id:'kapok', title:'木棉花签', x:7, z:9, text:'花木承载校园记忆。红棉的花冠、古树的藤蔓与守门石兽，共同成为原创镇灵兽的造型线索。\n\n图志已收入「红棉 · 守护与新生」。这位守护者的故事，等待你在试炼中续写。' },
  { id:'tile', title:'岭南青瓦', x:7, z:16, text:'红砖、绿瓦、柱廊与庭院，构成康乐园建筑的鲜明印象。屋顶的曲线、瓦垄与檐口，也让近看和远望呈现不同层次。\n\n你拾回一片青瓦。图志已收入「园林 · 廊与庭」，可查看校园建筑的参考来源。' },
  { id:'brush', title:'山河笔札', x:-7, z:43, text:'一条曲线可以生成屋顶，一组坐标可以让古籍异兽进入三维空间。数字技术使文化拥有新的表达媒介。\n\n山河笔札记下创作的约定：细读来源，保留判断，以行动续写。图志已收入「AI 时代 · 续写文脉」。' },
];
export const marks = [
  { id:'sky', title:'天', x:-3, y:2.6, z:49, projection:'perspective' },
  { id:'earth', title:'地', x:3, y:.9, z:48, projection:'orthographic' },
  { id:'human', title:'人', x:0, y:1.7, z:51, projection:'perspective' },
];
export const obstacles = [
  { x0:-9, x1:2.7, z0:18, z1:18.8, ink:false },
  { x0:-2.7, x1:9, z0:25, z1:25.8, ink:true },
  { x0:-9, x1:2.7, z0:32, z1:32.8, ink:false },
];
const near = (a,b,r=2) => Math.hypot(a.x-b.x,a.z-b.z)<=r;
const inside = (x,z,b,pad=.35) => x>b.x0-pad&&x<b.x1+pad&&z>b.z0-pad&&z<b.z1+pad;
const finite = Number.isFinite;
export function newJourney() {
  return { sky:new SkyRift(),dash:0,dashCooldown:0,version:VERSION, x:0,z:-8,ink:false,transition:null, collected:[],relics:[],lamps:[],
    ritual:false,calibrated:false,alignment:0,projection:'perspective',observing:false,
    bossDefeated:false,fight:null,won:false,elapsed:0,losses:0,mistakes:0,checkpoint:0 };
}
export function chapter(s) { return !s.ritual?1:s.lamps.length<2?2:!s.calibrated?3:!s.bossDefeated?4:5; }
export function gates(s) { return [s.ritual,s.lamps.length===2,s.calibrated]; }
export function canOccupy(s,x,z,ink=s.ink) {
  if(!finite(x)||!finite(z)||Math.abs(x)>8.7||z< -10||z>81.5) return false;
  const open=gates(s);
  for(let i=0;i<3;i++) {
    const gz=[12,38,54][i];
    if(Math.abs(z-gz)<.6&&(!open[i]||Math.abs(x)>1.8)) return false;
  }
  return !obstacles.some(b=>b.ink===ink&&inside(x,z,b));
}
export function moveJourney(s,dx,dz) {
  if(s.won||s.flight||s.transition||s.observing||s.fight&&!s.fight.finished||!finite(dx)||!finite(dz)) return;
  const length=Math.hypot(dx,dz), scale=length>30?30/length:1;
  const count=Math.max(1,Math.ceil(Math.min(length,30)/.12));
  for(let i=0;i<count;i++) {
    if(canOccupy(s,s.x+dx*scale/count,s.z)) s.x+=dx*scale/count;
    if(canOccupy(s,s.x,s.z+dz*scale/count)) s.z+=dz*scale/count;
  }
  if(s.calibrated&&!s.bossDefeated&&s.z>=57&&!s.fight) {
    s.fight=new Encounter();s.x=s.fight.player.x;s.z=ARENA_Z+s.fight.player.z;
  }
  if(s.bossDefeated&&s.z>=78&&Math.abs(s.x)<2) s.won=true;
}
export function changeWorld(s) {
  if(s.won||s.flight||s.transition||s.fight&&!s.fight.finished||s.observing||!canOccupy(s,s.x,s.z,!s.ink)) return false;
  s.transition={target:!s.ink,progress:0};return true;
}
export function updateWorld(s,dt) {
  if(!finite(dt)||dt<=0||s.won) return;
  s.dash=Math.max(0,s.dash-dt);s.dashCooldown=Math.max(0,s.dashCooldown-dt);
  s.elapsed+=Math.min(dt,.1);
  if(s.transition) {
    s.transition.progress=Math.min(1,s.transition.progress+dt/.75);
    if(s.transition.progress>=.5) s.ink=s.transition.target;
    if(s.transition.progress>=1) s.transition=null;
  }
}
export const blend = s => s.transition?(s.transition.target?s.transition.progress:1-s.transition.progress):Number(s.ink);
export function nearby(s) {
  if(s.won||s.flight||s.transition||s.fight&&!s.fight.finished) return null;
  const entries=[...pages.filter(p=>!s.collected.includes(p.id)&&p.ink===s.ink).map(p=>({...p,type:'page'})),
    ...relics.filter(p=>!s.relics.includes(p.id)).map(p=>({...p,type:'relic'})),
    ...lanterns.filter(p=>!s.lamps.includes(p.id)&&p.ink===s.ink).map(p=>({...p,type:'lamp'}))];
  if(!s.ritual && s.collected.length===3) entries.push({id:'ritual',title:'归卷铜印',type:'ritual',x:0,z:9.4});
  if(s.ritual&&s.lamps.length===2&&!s.calibrated) entries.push({id:'observatory',title:'视界观测台',type:'observatory',x:0,z:44});
  return entries.filter(p=>near(s,p)).sort((a,b)=>Math.hypot(a.x-s.x,a.z-s.z)-Math.hypot(b.x-s.x,b.z-s.z))[0]||null;
}
export function interact(s) {
  const p=nearby(s);if(!p) return null;
  if(p.type==='page') s.collected.push(p.id);
  if(p.type==='relic') s.relics.push(p.id);
  if(p.type==='lamp') {s.lamps.push(p.id);if(s.lamps.length===2)s.checkpoint=2;}
  if(p.type==='observatory') {s.observing=true;s.alignment=0;s.projection='perspective';}
  return p;
}
export function sealOrder(s,order) {
  if(!near(s,{x:0,z:9.4})||s.ritual||s.collected.length<3) return false;
  if(order.join(',')!=='learn,think,act') {s.mistakes++;return false;}
  s.ritual=true;s.checkpoint=1;return true;
}
export function align(s,id) {
  if(!s.observing||s.calibrated) return false;
  const target=marks[s.alignment];
  if(id!==target.id||s.projection!==target.projection) {s.mistakes++;return false;}
  s.alignment++;
  if(s.alignment===3) {s.calibrated=true;s.observing=false;s.checkpoint=3;}
  return true;
}
export function finishFight(s) {
  if(!s.fight||s.fight.health>0||s.fight.victories!==1) return false;
  s.bossDefeated=true;s.checkpoint=4;return true;
}
export function retry(s) {
  if(!s.ritual)s.sky=new SkyRift();
  s.flight=null;s.height=0;s.path=null;s.dash=s.dashCooldown=0;
  s.losses++;s.fight=null;s.transition=null;s.observing=false;s.ink=false;
  [s.x,s.z]=[[0,-8],[0,10],[0,36],[0,51],[0,75]][s.checkpoint];
}
export function save(s) {
  const {collected,relics,lamps,ritual,calibrated,bossDefeated,elapsed,losses,mistakes,won}=s;
  return JSON.stringify({version:VERSION,awakened:s.sky.clear,collected,relics,lamps,ritual,calibrated,bossDefeated,elapsed,losses,mistakes,won});
}
export function restore(text) {
  try {
    const d=JSON.parse(text);if(!d||d.version!==VERSION) return null;
    const s=newJourney();
    for(const [key,values] of [['collected',pages],['relics',relics],['lamps',lanterns]]) {
      if(!Array.isArray(d[key])) return null;
      s[key]=[...new Set(d[key].filter(id=>values.some(p=>p.id===id)))];
    }
    if(d.awakened===true && d.ritual===true)s.sky.wave=4;
    s.ritual=d.ritual===true&&(s.collected.length===3||s.sky.clear);
    if(!s.ritual)s.lamps=[];
    s.calibrated=d.calibrated===true&&s.lamps.length===2;
    s.bossDefeated=d.bossDefeated===true&&s.calibrated;
    s.won=d.won===true&&s.bossDefeated;
    for(const key of ['elapsed','losses','mistakes']) s[key]=finite(d[key])?Math.max(0,Math.min(d[key],1e6)):0;
    s.checkpoint=s.bossDefeated?4:s.calibrated?3:s.lamps.length===2?2:s.ritual?1:0;
    [s.x,s.z]=[[0,-8],[0,10],[0,36],[0,51],[0,75]][s.checkpoint];
    return s;
  } catch { return null; }
}
