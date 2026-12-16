import * as T from 'three';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { ShaderPass } from 'three/addons/postprocessing/ShaderPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';

export function createArtPipeline(renderer, scene, camera, quality) {
  const composer=new EffectComposer(renderer),render=new RenderPass(scene,camera);
  const bloom=new UnrealBloomPass(new T.Vector2(640,360),.24,.62,1.12);
  const ink=new ShaderPass({uniforms:{uPencil:{value:0},tDiffuse:{value:null},uInk:{value:0},uTime:{value:0},uTexel:{value:new T.Vector2(1/1280,1/720)},uCenter:{value:new T.Vector2(.5,.45)}},
    vertexShader:'varying vec2 vUv; void main(){vUv=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
    fragmentShader:`uniform float uPencil;uniform sampler2D tDiffuse;uniform float uInk;uniform float uTime;uniform vec2 uTexel;uniform vec2 uCenter;varying vec2 vUv;
      float roiLuminance(vec3 c){return dot(c,vec3(.2126,.7152,.0722));}
      float roiGrain(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}
      void main(){vec4 source=texture2D(tDiffuse,vUv);vec3 color=source.rgb;
      float left=roiLuminance(texture2D(tDiffuse,vUv-vec2(uTexel.x,0.)).rgb),right=roiLuminance(texture2D(tDiffuse,vUv+vec2(uTexel.x,0.)).rgb);
      float above=roiLuminance(texture2D(tDiffuse,vUv+vec2(0.,uTexel.y)).rgb),below=roiLuminance(texture2D(tDiffuse,vUv-vec2(0.,uTexel.y)).rgb);
      float edge=clamp(length(vec2(right-left,above-below))*1.7,0.,.7),gray=roiLuminance(color);
      float pigment=floor(clamp(gray,0.,1.)*5.)/5.;vec3 paper=vec3(.76,.737,.65),dark=vec3(.035,.077,.079);
      vec3 wash=mix(dark,paper,smoothstep(.04,.78,gray)*.8+pigment*.2);wash=mix(wash,dark,edge*.8);
      float paperNoise=(roiGrain(floor(vUv/uTexel))-.5)*.025;wash+=paperNoise;
      float radius=uInk*1.35,dist=length((vUv-uCenter)*vec2(1.4,1.));float mask=uInk<=0.?0.:uInk>=1.?1.:1.-smoothstep(radius-.12,radius+.04,dist+paperNoise*.9);
      color=mix(color,wash,mask);
      if(uPencil>.5){
        vec2 pixel=vUv/uTexel;
        vec2 hatch=smoothstep(vec2(.46),vec2(.93),sin(vec2(pixel.x+.64*pixel.y,pixel.y-.57*pixel.x)*vec2(1.14,.95)+paperNoise*28.));
        float value=clamp(gray,0.,1.);
        float graphite=hatch.x*(1.-value)+hatch.y*max(0.,.58-value);
        vec3 tint=mix(clamp(color,0.,1.),paper,.22+.23*value);
        color=tint*(1.-.38*graphite)*(1.-edge)+paperNoise;
      }
      float vignette=(1.-smoothstep(.2,.88,length((vUv-.5)*vec2(1.,.85))));color*=.8+.2*vignette;
      color+=(roiGrain(vUv+fract(uTime))-.5)*.003;gl_FragColor=vec4(color,source.a);}`});
  composer.addPass(render);composer.addPass(bloom);bloom.enabled=quality!=='performance';composer.addPass(ink);composer.addPass(new OutputPass());
  return {render(camera,progress,time,center,pencil=false){ink.uniforms.uPencil.value=Number(pencil);render.camera=camera;ink.uniforms.uInk.value=progress;ink.uniforms.uTime.value=time;if(center)ink.uniforms.uCenter.value.copy(center);composer.render();},
    setQuality(value){bloom.enabled=value!=='performance';},
    resize(w,h){composer.setSize(w,h);ink.uniforms.uTexel.value.set(1/(w*renderer.getPixelRatio()),1/(h*renderer.getPixelRatio()));},
    dispose(){composer.dispose();bloom.dispose();ink.dispose();}};
}
