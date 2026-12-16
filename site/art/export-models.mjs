import * as T from 'three';
import { mergeGeometries, mergeVertices } from 'three/addons/utils/BufferGeometryUtils.js';
import { OBJExporter } from 'three/addons/exporters/OBJExporter.js';
import { mkdir, writeFile, readFile, copyFile } from 'node:fs/promises';
import { resolve, dirname, relative, isAbsolute } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';
import { makeMaterials } from './materials.mjs';
import { stats } from './geometry.mjs';
import {packUnity} from './pack-unity.mjs';
import {school} from './east-campus.mjs';
import { buildHuaishi, buildBanyan, buildPavilion } from './campus.mjs';
import { buildYinglong, buildWenyao, buildScholar, buildGuardian } from './creatures.mjs';

const workspace=resolve(dirname(fileURLToPath(import.meta.url)),'../..');
const args=process.argv.slice(2),output=resolve(workspace,args[args.indexOf('--output')+1]&&args.includes('--output')?args[args.indexOf('--output')+1]:'code/Assets/RealmOfInk/Art/Kangleyuan');
const local=relative(workspace,output);if(local.startsWith('..')||isAbsolute(local))throw new Error('Model export output must remain inside the repository.');
await mkdir(output,{recursive:true});
const textureSource=resolve(workspace,'code/Assets/RealmOfInk/Art/Kangleyuan/Textures');
await mkdir(resolve(output,'Textures'),{recursive:true});
const materials=makeMaterials(false),models=[
  ['ComputerScience',()=>school(materials,false)],['HuaishiHall',()=>buildHuaishi(materials,{signage:false})],['Yinglong',()=>buildYinglong(materials)],['Wenyao',()=>buildWenyao(materials)],
  ['Banyan',()=>buildBanyan(materials)],['Pavilion',()=>buildPavilion(materials)],['Scholar',()=>buildScholar(materials).root],['Guardian',()=>buildGuardian(materials).root],
];

function flattened(source){
  const batches=new Map(),root=new T.Group();root.name=source.name;source.updateMatrixWorld(true);
  source.traverse(object=>{
    if(!object.isMesh)return;
    const material=object.material;if(!batches.has(material))batches.set(material,[]);
    for(let i=0;i<(object.isInstancedMesh?object.count:1);i++){
      const matrix=object.matrixWorld.clone();if(object.isInstancedMesh){const instance=new T.Matrix4();object.getMatrixAt(i,instance);matrix.multiply(instance);}
      const geometry=object.geometry.index?object.geometry.toNonIndexed():object.geometry.clone();geometry.applyMatrix4(matrix);
      for(const name of Object.keys(geometry.attributes))if(!['position','normal','uv'].includes(name))geometry.deleteAttribute(name);
      if(!geometry.attributes.uv)geometry.setAttribute('uv',new T.Float32BufferAttribute(new Float32Array(geometry.attributes.position.count*2),2));
      batches.get(material).push(geometry);
    }
  });
  for(const [material,parts] of batches){const merged=mergeGeometries(parts);if(!merged)throw new Error('Invalid export geometry');const geometry=mergeVertices(merged,1e-6);merged.dispose();const mesh=new T.Mesh(geometry,material);mesh.name=source.name+'_'+material.name;root.add(mesh);parts.forEach(p=>p.dispose());}
  return root;
}

await mkdir(resolve(output,'Resources'),{recursive:true});
await packUnity(resolve(output,'Resources/Kangyuan.bytes'),materials);
const used=new Map(),records=[];
for(const [name,create] of models){
  const source=create(),flat=flattened(source),record=stats(flat);
  if(record.invalid)throw new Error(name+' contains non-finite positions or normals');
  const lines=new OBJExporter().parse(flat).split('\n').map(line=>{
    if(!/^v(?:n|t)? /.test(line))return line;
    const [kind,...numbers]=line.split(' ');return kind+' '+numbers.map(n=>Number(Number(n).toFixed(6))).join(' ');
  });
  const text='mtllib Kangleyuan.mtl\n'+lines.join('\n');
  await writeFile(resolve(output,name+'.obj'),text,'utf8');
  flat.traverse(object=>{if(object.isMesh)used.set(object.material.name,object.material);});
  records.push({...record,file:name+'.obj',sha256:createHash('sha256').update(text).digest('hex'),bytes:Buffer.byteLength(text)});
  flat.traverse(object=>{if(object.isMesh)object.geometry.dispose();});
}
const mtl=[];
for(const [name,material] of used){
  const color=material.color.clone().convertLinearToSRGB(),textured=['brick','stone','wood','jade','scale','robe','rock'].includes(name),canopy=name==='canopy';
  mtl.push('newmtl '+name,'Kd '+(textured||canopy?'1 1 1':color.toArray().map(v=>v.toFixed(6)).join(' ')),'Ks '+(material.metalness>.4?'.45 .4 .3':'.08 .08 .08'),'Ns '+Math.round((1-material.roughness)*120),'d 1');
  if(textured||canopy){
    const texture=name+'_color.png';await readFile(resolve(textureSource,texture));
    if(resolve(output,'Textures')!==textureSource)await copyFile(resolve(textureSource,texture),resolve(output,'Textures',texture));
    mtl.push('map_Kd Textures/'+texture);
    if(canopy)mtl.push('map_d Textures/'+texture);else{
      const normal=name+'_normal.png';await readFile(resolve(textureSource,normal));
      if(resolve(output,'Textures')!==textureSource)await copyFile(resolve(textureSource,normal),resolve(output,'Textures',normal));mtl.push('map_Bump Textures/'+normal);
    }
  }
  mtl.push('');
}
await writeFile(resolve(output,'Kangleyuan.mtl'),mtl.join('\n'),'utf8');
const manifest={generator:'site/art/export-models.mjs',units:'meters',up:'Y',decimalPlaces:6,seed:1924,textureSource:'site/art/materials.mjs',models:records};
await writeFile(resolve(output,'model-manifest.json'),JSON.stringify(manifest,null,2)+'\n','utf8');
console.log(JSON.stringify({output:local,models:records.map(r=>({file:r.file,triangles:r.triangles,bytes:r.bytes,invalid:r.invalid}))},null,2));
