import './atelier.css';
import * as T from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { makeMaterials } from './art/materials.mjs';
import { stats } from './art/geometry.mjs';
import {school} from './art/east-campus.mjs';
import { buildHuaishi, buildBanyan, buildPavilion } from './art/campus.mjs';
import { buildYinglong, buildWenyao, buildScholar, buildGuardian } from './art/creatures.mjs';

const get=id=>document.getElementById(id),materials=makeMaterials(),models=[
  {id:'huaishi',title:'怀士堂',category:'康园 · 建筑',description:'红砖绿瓦、双塔柱廊与中西合璧的立面。\n曲面屋顶、瓦垄、拱窗、石栏分别生成。\n按游戏空间调整比例的原创建筑演绎。',create:()=>buildHuaishi(materials)},
  {id:'yinglong',title:'应龙',category:'山海 · 异兽',description:'连续曲面躯干、青玉鳞甲与金色翼骨。\n分枝双角、长须、爪与翼分别塑造。\n依据《山海经》及注释线索原创设计。',create:()=>buildYinglong(materials)},
  {id:'wenyao',front:1,title:'文鳐',category:'山海 · 飞羽',description:'鱼身鸟翼，苍文、白首与赤喙。\n层叠羽片和流线躯体进入同一造型。\n依据《山海经·西山经》原创设计。',create:()=>buildWenyao(materials)},
  {id:'banyan',title:'榕树',category:'岭南 · 园林',description:'曲线枝干、板根、气根与分层叶簇。\n叶面使用原创程序化透明纹理。\n相同种子可重复生成相同树形。',create:()=>buildBanyan(materials)},
  {id:'pavilion',title:'八角亭',category:'康园 · 庭院',description:'八角台基、朱柱与曲面攒尖顶。\n以岭南园林和校园建筑为设计线索。\n本作为幻想庭院制作的原创亭子。',create:()=>buildPavilion(materials)},
  {id:'scholar',front:1,title:'应龙守印人',category:'康园 · 行旅',description:'剑眉、束发、金冠与玉羽。\n重叠翼羽、肩甲和日轮分层建模。\n切换人物近景，拖动查看侧颜。',create:()=>buildScholar(materials).root},
  {id:'cse',title:'计算机学院',category:'中山大学 · 广州东校园',description:'红砖塔楼、竖向窗带与挑廊。\n依据东校园历史照片进行科幻演绎。',create:()=>school(materials)},
  {id:'guardian',front:1,title:'红棉镇灵兽',category:'原创 · 守护',description:'石甲、花冠、分枝角与藤尾。\n红棉和传统镇守石兽组成原创角色。\n外观接入既有两阶段战斗状态。',create:()=>buildGuardian(materials).root},
];
const renderer=new T.WebGLRenderer({canvas:get('model-view'),antialias:true});renderer.setPixelRatio(Math.min(devicePixelRatio,1.5));renderer.toneMapping=T.ACESFilmicToneMapping;renderer.toneMappingExposure=.96;renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFShadowMap;
const scene=new T.Scene();scene.background=new T.Color(0x172b30);scene.fog=new T.Fog(0x172b30,70,190);
const pmrem=new T.PMREMGenerator(renderer),room=new RoomEnvironment(),environment=pmrem.fromScene(room,.04);scene.environment=environment.texture;scene.environmentIntensity=.9;room.dispose();pmrem.dispose();
const sun=new T.DirectionalLight(0xffd6a1,3.2);sun.position.set(-12,22,-9);sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);Object.assign(sun.shadow.camera,{left:-22,right:22,top:22,bottom:-22,near:.1,far:90});sun.shadow.normalBias=.03;
const rim=new T.DirectionalLight(0x80bbc2,2);rim.position.set(8,13,8);scene.add(sun,sun.target,rim,new T.HemisphereLight(0xcadbc5,0x273c3e,1.3));
const ground=new T.Mesh(new T.CircleGeometry(90,100),new T.MeshStandardMaterial({color:0x26383a,roughness:.82,metalness:.14}));ground.rotation.x=-Math.PI/2;ground.receiveShadow=true;ground.position.y=-.02;scene.add(ground);
const camera=new T.PerspectiveCamera(43,1,.01,300),controls=new OrbitControls(camera,renderer.domElement);controls.enableDamping=true;controls.dampingFactor=.08;controls.maxPolarAngle=Math.PI*.51;
const params=new URLSearchParams(location.search);
let closeUp=params.get('view')==='portrait';
let current=null,selected=null,wireframe=false,info=null,lastExport=null;
function frameObject(){
  const show=selected.id==='scholar'&&closeUp;
  get('portrait').hidden=selected.id!=='scholar';
  get('portrait').textContent=show?'全身造型':'人物近景';
  ground.visible=!show;
  scene.environmentIntensity=show ? .53 : .9;
  sun.position.set(...(show?[-16,14,14]:[-12,22,-9]));
  rim.position.set(...(show?[7,9,-8]:[8,13,8]));
  renderer.toneMappingExposure=show ? .77 : .96;
  camera.fov=show?31:43;
  camera.updateProjectionMatrix();
  if(show){
    const angle=Number(params.get('angle')||24)*Math.PI/180;
    const distance=1.28*Math.max(1,.84/camera.aspect);
    controls.target.set(0,1.779,.022);
    camera.position.copy(controls.target).add(new T.Vector3(Math.sin(angle)*distance,.02,Math.cos(angle)*distance));
    controls.minDistance=.42;controls.maxDistance=10;controls.update();return;
  }
  const box=new T.Box3().setFromObject(current),size=box.getSize(new T.Vector3()),center=box.getCenter(new T.Vector3());
  const radius=Math.max(size.x,size.y,size.z)*.5,aspect=camera.aspect;
  const distance=radius/Math.tan(camera.fov*Math.PI/360)*Math.max(1,1/aspect)*1.2;
  controls.target.copy(center);camera.position.copy(center).add(new T.Vector3(radius*(selected.id==='cse'?1.68:.8),radius*.42,(selected.front||-1)*distance));controls.minDistance=radius*.3;controls.maxDistance=radius*8;
  controls.update();
}
function select(model){
  if(current)scene.remove(current);selected=model;current=model.object??=model.create();scene.add(current);wireframe=false;get('wireframe').textContent='查看网格';
  current.traverse(o=>{if(o.isMesh)o.material.wireframe=false;});
  info=stats(current);get('model-title').textContent=model.title;get('model-category').textContent=model.category;get('model-description').textContent=model.description;
  get('model-stats').textContent=`${info.triangles.toLocaleString()} 三角面 · ${info.vertices.toLocaleString()} 顶点\n米制 · Y 轴向上 · UV 与法线`;
  get('model-list').querySelectorAll('button').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.id===model.id)));frameObject();
}
for(const model of models){const button=document.createElement('button');button.textContent=model.title;button.dataset.id=model.id;button.addEventListener('click',()=>select(model));get('model-list').append(button);}
get('wireframe').addEventListener('click',()=>{wireframe=!wireframe;current.traverse(o=>{if(o.isMesh)o.material.wireframe=wireframe;});get('wireframe').textContent=wireframe?'恢复材质':'查看网格';});
get('portrait').addEventListener('click',()=>{closeUp=!closeUp;frameObject();});
get('reset-view').addEventListener('click',()=>{closeUp=false;frameObject();});
async function glb(){
  const exporter=new GLTFExporter(),binary=await exporter.parseAsync(current,{binary:true,onlyVisible:true});
  const imported=await new GLTFLoader().parseAsync(binary,''),source=stats(current),roundTrip=stats(imported.scene);
  if(source.triangles!==roundTrip.triangles||roundTrip.invalid)throw new Error('GLB round-trip geometry validation failed');
  lastExport={sourceTriangles:source.triangles,importedTriangles:roundTrip.triangles,bytes:binary.byteLength,invalid:roundTrip.invalid};
  imported.scene.traverse(object=>{if(object.isMesh){object.geometry.dispose();const list=Array.isArray(object.material)?object.material:[object.material];list.forEach(material=>{for(const value of Object.values(material))if(value?.isTexture)value.dispose();material.dispose();});}});
  return binary;
}
get('export-model').addEventListener('click',async()=>{
  const button=get('export-model');button.disabled=true;button.textContent='正在导出';
  try{const result=await glb(),url=URL.createObjectURL(new Blob([result],{type:'model/gltf-binary'})),a=document.createElement('a');a.href=url;a.download=selected.id+'.glb';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);}catch(error){get('model-loading').textContent='导出遇到问题，请刷新后重试。';console.error(error);}finally{button.disabled=false;button.textContent='导出 GLB';}
});
function resize(){const w=innerWidth,h=innerHeight;renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix();if(current)frameObject();}
window.addEventListener('resize',resize);resize();select(models.find(m=>m.id===new URLSearchParams(location.search).get('model'))||models[0]);
window.atelier={snapshot:()=>({id:selected.id,wireframe,model:stats(current),lastExport}),textures:()=>{
  const output={};for(const material of Object.values(materials))for(const property of ['map','normalMap']){const texture=material[property];if(texture?.image?.toDataURL)output[texture.name]=texture.image.toDataURL('image/png');}return output;
}};
get('model-loading').textContent='';get('atelier').dataset.ready='true';
function frame(time){controls.update();renderer.render(scene,camera);requestAnimationFrame(frame);}requestAnimationFrame(frame);
