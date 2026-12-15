import * as T from 'three';

// Same convention as IShadowProvider: homogeneous world -> [0,1]^3,
// near=0, far=1; bias is positive and expressed in normalised depth.
export function worldToShadow(camera) {
  camera.updateMatrixWorld(true);
  return new T.Matrix4().set(.5,0,0,.5, 0,.5,0,.5, 0,0,.5,.5, 0,0,0,1)
    .multiply(camera.projectionMatrix).multiply(camera.matrixWorldInverse);
}
export function decodeDepth(bytes, offset = 0) {
  return (bytes[offset] * 65536 + bytes[offset + 1] * 256 + bytes[offset + 2]) / 16777215;
}

export const sampleShadowGLSL = /* glsl */`
uniform sampler2D roiDepth;
uniform mat4 roiWorldToShadow;
uniform float roiTexel, roiBias, roiSlopeBias;
uniform int roiRadius;
uniform bool roiEnabled;
uniform vec3 roiLightDirection;
float roiRead(vec2 uv) {
  return dot(texture2D(roiDepth, uv).rgb, vec3(65536.0,256.0,1.0)) * 255.0 / 16777215.0;
}
float roiVisibility(vec3 world, vec3 normal) {
  if (!roiEnabled) return 1.0;
  vec4 h = roiWorldToShadow * vec4(world,1.0);
  if (h.w <= 0.0) return 1.0;
  vec3 p = h.xyz / h.w;
  if (any(lessThan(p,vec3(0.0))) || any(greaterThan(p,vec3(1.0)))) return 1.0;
  float b = roiBias + roiSlopeBias * (1.0-max(0.0,dot(normal,roiLightDirection)));
  float lit = 0.0, count = 0.0;
  for(int y=-2; y<=2; ++y) for(int x=-2; x<=2; ++x) {
    if(abs(x)>roiRadius || abs(y)>roiRadius) continue;
    vec2 uv = p.xy + vec2(float(x),float(y))*roiTexel;
    bool outside = any(lessThan(uv,vec2(0.0))) || any(greaterThan(uv,vec2(1.0)));
    lit += (outside || p.z-b<=roiRead(uv)) ? 1.0 : 0.0;
    count += 1.0;
  }
  return lit/count;
}`;

export class CustomShadowMap {
  constructor(renderer, size = 1024) {
    this.renderer = renderer;
    this.camera = new T.OrthographicCamera(-8,8,8,-8,.1,32);
    this.uniforms = {
      roiDepth: {value:null}, roiWorldToShadow: {value:new T.Matrix4()},
      roiTexel: {value:1/size}, roiBias: {value:.001}, roiSlopeBias: {value:.0015},
      roiRadius: {value:1}, roiEnabled: {value:true}, roiLightDirection: {value:new T.Vector3()},
    };
    this.depthMaterial = new T.ShaderMaterial({
      name:'05 independent depth writer', toneMapped:false,
      vertexShader:'void main(){gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.0);}',
      fragmentShader: /* glsl */`
        void main() {
          float d=min(16777215.0,floor(clamp(gl_FragCoord.z,0.0,1.0)*16777215.0+0.5));
          gl_FragColor=vec4(floor(d/65536.0),floor(mod(d,65536.0)/256.0),mod(d,256.0),255.0)/255.0;
        }`,
    });
    this.resize(size);
  }
  resize(size) {
    if (![256,512,1024,2048].includes(size)) throw new RangeError('Unsupported map size');
    this.target?.dispose();
    this.target = new T.WebGLRenderTarget(size,size, {
      format:T.RGBAFormat, type:T.UnsignedByteType, minFilter:T.NearestFilter,
      magFilter:T.NearestFilter, depthBuffer:true, stencilBuffer:false,
      generateMipmaps:false, colorSpace:T.NoColorSpace,
    });
    this.target.texture.name = '05 independent packed RGB depth';
    this.uniforms.roiDepth.value = this.target.texture;
    this.uniforms.roiTexel.value = 1/size;
  }
  updateLight(angleDegrees) {
    const angle=angleDegrees*Math.PI/180;
    this.camera.position.set(10*Math.sin(angle),11,10*Math.cos(angle));
    this.camera.lookAt(0,1,0);
    this.camera.updateMatrixWorld(true);
    this.uniforms.roiWorldToShadow.value.copy(worldToShadow(this.camera));
    this.uniforms.roiLightDirection.value.copy(this.camera.position).sub(new T.Vector3(0,1,0)).normalize();
  }
  render(scene) {
    const r=this.renderer, oldTarget=r.getRenderTarget(), oldOverride=scene.overrideMaterial;
    const clear=r.getClearColor(new T.Color()), alpha=r.getClearAlpha(), background=scene.background;
    try {
      scene.overrideMaterial=this.depthMaterial; scene.background=null;
      r.setRenderTarget(this.target); r.setClearColor(0xffffff,1); r.clear();
      r.render(scene,this.camera);
    } finally {
      scene.overrideMaterial=oldOverride; scene.background=background;
      r.setRenderTarget(oldTarget); r.setClearColor(clear,alpha);
    }
  }
  receiver(color) {
    return new T.ShaderMaterial({
      name:'05 validation lighting (03 integration adapter)', toneMapped:false,
      uniforms:{...this.uniforms, baseColor:{value:new T.Color(color)}, roiView:{value:0}},
      vertexShader: /* glsl */`
        varying vec3 world, worldNormal;
        void main() {
          vec4 p=modelMatrix*vec4(position,1.0); world=p.xyz;
          vec3 nv=normalMatrix*normal;
          worldNormal=vec3(dot(viewMatrix[0].xyz,nv),dot(viewMatrix[1].xyz,nv),dot(viewMatrix[2].xyz,nv));
          gl_Position=projectionMatrix*viewMatrix*p;
        }`,
      fragmentShader: /* glsl */`
        ${sampleShadowGLSL}
        uniform vec3 baseColor; uniform int roiView;
        varying vec3 world, worldNormal;
        void main() {
          vec3 n=normalize(worldNormal);
          float visibility=roiVisibility(world,n);
          float diffuse=max(0.0,dot(n,roiLightDirection));
          vec3 v=normalize(cameraPosition-world), h=normalize(v+roiLightDirection);
          float spec=diffuse>0.0 ? pow(max(0.0,dot(n,h)),48.0)*.26 : 0.0;
          vec3 lit=baseColor*(.24+diffuse*visibility*.92)+vec3(1.0,.87,.65)*spec*visibility;
          if(roiView==1) lit=vec3(visibility);
          gl_FragColor=vec4(lit,1.0);
          #include <colorspace_fragment>
        }`,
    });
  }
  readMap() {
    const bytes=new Uint8Array(this.target.width*this.target.height*4);
    this.renderer.readRenderTargetPixels(this.target,0,0,this.target.width,this.target.height,bytes);
    return bytes;
  }
  dispose() { this.target.dispose(); this.depthMaterial.dispose(); }
}
