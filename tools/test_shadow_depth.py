"""Check the production depth writer on the GPU at near, middle and far depth."""
import argparse
import json
import mimetypes
from pathlib import Path

from playwright.sync_api import sync_playwright
from smoke_space_site import local_site


def verify(browser_path):
    root = Path(__file__).resolve().parents[1]
    fixture = root / 'artifacts/shadow/depth-fixture.html'
    fixture.parent.mkdir(parents=True, exist_ok=True)
    fixture.write_text('<!doctype html><title>Depth encoding test</title>', encoding='utf-8')
    mimetypes.add_type('text/javascript', '.mjs')
    with local_site(root) as url, sync_playwright() as playwright:
        browser = playwright.chromium.launch(
            executable_path=browser_path,
            args=['--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
        )
        try:
            page = browser.new_page()
            page.goto(url + 'artifacts/shadow/depth-fixture.html')
            page.add_script_tag(type='importmap', content=json.dumps({
                'imports': {'three': url + 'site/node_modules/three/build/three.module.js'}
            }))
            samples = page.evaluate('''async base => {
                const T = await import('three');
                const {CustomShadowMap, decodeDepth} = await import(base + 'site/shadow-map.mjs');
                const renderer = new T.WebGLRenderer();
                renderer.setSize(2, 2);
                const map = new CustomShadowMap(renderer, 256);
                // Upload controlled depth through a uniform to exercise GPU float rounding.
                map.depthMaterial.uniforms.roiTestDepth = {value: 0};
                map.depthMaterial.fragmentShader = 'uniform float roiTestDepth;\\n'
                    + map.depthMaterial.fragmentShader.replace('gl_FragCoord.z', 'roiTestDepth');
                const scene = new T.Scene();
                const geometry = new T.PlaneGeometry(2, 2);
                const material = new T.MeshBasicMaterial();
                const plane = new T.Mesh(geometry, material);
                plane.position.z = -2;
                scene.add(plane);
                const samples = [];
                try {
                    for (const value of [0, .5, 1]) {
                        map.depthMaterial.uniforms.roiTestDepth.value = value;
                        map.render(scene);
                        const pixels = map.readMap();
                        const offset = (128 * 256 + 128) * 4;
                        samples.push({input: value, stored: decodeDepth(pixels, offset),
                            pixel: [...pixels.slice(offset, offset + 4)]});
                    }
                } finally {
                    geometry.dispose(); material.dispose(); map.dispose(); renderer.dispose();
                }
                return samples;
            }''', url)
        finally:
            browser.close()
    report = fixture.parent / 'depth-boundary.json'
    report.write_text(json.dumps(samples, indent=2), encoding='utf-8')
    assert all(abs(item['input'] - item['stored']) < 1e-6 for item in samples), samples
    print('GPU depth encoding endpoints passed:', json.dumps(samples))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--browser')
    verify(parser.parse_args().browser)
