"""Check the first-person entry, pointer lock, gestures and gait in desktop Chrome."""
import argparse
from contextlib import nullcontext
from pathlib import Path
from urllib.parse import urljoin
from playwright.sync_api import sync_playwright
from smoke_space_site import local_site


def exercise(url, browser_path, output):
    output.mkdir(exist_ok=True, parents=True)
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=browser_path, args=['--enable-unsafe-swiftshader'])
        page = browser.new_page(viewport={'width': 1280, 'height': 800}, device_scale_factor=1)
        errors = []
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.on('console', lambda e: errors.append(e.text) if e.type == 'error' else None)
        page.goto(urljoin(url, 'adventure.html?view=first&quality=balanced'), wait_until='domcontentloaded')
        page.locator('#begin').click(timeout=45000)
        page.wait_for_function('journey.art().hands && journey.art().locked')
        page.screenshot(path=output / 'first-person.png')
        page.mouse.move(565, 359)
        page.wait_for_timeout(400)
        start = page.evaluate('journey.art().forward')
        page.mouse.move(628, 405, steps=4)
        page.wait_for_function('(v)=>journey.art().forward[0]<v[0]-.04 && journey.art().forward[1]<v[1]-.03', arg=start)
        page.keyboard.press('Alt')
        page.wait_for_function('!journey.art().locked')
        yaw = page.evaluate('journey.snapshot().yaw')
        page.mouse.move(531, 330)
        assert page.evaluate('journey.snapshot().yaw') == yaw
        page.keyboard.press('Alt')
        page.wait_for_function('journey.art().locked')
        page.mouse.down()
        heading = page.evaluate('journey.snapshot().yaw')
        for x, y in [(721, 330), (531, 490), (721, 490)]:
            page.mouse.move(x, y, steps=6)
        page.mouse.up()
        assert page.evaluate('journey.snapshot().yaw') == heading
        page.wait_for_function('journey.snapshot().sky.wave===2 && journey.art().magic')
        assert '引雷' in page.locator('#sigil-output').inner_text()
        page.keyboard.down('k')
        page.keyboard.down('j')
        page.wait_for_function('journey.snapshot().sky.wave===3')
        page.keyboard.up('k')
        page.keyboard.up('j')
        page.keyboard.down('l')
        page.wait_for_function('journey.snapshot().chapter===2')
        page.keyboard.up('l')
        page.keyboard.down('w')
        page.wait_for_function('Math.abs(journey.art().camera[1]-1.74)>.016')
        page.keyboard.press('n')
        page.wait_for_function('!journey.art().bob && Math.abs(journey.art().camera[1]-1.74)<.0001')
        page.keyboard.up('w')
        page.keyboard.press('n')
        page.wait_for_function('journey.art().bob && Math.abs(journey.art().camera[1]-1.74)<.001')
        page.keyboard.press('Tab')
        page.wait_for_function('!journey.art().locked && !journey.art().hands && document.querySelector("dialog").open')
        page.get_by_role('button', name='继续旅程', exact=True).click()
        page.wait_for_function('journey.art().locked && journey.art().hands')
        page.keyboard.press('i')
        page.wait_for_function('!journey.art().locked && !journey.art().hands && journey.art().heroVisible')
        browser.close()
        assert not errors, errors
        print('First-person entry, two-axis mouse look, cursor release, drawing, spell, bob, menu and camera switch passed.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument('--dist', type=Path)
    source.add_argument('--url')
    parser.add_argument('--browser')
    parser.add_argument('--output', type=Path, default=Path('artifacts/first-person'))
    args = parser.parse_args()
    with local_site(args.dist.resolve()) if args.dist else nullcontext(args.url) as base:
        exercise(base, args.browser, args.output)
