"""Play the journey using keys, buttons and actual projected target clicks."""
import argparse
import json
import math
import time
from pathlib import Path
from urllib.parse import urljoin

from playwright.sync_api import expect, sync_playwright
from smoke_space_site import local_site


def run(url, browser_path, output, full, native_gpu=False, quality='performance', awakening=False):
    output.mkdir(parents=True, exist_ok=True)
    errors, checks = [], []
    started_at = time.monotonic()
    with sync_playwright() as p:
        browser_args = ['--enable-unsafe-swiftshader'] if native_gpu else ['--use-angle=swiftshader', '--enable-unsafe-swiftshader']
        browser = p.chromium.launch(executable_path=browser_path, args=browser_args)
        page = browser.new_page(viewport={'width': 1280, 'height': 800} if native_gpu else {'width': 960, 'height': 600}, device_scale_factor=1)
        page.set_default_timeout(20_000)
        page.on('pageerror', lambda e: (errors.append(str(e)), print('Page error:', str(e), flush=True)))
        page.on('console', lambda m: (errors.append(m.text), print('Console error:', m.text, flush=True)) if m.type == 'error' else None)
        response = page.goto(urljoin(url, 'adventure.html?quality='+quality), wait_until='domcontentloaded')
        assert response and response.ok
        expect(page.locator('#journey')).to_have_attribute('data-ready', 'true', timeout=40_000)
        page.screenshot(path=output / 'cover.png')
        held = set()

        def snapshot():
            return page.evaluate('journey.snapshot()')

        def hold(wanted):
            nonlocal held
            for key in held - wanted:
                page.keyboard.up(key)
            for key in wanted - held:
                page.keyboard.down(key)
            held = wanted

        def walk(x, z, tolerance=.65, encounter=False):
            deadline = time.monotonic() + 35
            while time.monotonic() < deadline:
                s = snapshot()
                if s['won'] or (encounter and s['fight'] is not None):
                    hold(set())
                    return
                dx, dz = x - s['x'], z - s['z']
                if math.hypot(dx, dz) <= tolerance:
                    hold(set())
                    return
                forward = dx * math.sin(s['yaw']) + dz * math.cos(s['yaw'])
                left = dx * math.cos(s['yaw']) - dz * math.sin(s['yaw'])
                keys = {'Shift'}
                if abs(forward) > .3: keys.add('w' if forward > 0 else 's')
                if abs(left) > .3: keys.add('a' if left > 0 else 'd')
                hold(keys)
                page.wait_for_timeout(90)
            hold(set())
            raise AssertionError(('Walking blocked', x, z, snapshot()))

        def use_close(title):
            page.keyboard.press('e')
            expect(page.get_by_role('heading', name=title, exact=True)).to_be_visible()
            page.get_by_role('button', name='继续旅程', exact=True).click()

        def flip(ink):
            if snapshot()['ink'] != ink:
                page.keyboard.press('r')
                page.wait_for_function('(ink)=>journey.snapshot().ink===ink && !journey.snapshot().transition',arg=ink,timeout=12_000)

        page.get_by_role('button', name='启程入园', exact=True).click()
        if awakening:
            def eye_view(label):
                page.keyboard.press('i')
                page.wait_for_function('journey.art().fov===75 && !journey.art().heroVisible')
                pos=page.evaluate('journey.art().camera')
                st=snapshot()
                assert abs(pos[0]-st['x'])<.1 and abs(pos[1]-1.74-st['height'])<.1
                page.screenshot(path=output / (label+'-eye.png'))
                assert page.evaluate('journey.art().hands')
                if label=='entry':
                    page.mouse.move(461,310)
                    page.wait_for_timeout(500)
                    before=page.evaluate('journey.art()')
                    page.mouse.move(536,346,steps=3)
                    page.wait_for_function('(v)=>journey.art().forward[0]<v[0]-.05 && journey.art().forward[1]<v[1]-.025',arg=before['forward'])
                    page.mouse.move(461,310,steps=3)
                    page.keyboard.press('n')
                    assert not page.evaluate('journey.art().bob')
                    page.keyboard.press('n')
                    checks.append('Mouse turns the eye camera on two axes without dragging, and N toggles bob')
                page.keyboard.press('i')
                page.wait_for_function('journey.art().fov<60 && journey.art().heroVisible && !journey.art().hands && !journey.art().locked')
            eye_view('entry')
            page.screenshot(path=output / 'campus.png')
            for j,(x,y) in enumerate([(0,0),(1,0),(0,1),(1,1)]):
                page.mouse.move(396+152*x,235+137*y,steps=1 if j==0 else 4)
                if j==0: page.mouse.down()
            page.mouse.up()
            page.wait_for_function('journey.snapshot().sky.wave===2')
            assert '引雷' in page.locator('#sigil-output').inner_text()
            checks.append('MLP classified a real pointer stroke and activated the first wave')
            hold({'k','j'})
            page.wait_for_function('journey.snapshot().sky.wave===3')
            hold({'l'})
            page.wait_for_function('journey.snapshot().chapter===2')
            hold(set())
            page.screenshot(path=output / 'dragon.png')
            assert not snapshot()['collected']
            checks.append('Three waves sealed with a gesture, real keyboard input and no pages')
            walk(0,14)
            page.keyboard.press('b')
            board=page.locator('.sketch-board')
            expect(board).to_be_visible()
            rect=board.bounding_box()
            def draw(arc):
                for i in range(33):
                    x=.06+.88*i/32
                    y=.84-arc*math.sin(math.pi*i/32)
                    page.mouse.move(rect['x']+x*rect['width'],rect['y']+y*rect['height'])
                    if i==0: page.mouse.down()
                page.mouse.up()
            draw(0)
            expect(board).to_be_visible()
            draw(.7)
            page.wait_for_function('journey.snapshot().height>4')
            page.screenshot(path=output / 'flight.png')
            page.keyboard.press('i')
            page.wait_for_function('!journey.art().heroVisible && journey.art().camera[1]>5')
            page.screenshot(path=output / 'flight-eye.png')
            page.keyboard.press('i')
            page.wait_for_function('journey.snapshot().chapter===3',timeout=45_000)
            assert snapshot()['samples']>=3 and snapshot()['graph']
            page.keyboard.press('h')
            page.wait_for_function('journey.snapshot().pencil')
            page.screenshot(path=output / 'pencil.png')
            page.keyboard.press('h')
            page.keyboard.press('g')
            assert not snapshot()['pencil'] and not snapshot()['graph']
            checks.append('Flat stroke rejected, freehand mesh flight, live geometry panel and pencil rendering')
            page.reload(wait_until='domcontentloaded')
            expect(page.locator('#journey')).to_have_attribute('data-ready', 'true', timeout=40_000)
            page.locator('#continue').click()
            assert snapshot()['chapter']==3 and not snapshot()['collected']
            checks.append('Restores no-page awakening checkpoint')
        else:
            walk(-6.5, -4)
            use_close('博学')
            assert snapshot()['collected'] == ['learn']
            page.screenshot(path=output / 'exploration.png')
            checks.append('Actual movement and reachable page interaction')
            print(checks[-1], flush=True)

            # The real localStorage slot is written by the game, not injected by the test.
            page.reload(wait_until='domcontentloaded')
            expect(page.locator('#journey')).to_have_attribute('data-ready', 'true', timeout=40_000)
            page.get_by_role('button', name='续上旅程', exact=True).click()
            assert snapshot()['collected'] == ['learn']
            checks.append('Reload and Continue preserve legitimately collected progress')

            walk(6.5, 2)
            assert snapshot()['collected'] == ['learn']
            flip(True)
            use_close('慎思')
            flip(False)
            walk(-6.5, 8)
            use_close('笃行')
            walk(7, 9)
            use_close('木棉花签')
            walk(0, 9.4)
            page.keyboard.press('e')
            expect(page.get_by_role('heading', name='归卷铜印', exact=True)).to_be_visible()
            for label in ['笃行', '慎思', '博学']:
                page.get_by_role('button', name=label, exact=True).click()
            assert snapshot()['ritual'] is False
            for label in ['博学', '慎思', '笃行']:
                page.get_by_role('button', name=label, exact=True).click()
            assert snapshot()['ritual'] and snapshot()['chapter'] == 2
            checks.append('Three world-specific pages; incorrect ritual rejected; correct order opens first gate')
            print(checks[-1], flush=True)

            walk(0, 14)
            walk(7, 16)
            use_close('岭南青瓦')
            flip(True)
            walk(-6.5, 22)
            page.keyboard.press('e')
            assert snapshot()['lamps'] == ['ink-lamp']
            flip(False)
            walk(6.5, 30)
            page.keyboard.press('e')
            assert len(snapshot()['lamps']) == 2
            page.screenshot(path=output / 'world-maze.png')
            walk(6.5, 35)
            walk(0, 36)
        walk(0, 40)
        walk(-7, 43)
        use_close('山河笔札')
        walk(0, 44)
        page.keyboard.press('e')
        assert snapshot()['observing']
        expect(page.locator('#journey')).to_have_attribute('data-state', 'observing')
        if not awakening:
            checks.append('Traverse the two-world maze and light both realm-dependent lanterns')
            print(checks[-1], flush=True)

        def hit(label):
            target = next(t for t in page.evaluate('journey.targets()') if t['id'] == label)
            page.mouse.click(target['x'], target['y'])
            page.wait_for_timeout(150)

        hit('earth')
        assert snapshot()['alignment'] == 0
        hit('sky')
        assert snapshot()['alignment'] == 1
        page.keyboard.press('p')
        expect(page.locator('#projection-button')).to_have_text('P 切为透视')
        assert snapshot()['projection'] == 'orthographic'
        hit('earth')
        assert snapshot()['alignment'] == 2
        page.keyboard.press('p')
        expect(page.locator('#projection-button')).to_have_text('P 切为正交')
        hit('human')
        assert snapshot()['calibrated'] and snapshot()['chapter'] == 4, snapshot()
        checks.append('01 ray picking and both projections solve the actual three-target observation puzzle')
        print(checks[-1], flush=True)
        page.screenshot(path=output / 'observation.png')

        page.keyboard.press('Escape')
        expect(page.get_by_role('heading', name='暂歇片刻', exact=True)).to_be_visible()
        paused = snapshot()['elapsed']
        page.wait_for_timeout(450)
        assert snapshot()['elapsed'] == paused
        page.get_by_role('button', name='继续旅程', exact=True).click()
        checks.append('Pause freezes gameplay and elapsed time')

        if full:
            walk(0, 58, encounter=True)
            expect(page.locator('#dialog-title')).to_have_text('红棉试炼')
            page.get_by_role('button', name='执笔应战', exact=True).click()
            page.screenshot(path=output / 'combat.png')
            if awakening:
                eye_view('battle')
                checks.append('First-person eye height, hidden avatar and restored chase camera in exploration, flight and battle')
            expect(page.get_by_role('button', name='重返试炼', exact=True)).to_be_visible(timeout=55_000)
            page.get_by_role('button', name='重返试炼', exact=True).click()
            assert snapshot()['calibrated'] and snapshot()['losses'] == 1
            checks.append('Losing the real encounter offers retry and preserves all chapter puzzles')
            print(checks[-1], flush=True)
            walk(0, 58, encounter=True)
            deadline = time.monotonic() + 90
            last_warn, second = False, False
            while time.monotonic() < deadline:
                s = snapshot()
                f = s['fight']
                assert f and f['hp'] > 0, s
                if f['health'] <= 0:
                    hold(set())
                    break
                if f['second'] and not second:
                    second = True
                    page.keyboard.press('4')
                    page.screenshot(path=output / 'combat-phase-two.png')
                dx, dz = f['boss']['x'] - f['player']['x'], f['boss']['z'] - f['player']['z']
                if awakening and f['state']!='Transform':
                    if f['spirit']>=100: page.keyboard.press('l')
                    elif f['state']=='Warn' and f['warning']-f['clock']<.33 or math.hypot(dx,dz)>4: page.keyboard.press('k')
                desired = {'j'}
                if math.hypot(dx, dz) > 2.7:
                    fw = dx * math.sin(s['yaw']) + dz * math.cos(s['yaw'])
                    left = dx * math.cos(s['yaw']) - dz * math.sin(s['yaw'])
                    if abs(fw) > .2: desired.add('w' if fw > 0 else 's')
                    if abs(left) > .2: desired.add('a' if left > 0 else 'd')
                hold(desired)
                warning = f['state'] == 'Warn'
                if warning and not last_warn:
                    page.keyboard.press('x')
                last_warn = warning
                page.wait_for_timeout(100)
            else:
                raise AssertionError(('Fight did not finish', snapshot()))
            assert second and snapshot()['chapter'] == 5
            walk(0, 79)
            assert snapshot()['won'], snapshot()
            expect(page.locator('#dialog-title')).to_have_text('万象归元')
            page.screenshot(path=output / 'completed.png')
            assert snapshot()['won']
            checks.append('Physical combat inputs clear both 06 phases, unlock the exit and reach the epilogue')
            print(checks[-1], flush=True)
            page.get_by_role('button', name='再游康园', exact=True).click()
            assert snapshot()['chapter'] == 1 and not snapshot()['collected']
            checks.append('Replay resets the complete journey')

        hold(set())
        page.set_viewport_size({'width': 390, 'height': 844})
        page.wait_for_timeout(300)
        assert page.evaluate('document.documentElement.scrollWidth <= innerWidth')
        expect(page.get_by_role('button', name='前进', exact=True)).to_be_visible()
        page.screenshot(path=output / 'mobile.png')
        checks.append('390 px viewport fits the HUD and exposes touch movement controls')
        final = snapshot()
        browser.close()
    assert not errors, errors
    report = {'checks': checks, 'errors': errors, 'fullJourney': full, 'wallSeconds': time.monotonic()-started_at, 'quality': quality, 'nativeGpuRequested': native_gpu, 'final': final}
    (output / 'results.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps({'passed': len(checks), 'errors': errors, 'fullJourney': full}, ensure_ascii=False), flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument('--dist', type=Path)
    source.add_argument('--url')
    parser.add_argument('--browser')
    parser.add_argument('--output', type=Path, default=Path('artifacts/adventure'))
    parser.add_argument('--full', action='store_true')
    parser.add_argument('--native-gpu', action='store_true')
    parser.add_argument('--quality', choices=['performance','balanced','cinematic'], default='performance')
    parser.add_argument('--awakening',action='store_true')
    args = parser.parse_args()
    if args.dist:
        with local_site(args.dist.resolve()) as url:
            run(url, args.browser, args.output, args.full, args.native_gpu, args.quality, args.awakening)
    else:
        run(args.url, args.browser, args.output, args.full, args.native_gpu, args.quality, args.awakening)
