"""Real WebGL depth + receiver validation; serve built files under the Pages prefix."""
import argparse
import json
from pathlib import Path
from playwright.sync_api import expect, sync_playwright
from smoke_space_site import local_site


def slider(page, name, value):
    page.locator('#' + name).evaluate("(e,v)=>{e.value=v;e.dispatchEvent(new Event('input',{bubbles:true}));}", str(value))
    page.evaluate('window.shadowLab.render()')


def run(url, browser_path, output, benchmark):
    output.mkdir(parents=True, exist_ok=True)
    errors, checks = [], []
    with sync_playwright() as p:
        browser = p.chromium.launch(
            executable_path=browser_path,
            headless=True,
            args=['--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
        )
        page = browser.new_page(viewport={'width': 1440, 'height': 1000}, device_scale_factor=1)
        page.on('pageerror', lambda error: errors.append(str(error)))
        page.on('console', lambda msg: errors.append(msg.text) if msg.type == 'error' else None)
        response = page.goto(url + 'shadow-lab.html', wait_until='domcontentloaded')
        assert response and response.ok
        expect(page.locator('#shadow-app')).to_have_attribute('data-ready', 'true', timeout=30_000)
        assert page.evaluate('shadowLab.snapshot().nativeShadows') is False
        checks.append('Three.js engine shadows disabled')

        page.locator('#filter').select_option('0')
        page.evaluate('shadowLab.render()')
        probes = page.evaluate('''() => ({
            shadow:shadowLab.probe([.9,.01,-1.2]), lit:shadowLab.probe([4,.01,4]),
            gpuShadow:shadowLab.readVisibility([.9,.01,-1.2]), gpuLit:shadowLab.readVisibility([4,.01,4]),
            outside:shadowLab.probe([40,0,40])})''')
        assert probes['shadow']['expectedOccluded'] and probes['shadow']['visibility'] == 0, probes
        assert probes['lit']['visibility'] == 1 and probes['outside']['visibility'] == 1, probes
        assert probes['gpuShadow'][0] < 5 and probes['gpuLit'][0] > 250, probes
        for label in ['shadow', 'lit']:
            assert abs(probes[label]['stored'] - probes[label]['reference']) < .003, probes
        checks.append('GPU depth matches independent ray/triangle reference; receiver shader dark/lit; outside lit')
        page.screenshot(path=output / 'shadow-hard.png', full_page=True)

        slider(page, 'blocker', 3)
        moved = page.evaluate('shadowLab.probe([.9,.01,-1.2])')
        assert moved['visibility'] == 1, moved
        checks.append('Moving occluder changes the same receiver from shadow to lit')
        slider(page, 'blocker', 0)
        slider(page, 'light', 90)
        light = page.evaluate('shadowLab.probe([.9,.01,-1.2])')
        assert light['visibility'] == 1, light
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
        page.screenshot(path=output / 'shadow-bias-zero.png', full_page=True)
        slider(page, 'bias', .001)
        slider(page, 'slope', .0015)
        acne_with = page.evaluate('''() => {
            const result=[];
            for(let x=4;x<=6;x+=.5)for(let z=3;z<=6;z+=.5){
                const p=shadowLab.probe([x,.001,z]);
                if(!p.expectedOccluded)result.push(p.visibility);
            }
            return result;
        }''')
        assert sum(v < 1 for v in acne_with) < sum(v < 1 for v in acne_without), (acne_without, acne_with)
        page.screenshot(path=output / 'shadow-bias-corrected.png', full_page=True)
        checks.append('Bias reduces false self-shadowing on geometrically unoccluded ground samples')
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
        pcf = {}
        for radius in ['0', '1', '2']:
            page.locator('#filter').select_option(radius)
            page.evaluate('shadowLab.render()')
            pcf[radius] = page.evaluate('''() => {
                const values=[];
                for(let x=.5;x<2.1;x+=.02)values.push(shadowLab.probe([x,.01,-1.2]).visibility);
                return values;
            }''')
        assert all(v in [0, 1] for v in pcf['0']), pcf['0']
        assert any(0 < v < 1 for v in pcf['1']) and any(0 < v < 1 for v in pcf['2']), pcf
        checks.append('PCF 3x3 and 5x5 generate partial visibility at a measured shadow edge')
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
            measurements = page.evaluate('shadowLab.experiment()')
            (output / 'experiment.json').write_text(json.dumps(measurements, indent=2, ensure_ascii=False), encoding='utf-8')
        page.set_viewport_size({'width': 390, 'height': 844})
        page.evaluate('shadowLab.render()')
        assert page.evaluate('document.documentElement.scrollWidth<=innerWidth')
        page.screenshot(path=output / 'shadow-mobile.png', full_page=True)
        checks.append('390 px mobile viewport has no horizontal overflow')
        browser.close()
    assert not errors, errors
    report = {'environment': result, 'checks': checks, 'probes': probes, 'movedOccluder': moved, 'movedLight': light,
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
    args = parser.parse_args()
    if args.dist:
        with local_site(args.dist.resolve()) as url:
            run(url, args.browser, args.output, args.benchmark)
    else:
        run(args.url, args.browser, args.output, args.benchmark)
