import {MeshoptEncoder} from 'meshoptimizer';
import {solarBird,armillary,lotusBase} from './sunbird.mjs';
import {silkCotton,verge,lanterns} from './grove.mjs';
import {buildHands} from './hands.mjs';
import * as T from 'three';
import {writeFile} from 'node:fs/promises';
import {mergeVertices} from 'three/addons/utils/BufferGeometryUtils.js';
import {school,skyline,bronze} from './east-campus.mjs';
import {buildScholar,buildGuardian,buildYinglong,buildWenyao} from './creatures.mjs';

// Bake each joint in its own local space. The runtime supplies its own motion.
// Per-vertex RGB stores sRGB pigments. Alpha marks emissive inlays.
export async function packUnity(filename,m){
  await MeshoptEncoder.ready;
  const hero=buildScholar(m).root,body=hero.getObjectByName('Spine'),tree=bronze(m);
  const named=(parent,name)=>parent.children.filter(x=>x.name===name);
  const beast=buildGuardian(m).root,spine=beast.getObjectByName('Spine');
  const dragon=buildYinglong(m);
  const joints=[body,body.getObjectByName('Head'),...named(hero,'Hip'),...named(body,'Shoulder'),
    body.getObjectByName('Wrist'),body.getObjectByName('Mantle'),body.getObjectByName('Golden Meridian'),
    ...named(body,'Celadon wing'),school(m,false),skyline(m),tree.trunk,...tree.birds,tree.sun,
    spine,spine.getObjectByName('Skull'),spine.getObjectByName('Kapok'),...named(spine,'Paw'),...buildHands(m),silkCotton(m),verge(),lanterns(m),solarBird(m),armillary(m),lotusBase(m),...dragon.children,buildWenyao(m)];
  hero.updateMatrixWorld(true);tree.root.updateMatrixWorld(true);
  const chunks=[Buffer.from('KYG4')];
  const u32=n=>{const b=Buffer.alloc(4);b.writeUInt32LE(n);chunks.push(b);};
  u32(joints.length);
  for(const joint of joints){
    joint.updateWorldMatrix(true,true);
    const transform=joint.matrixWorld.clone().invert(),parts=[];
    function visit(obj){
      if(obj!==joint&&joints.includes(obj))return;
      if(obj.isMesh){
        const geo=obj.geometry.clone().applyMatrix4(transform.clone().multiply(obj.matrixWorld));
        geo.deleteAttribute('uv');
        const g=mergeVertices(geo,1e-5);
        const color=obj.material.color.getHex();
        const emit=['ion','pulse','glow','eye','pane','desk'].includes(obj.material.name);
        parts.push({g,color,emit});
      }
      obj.children.forEach(visit);
    }
    visit(joint);
    const vertices=parts.reduce((n,p)=>n+p.g.attributes.position.count,0);
    const count=parts.reduce((n,p)=>n+p.g.index.count,0);
    if(vertices>65535||!count)throw Error(joint.name+' invalid vertex count '+vertices);
    u32(vertices);u32(count);
    const data=Buffer.alloc(vertices*28+count*2);
    let offset=0,idx=vertices*28;
    for(const {g,color,emit} of parts){
      const base=offset/28;
      for(let i=0;i<g.attributes.position.count;i++){
        for(const a of [g.attributes.position,g.attributes.normal]){
          for(let j=0;j<3;j++){
            const f=a.array[3*i+j];if(!Number.isFinite(f))throw Error('non-finite joint');
            data.writeFloatLE(Math.round(f*1e6)/1e6,offset);offset+=4;
          }
        }
        const pigment=g.attributes.color?new T.Color().fromBufferAttribute(g.attributes.color,i).getHex():color;
        data.writeUInt32BE(pigment*256+(emit?255:0),offset);offset+=4;
      }
      for(const i of g.index.array){data.writeUInt16LE(base+i,idx);idx+=2;}
    }
    // Reorder the complete joint, including its interleaved normals and pigments.
    const indices=new Uint32Array(count);
    for(let i=0;i<count;i++) indices[i]=data.readUInt16LE(vertices*28+2*i);
    const [map,used]=MeshoptEncoder.reorderMesh(indices,true,false);
    if(used!==vertices) throw Error(joint.name+' contains unused vertices');
    const packed=Buffer.alloc(data.length);
    for(let i=0;i<vertices;i++) data.copy(packed,map[i]*28,i*28,i*28+28);
    for(let i=0;i<count;i++) packed.writeUInt16LE(indices[i],vertices*28+2*i);
    chunks.push(packed);
  }
  await writeFile(filename,Buffer.concat(chunks));
}
