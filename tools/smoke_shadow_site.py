"""Real WebGL depth + receiver validation; serve built files under the Pages prefix."""
import argparse
import json
import math
from pathlib import Path
from playwright.sync_api import expect, sync_playwright
from smoke_space_site import local_site


def slider(page, name, value):
    page.locator('#' + name).evaluate("(e,v)=>{e.value=v;e.dispatchEvent(new Event('input',{bubbles:true}));}", str(value))
    page.evaluate('window.shadowLab.render()')


def lit_ground_pixels(page):
    # This smaller patch stays inside the viewport. A missed read returns zero alpha.
    pixels = page.evaluate('''() => {
        const result=[];
        for(let x=4;x<=5.5;x+=.5)for(let z=3;z<=5;z+=.5)
            result.push(shadowLab.readVisibility([x,.001,z]));
        return result;
    }''')
    assert len(pixels) == 20 and all(p[3] == 255 for p in pixels), pixels
    return [p[0] for p in pixels]


def validate_measurements(measurements, hardware):
    rows = measurements['rows']
    expected = {(size, r) for size in (256, 512, 1024, 2048) for r in range(3)}
    assert len(rows) == len(expected) and {(r['size'], r['radius']) for r in rows} == expected
    for row in rows:
        assert row['taps'] == (2 * row['radius'] + 1) ** 2 and row['samples'] == 24, row
        assert math.isfinite(row['cpuSubmissionMs']) and row['cpuSubmissionMs'] >= 0, row
        count = row['gpuSamples']
        assert 0 <= count <= row['samples'], row
        if hardware:
            assert count == row['samples'], f"Incomplete GPU timing, repeat this round: {row}"
        for name in ('gpuDepthMs', 'gpuReceiverMs'):
            value = row[name]
            if count:
                assert math.isfinite(value) and value > 0, row
            else:
                assert value is None, row


