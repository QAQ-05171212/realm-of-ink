import test from 'node:test';
import assert from 'node:assert/strict';
import * as T from 'three';
import { worldToShadow, decodeDepth } from './shadow-map.mjs';

test('light projection maps known near/far/corner points after light movement',()=>{
  for(const eye of [[0,0,0],[4,8,-3],[-7,3,9]]) {
    const camera=new T.OrthographicCamera(-4,4,4,-4,1,21);
    camera.position.fromArray(eye); camera.lookAt(eye[0]+2,eye[1]-1,eye[2]-3);
    const matrix=worldToShadow(camera);
    for(const [local,expected] of [[[0,0,-1],[.5,.5,0]],[[4,-4,-21],[1,0,1]],[[-4,4,-11],[0,1,.5]]]) {
      const p=new T.Vector3(...local).applyMatrix4(camera.matrixWorld).applyMatrix4(matrix);
      assert.ok(p.distanceTo(new T.Vector3(...expected))<1e-12);
    }
  }
});
test('stored 24-bit depth decoding includes clear and endpoints',()=>{
  assert.equal(decodeDepth([0,0,0]),0);
  assert.equal(decodeDepth([255,255,255]),1);
  assert.ok(Math.abs(decodeDepth([128,0,0])-.5)<1e-7);
});
