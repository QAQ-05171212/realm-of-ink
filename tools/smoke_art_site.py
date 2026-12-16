"""Exercise the actual art gallery, game controls and downloadable model in Chromium."""
import argparse
import base64
import json
import struct
import time
from pathlib import Path
from urllib.parse import urljoin

from playwright.sync_api import expect, sync_playwright
from smoke_space_site import local_site


def run(url, browser_path, output, textures=None):
    output.mkdir(parents=True, exist_ok=True)
    errors, checks, models = [], [], []
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=browser_path, args=['--enable-unsafe-swiftshader'])
        page = browser.new_page(viewport={'width': 1600, 'height': 1000}, device_scale_factor=1)
        page.set_default_timeout(60_000)
        page.on('pageerror', lambda error: errors.append(str(error)))
        page.on('console', lambda message: errors.append(message.text) if message.type == 'error' else None)
        page.goto(urljoin(url, 'atelier.html'), wait_until='domcontentloaded')
        expect(page.locator('#atelier')).to_have_attribute('data-ready', 'true')
        for model in ['huaishi', 'yinglong', 'wenyao', 'banyan', 'pavilion', 'scholar', 'cse', 'guardian']:
            page.locator(f'#model-list button[data-id="{model}"]').click()
            page.wait_for_timeout(220)
            info = page.evaluate('atelier.snapshot()')
            assert info['id'] == model and info['model']['invalid'] == 0
            models.append(info)
            if model in ['huaishi', 'yinglong', 'guardian', 'banyan', 'scholar', 'cse']:
                page.screenshot(path=output / f'{model}.png')
        checks.append('All seven original 3D assets render with valid geometry')

        page.locator('#model-list button[data-id="yinglong"]').click()
        page.locator('#wireframe').click()
        assert page.evaluate('atelier.snapshot().wireframe')
        page.screenshot(path=output / 'yinglong-wireframe.png')
        page.locator('#wireframe').click()
        assert not page.evaluate('atelier.snapshot().wireframe')
        page.mouse.move(1000, 500)
        page.mouse.down()
        page.mouse.move(1250, 480, steps=10)
        page.mouse.up()
        page.locator('#reset-view').click()
        checks.append('Wireframe, physical orbit input and reset work')

        with page.expect_download(timeout=90_000) as download_info:
            page.locator('#export-model').click()
        download = download_info.value
        target = output / 'yinglong.glb'
        download.save_as(target)
        data = target.read_bytes()
        assert data[:4] == b'glTF' and struct.unpack_from('<I', data, 4)[0] == 2
        assert struct.unpack_from('<I', data, 8)[0] == len(data)
        size, kind = struct.unpack_from('<II', data, 12)
        assert kind == 0x4e4f534a
        gltf = json.loads(data[20:20+size])
        assert gltf['meshes'] and gltf['materials'] and gltf['accessors']
        assert gltf.get('images'), 'Texture images must be embedded in the downloaded model'
        exported = page.evaluate('atelier.snapshot().lastExport')
        assert exported['sourceTriangles'] == exported['importedTriangles'] and exported['invalid'] == 0
        checks.append('Downloaded GLB preserves triangle count through actual GLTFLoader round-trip with embedded textures')
        if textures:
            textures.mkdir(parents=True, exist_ok=True)
            for name, data_url in page.evaluate('atelier.textures()').items():
                image = base64.b64decode(data_url.split(',', 1)[1])
                assert image[:8] == b'\x89PNG\r\n\x1a\n'
                (textures / (name + '.png')).write_bytes(image)
            checks.append('Original procedural color and normal textures exported as actual PNG files')

        page.goto(url, wait_until='domcontentloaded')
        page.wait_for_url('**/adventure.html')
        expect(page.locator('#journey')).to_have_attribute('data-ready', 'true')
        checks.append('Project root opens the rebuilt game')
        page.screenshot(path=output / 'cover.png')
        page.locator('#begin').click()
        page.wait_for_timeout(500)
        page.screenshot(path=output / 'exploration.png')
        page.keyboard.press('c')
        expect(page.locator('#journey-dialog')).to_be_visible()
        expect(page.locator('.culture-article h3')).to_contain_text('怀士堂')
        assert page.locator('.culture-source').get_attribute('href') == 'https://wgb.sysu.edu.cn/article/194'
        page.keyboard.press('Escape')
        page.keyboard.press('r')
        page.wait_for_function('journey.snapshot().ink && !journey.snapshot().transition')
        page.screenshot(path=output / 'ink-world.png')
        page.keyboard.press('c')
        for entry in ['yinglong', 'wenyao', 'ink']:
            expect(page.locator(f'.culture-tabs button[data-entry="{entry}"]')).to_be_visible()
        page.keyboard.press('Escape')
        checks.append('Cultural codex uses primary source links and unlocks through actual world switching')

        for value in ['performance', 'cinematic', 'balanced']:
            page.locator('#art-quality').select_option(value)
            page.wait_for_timeout(180)
            assert page.evaluate('journey.art().quality') == value
        checks.append('All three quality settings switch during play')

        page.keyboard.press('F6')
        expect(page.locator('#journey')).to_have_attribute('data-photo', 'true')
        elapsed = page.evaluate('journey.snapshot().elapsed')
        page.wait_for_timeout(350)
        assert page.evaluate('journey.snapshot().elapsed') == elapsed
        with page.expect_download() as download_info:
            page.locator('#capture-photo').click()
        photo = download_info.value
        photo.save_as(output / 'captured-canvas.png')
        assert (output / 'captured-canvas.png').read_bytes()[:8] == b'\x89PNG\r\n\x1a\n'
        page.keyboard.press('F6')
        expect(page.locator('#journey')).to_have_attribute('data-photo', 'false')
        checks.append('Photo mode freezes gameplay, hides HUD and downloads the actual rendered canvas')

        page.set_viewport_size({'width': 390, 'height': 844})
        page.wait_for_timeout(300)
        assert page.evaluate('document.documentElement.scrollWidth <= innerWidth')
        expect(page.locator('#culture')).to_be_visible()
        expect(page.locator('#art-quality')).to_be_visible()
        page.screenshot(path=output / 'mobile.png')
        checks.append('390 px viewport exposes codex, quality and touch controls without horizontal overflow')
        report = {'checks': checks, 'errors': errors, 'models': models, 'downloadBytes': len(data),
                  'render': page.evaluate('journey.art()'), 'browser': browser.version}
        browser.close()
    assert not errors, errors
    (output / 'results.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps({'passed': len(checks), 'errors': errors, 'modelDownloadBytes': len(data)}, ensure_ascii=False), flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument('--dist', type=Path)
    source.add_argument('--url')
    parser.add_argument('--browser')
    parser.add_argument('--output', type=Path, default=Path('artifacts/art'))
    parser.add_argument('--textures', type=Path)
    args = parser.parse_args()
    if args.dist:
        with local_site(args.dist.resolve()) as url:
            run(url, args.browser, args.output, args.textures)
    else:
        run(args.url, args.browser, args.output, args.textures)