def run(url, browser_path, output, benchmark, hardware=False, rounds=1):
    output.mkdir(parents=True, exist_ok=True)
    errors, checks = [], []
    with sync_playwright() as p:
        browser = p.chromium.launch(
            executable_path=browser_path,
            headless=True,
            args=['--enable-webgl', '--ignore-gpu-blocklist'] if hardware else
                 ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
        )
        page = browser.new_page(viewport={'width': 1440, 'height': 1000}, device_scale_factor=1)
        page.on('pageerror', lambda error: errors.append(str(error)))
        page.on('console', lambda msg: errors.append(msg.text) if msg.type == 'error' else None)
        response = page.goto(url + 'shadow-lab.html', wait_until='domcontentloaded')
        assert response and response.ok
        expect(page.locator('#shadow-app')).to_have_attribute('data-ready', 'true', timeout=30_000)
        assert page.evaluate('shadowLab.snapshot().nativeShadows') is False
        if hardware:
            renderer = page.evaluate('shadowLab.environment.renderer')
            assert not any(x in renderer.lower() for x in ('swiftshader', 'llvmpipe', 'basic render')), renderer
        checks.append('Three.js engine shadows disabled')
        page.evaluate('shadowLab.render()')
        depth = page.evaluate('''() => {
            const c=document.querySelector('#depth-preview');
            const data=c.getContext('2d').getImageData(0,0,c.width,c.height).data;
            const levels=new Set();
            for(let i=0;i<data.length;i+=4){
                if(data[i]!==data[i+1]||data[i]!==data[i+2]) throw Error('Not grayscale');
                if(data[i]<255)levels.add(data[i]);
            }
            return {levels:levels.size,min:Math.min(...levels),max:Math.max(...levels)};
        }''')
        assert depth['levels'] > 10, depth
        checks.append('F8 preview contains non-uniform grayscale depth samples')

        page.locator('#filter').select_option('0')
        page.evaluate('shadowLab.render()')
        probes = page.evaluate('''() => ({
            shadow:shadowLab.probe([.9,.01,-1.2]), lit:shadowLab.probe([4,.01,4]),
            gpuShadow:shadowLab.readVisibility([.9,.01,-1.2]), gpuLit:shadowLab.readVisibility([4,.01,4]),
            outside:shadowLab.probe([40,0,40])})''')
        assert probes['shadow']['expectedOccluded'] and probes['shadow']['visibility'] == 0, probes
        assert probes['lit']['visibility'] == 1 and probes['outside']['visibility'] == 1, probes
        assert probes['gpuShadow'][3] == probes['gpuLit'][3] == 255, probes
        assert probes['gpuShadow'][0] < 5 and probes['gpuLit'][0] > 250, probes
        for label in ['shadow', 'lit']:
            assert abs(probes[label]['stored'] - probes[label]['reference']) < .003, probes
        checks.append('GPU depth matches independent ray/triangle reference; receiver shader dark/lit; outside lit')
        page.screenshot(path=output / 'shadow-hard.png', full_page=True)

        slider(page, 'blocker', 3)
        moved = page.evaluate('shadowLab.probe([.9,.01,-1.2])')
        assert moved['visibility'] == 1, moved
        assert page.evaluate('shadowLab.readVisibility([.9,.01,-1.2])[0]') > 250
        checks.append('Moving occluder changes the same receiver from shadow to lit')
        slider(page, 'blocker', 0)
        slider(page, 'light', 90)
        light = page.evaluate('shadowLab.probe([.9,.01,-1.2])')
        assert light['visibility'] == 1, light
        assert page.evaluate('shadowLab.readVisibility([.9,.01,-1.2])[0]') > 250
        checks.append('Moving light changes the same receiver from shadow to lit')
        slider(page, 'light', -35)
        slider(page, 'bias', 0)
        slider(page, 'slope', 0)
        acne_without = page.evaluate('''() => {
            const result=[];
            for(let x=4;x<=6;x+=.5)for(let z=3;z<=6;z+=.5){
                const p=shadowLab.probe([x,.001,z]);
                if(!p.expectedOccluded)result.push(p.visibility);
            }
            return result;
        }''')
        if hardware:
            before = lit_ground_pixels(page)
        page.screenshot(path=output / 'shadow-bias-zero.png', full_page=True)
        slider(page, 'bias', .001)
        acne_with = page.evaluate('''() => {
            const result=[];
            for(let x=4;x<=6;x+=.5)for(let z=3;z<=6;z+=.5){
                const p=shadowLab.probe([x,.001,z]);
                if(!p.expectedOccluded)result.push(p.visibility);
            }
            return result;
        }''')
        assert len(acne_without) == len(acne_with) == 35
        assert all(v == 1 for v in acne_with) and any(v < 1 for v in acne_without), (acne_without, acne_with)
        if hardware:
            after = lit_ground_pixels(page)
            assert min(before) < 5 and min(after) > 250, (before, after)
            checks.append(f'Visible ground pixels in false shadow: {before.count(0)}/20 before, {after.count(0)}/20 after')
        assert page.evaluate('shadowLab.readVisibility([.9,.01,-1.2])[0]') < 5
        page.screenshot(path=output / 'shadow-bias-corrected.png', full_page=True)
        checks.append('Constant bias alone reduces self-shadowing while preserving a real shadow')
        slider(page, 'slope', .0015)
        slider(page, 'bias', .02)
        assert page.evaluate('shadowLab.snapshot().bias') == .02
        slider(page, 'bias', .001)
        for size in ['256', '512', '1024', '2048']:
            page.locator('#resolution').select_option(size)
            page.evaluate('shadowLab.render()')
            assert page.evaluate('shadowLab.snapshot().size') == int(size)
            result = page.evaluate('shadowLab.probe([.9,.01,-1.2])')
            assert result['visibility'] == 0 and abs(result['stored'] - result['reference']) < .004, result
        checks.append('All four map resolutions preserve known shadow and depth agreement')
        page.locator('#resolution').select_option('256')
        pcf, edge_pixels = {}, {}
        for radius in ['0', '1', '2']:
            page.locator('#filter').select_option(radius)
            page.evaluate('shadowLab.render()')
            pcf[radius] = page.evaluate('''() => {
                const values=[];
                for(let i=0;i<65;i++)values.push(shadowLab.probe([1.5+i*.025,.01,-1.2]).visibility);
                return values;
            }''')
            if hardware:
                edge_pixels[radius] = page.evaluate('''() => Array.from({length:65},
                    (_,i)=>{
                        const pixel=shadowLab.readVisibility([1.5+i*.025,.01,-1.2]);
                        if(pixel[3]!==255)throw Error('Invalid receiver read');
                        return pixel[0];
                    })''')
        assert set(pcf['0']) == {0, 1}, pcf['0']
        assert any(0 < v < 1 for v in pcf['1']) and any(0 < v < 1 for v in pcf['2']), pcf
        checks.append('PCF 3x3 and 5x5 generate partial visibility at a measured shadow edge')
        if hardware:
            assert set(edge_pixels['0']) == {0, 255}, edge_pixels['0']
            assert all(any(0 < v < 255 for v in edge_pixels[r]) for r in ('1', '2')), edge_pixels
            checks.append('Actual receiver pixel readback distinguishes hard and PCF edges')
        page.screenshot(path=output / 'shadow-pcf-256.png', full_page=True)
        page.locator('#shadow-enabled').uncheck()
        page.evaluate('shadowLab.render()')
        assert page.evaluate('shadowLab.readVisibility([.9,.01,-1.2])[0]') > 250
        page.locator('#shadow-enabled').check()
        checks.append('Disable switch removes shadow in actual receiver output')
        page.keyboard.press('F8')
        expect(page.locator('#depth-preview')).to_be_hidden()
        page.keyboard.press('F8')
        expect(page.locator('#depth-preview')).to_be_visible()
        page.locator('#animate-light').check()
        angle = page.evaluate('shadowLab.snapshot().light')
        page.wait_for_function('(a)=>Math.abs(shadowLab.snapshot().light-a)>1', arg=angle)
        page.get_by_role('button', name='重置实验台').click()
        assert page.evaluate('shadowLab.snapshot().size') == 1024
        page.locator('#filter').select_option('2')
        page.evaluate('shadowLab.render()')
        page.screenshot(path=output / 'shadow-lab.png', full_page=True)
        checks.append('F8 preview, animated light, reset, PCF controls run through the UI')

        result = page.evaluate('shadowLab.environment')
        if benchmark:
            for index in range(rounds):
                measurements = page.evaluate('shadowLab.experiment()')
                validate_measurements(measurements, hardware)
                name = 'experiment.json' if index == 0 else f'experiment-{index+1}.json'
                (output / name).write_text(json.dumps(measurements, indent=2, ensure_ascii=False), encoding='utf-8')
        page.set_viewport_size({'width': 390, 'height': 844})
        page.evaluate('shadowLab.render()')
        assert page.evaluate('document.documentElement.scrollWidth<=innerWidth')
        page.screenshot(path=output / 'shadow-mobile.png', full_page=True)
        checks.append('390 px mobile viewport has no horizontal overflow')
        browser.close()
    assert not errors, errors
    report = {'environment': result, 'checks': checks, 'probes': probes, 'movedOccluder': moved, 'movedLight': light,
              'depthPreview': depth, 'partialEdgeSamples': {k: sum(0 < v < 1 for v in vs) for k, vs in pcf.items()},
              'edgePixels': edge_pixels,
              'biasComparison': {'without': acne_without, 'with': acne_with}, 'errors': errors}
    (output / 'browser-results.json').write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding='utf-8')
    print(json.dumps({'passed': len(checks), 'errors': errors, 'environment': result}, ensure_ascii=False))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument('--dist', type=Path)
    source.add_argument('--url')
    parser.add_argument('--browser')
    parser.add_argument('--output', type=Path, default=Path('artifacts/shadow'))
    parser.add_argument('--benchmark', action='store_true')
    parser.add_argument('--rounds', type=int, default=1, help='Repeat the 12 benchmark settings in one session')
    parser.add_argument('--hardware', action='store_true', help='Use the browser GPU backend instead of forcing SwiftShader')
    args = parser.parse_args()
    if args.rounds < 1:
        parser.error('--rounds must be positive')
    if args.dist:
        with local_site(args.dist.resolve()) as url:
            run(url, args.browser, args.output, args.benchmark, args.hardware, args.rounds)
    else:
        run(args.url, args.browser, args.output, args.benchmark, args.hardware, args.rounds)
