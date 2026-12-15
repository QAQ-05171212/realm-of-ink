"""Read back production NPR shader math through a WebGL2 GLSL translation."""
import argparse
import json
from pathlib import Path

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]


def run(browser_path, output):
    source = (ROOT / 'code/Assets/RealmOfInk/NPR/Shaders/InkTransition.hlsl').read_text(encoding='utf-8')
    for old, new in [('float4', 'vec4'), ('float3', 'vec3'), ('float2', 'vec2'), ('lerp(', 'mix(')]:
        source = source.replace(old, new)
    cases = [
        {'kind': 0, 'values': [0, 0, 10, 2], 'expected': [0, 0, 0, 1]},
        {'kind': 0, 'values': [0, 100, 10, 2], 'expected': [0, 0, 0, 1]},
        {'kind': 0, 'values': [1, 0, 10, 2], 'expected': [1, 1, 1, 1]},
        {'kind': 0, 'values': [1, 100, 10, 2], 'expected': [1, 1, 1, 1]},
        {'kind': 0, 'values': [-1, 0, 10, 2], 'expected': [0, 0, 0, 1]},
        {'kind': 0, 'values': [2, 100, 10, 2], 'expected': [1, 1, 1, 1]},
        {'kind': 0, 'values': [.5, 2, 10, 2], 'expected': [1, 1, 1, 1]},
        {'kind': 0, 'values': [.5, 5, 10, 2], 'expected': [.5, .5, .5, 1]},
        {'kind': 0, 'values': [.5, 7, 10, 2], 'expected': [0, 0, 0, 1]},
        {'kind': 0, 'values': [.25, 5, 10, 2], 'expected': [0, 0, 0, 1]},
        {'kind': 0, 'values': [.75, 5, 10, 2], 'expected': [1, 1, 1, 1]},
        {'kind': 1, 'values': [0, 0, 0, 0], 'expected': [.2, .4, .6, .7]},
        {'kind': 1, 'values': [.5, 0, 0, 0], 'expected': [.5, .25, .4, .7]},
        {'kind': 1, 'values': [1, 0, 0, 0], 'expected': [.8, .1, .2, .7]},
    ]
    for width, height in [(1920, 1080), (3840, 2160), (37, 19), (0, 0)]:
        cases.append({'kind': 2, 'values': [width, height, max(width, 1)/2, max(height, 1)/2], 'expected': [.5, .5, 0, 1]})
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=browser_path, args=['--use-angle=swiftshader', '--enable-unsafe-swiftshader'])
        page = browser.new_page()
        result = page.evaluate('''({source,cases}) => {
            const canvas=document.createElement('canvas');canvas.width=canvas.height=1;
            const gl=canvas.getContext('webgl2',{alpha:true,premultipliedAlpha:false,preserveDrawingBuffer:true});
            if(!gl)throw Error('WebGL2 unavailable');
            function shader(type,text){const s=gl.createShader(type);gl.shaderSource(s,text);gl.compileShader(s);
                if(!gl.getShaderParameter(s,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(s));return s;}
            const vertex=shader(gl.VERTEX_SHADER,`#version 300 es
                void main(){vec2 p=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));gl_Position=vec4(p*2.-1.,0.,1.);}`);
            const fragment=shader(gl.FRAGMENT_SHADER,`#version 300 es
                precision highp float;
                float saturate(float x){return clamp(x,0.,1.);}
                vec2 rcp(vec2 x){return vec2(1.)/x;}
                ${source}
                uniform int kind;uniform vec4 values;out vec4 color;
                void main(){
                    if(kind==0)color=vec4(vec3(ROI_InkMask(values.x,values.y,values.z,values.w)),1.);
                    else if(kind==1)color=ROI_InkComposite(vec4(.2,.4,.6,.7),vec4(.8,.1,.2,values.x));
                    else color=vec4(ROI_DepthTexel(values.xy)*values.zw,0.,1.);
                }`);
            const program=gl.createProgram();gl.attachShader(program,vertex);gl.attachShader(program,fragment);gl.linkProgram(program);
            if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw Error(gl.getProgramInfoLog(program));
            gl.useProgram(program);gl.bindVertexArray(gl.createVertexArray());gl.viewport(0,0,1,1);gl.disable(gl.DITHER);
            const data=[];
            for(const c of cases){gl.uniform1i(gl.getUniformLocation(program,'kind'),c.kind);
                gl.uniform4fv(gl.getUniformLocation(program,'values'),c.values);gl.drawArrays(gl.TRIANGLES,0,3);
                const pixel=new Uint8Array(4);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
                data.push(Array.from(pixel,x=>x/255));}
            return {data,error:gl.getError()};
        }''', {'source': source, 'cases': cases})
        browser.close()
    assert result['error'] == 0, result
    for case, actual in zip(cases, result['data']):
        assert max(abs(a-b) for a, b in zip(actual, case['expected'])) <= 2/255, (case, actual)
    report = {'passed': len(cases), 'scope': 'Production HLSL functions translated to GLSL; GPU RGBA8 readback', 'cases': [{**case, 'actual': actual} for case, actual in zip(cases, result['data'])]}
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(report, indent=2), encoding='utf-8')
    print(json.dumps({'passed': len(cases), 'glError': result['error']}))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--browser')
    parser.add_argument('--output', type=Path, default=Path('artifacts/npr/math-results.json'))
    args = parser.parse_args()
    run(args.browser, args.output)
