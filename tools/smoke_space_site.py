"""Check the 01 browser lab through the same controls a visitor uses."""
import argparse
from contextlib import contextmanager
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread
from urllib.parse import urljoin

from playwright.sync_api import expect, sync_playwright
from smoke_webgl import PREFIX, ProjectServer


@contextmanager
def local_site(root):
    handler = partial(ProjectServer, directory=root)
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
        thread = Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            yield f"http://127.0.0.1:{server.server_port}{PREFIX}"
        finally:
            server.shutdown()
            thread.join()


def visit_courtyard(page, url, screenshot):
    response = page.goto(url, wait_until="domcontentloaded", timeout=30_000)
    assert response and response.ok, f"Courtyard failed to load: {response}"
    game = page.locator("#game")
    expect(game).to_have_attribute("data-ready", "true", timeout=30_000)
    page.get_by_role("button", name="进入庭院").click()
    expect(game).to_have_attribute("data-stage", "approach")
    page.keyboard.press("e")
    expect(game).to_have_attribute("data-stage", "approach")
    previous = game.get_attribute("data-yaw")
    page.mouse.move(690, 440)
    page.mouse.down()
    page.mouse.move(765, 452, steps=6)
    page.mouse.up()
    assert game.get_attribute("data-yaw") != previous
    page.get_by_role("button", name="重玩").click()
    page.keyboard.down("w")
    try:
        expect(game).to_have_attribute("data-stage", "seal-in-reach", timeout=20_000)
    finally:
        page.keyboard.up("w")
    marker = page.locator("#seal-label")
    expect(marker).to_be_visible()
    # The label is drawn above the plate. Its CSS anchor is the plate itself.
    point = marker.evaluate("""label => {
        const canvas = document.querySelector('#courtyard').getBoundingClientRect();
        return {
            x: canvas.left + canvas.width * parseFloat(label.style.left) / 100,
            y: canvas.top + canvas.height * parseFloat(label.style.top) / 100
        };
    }""")
    page.mouse.click(point["x"], point["y"])
    expect(game).to_have_attribute("data-stage", "seal-active")
    page.keyboard.press("r")
    expect(game).to_have_attribute("data-stage", "route-open", timeout=18_000)
    if screenshot:
        screenshot.parent.mkdir(parents=True, exist_ok=True)
        page.screenshot(path=screenshot)
    page.keyboard.down("w")
    try:
        expect(game).to_have_attribute("data-stage", "complete", timeout=30_000)
    finally:
        page.keyboard.up("w")
    expect(page.get_by_role("heading", name="穿过庭院")).to_be_visible()
    page.get_by_role("button", name="再次入园").click()
    expect(game).to_have_attribute("data-stage", "approach")
    print("Courtyard cleared and restarted. Tested orbit, reach, clicking, world switch and exit.")


def run(url, browser_path, screenshot, game_screenshot):
    errors = []
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(
            executable_path=browser_path,
            args=["--use-angle=swiftshader", "--enable-unsafe-swiftshader"],
        )
        page = browser.new_page(viewport={"width": 1440, "height": 900}, device_scale_factor=1)
        page.set_default_timeout(15_000)
        page.on("pageerror", lambda error: errors.append(str(error)))
        page.on("console", lambda message: errors.append(message.text) if message.type == "error" else None)
        visit_courtyard(page, urljoin(url, 'courtyard.html'), game_screenshot)
        response = page.goto(urljoin(url, "space-lab.html"), wait_until="domcontentloaded", timeout=30_000)
        assert response and response.ok, f"Page failed to load: {response}"
        app = page.locator("#app")
        expect(app).to_have_attribute("data-ready", "true", timeout=30_000)
        expect(page.locator("#space")).to_be_visible()
        expect(app).to_have_attribute("data-mode", "perspective")
        initial = page.locator("#point").inner_text()
        page.mouse.click(765, 493)
        expect(app).to_have_attribute("data-picks", "1")
        assert page.locator("#point").inner_text() != initial
        assert float(app.get_attribute("data-pixel-error")) < 0.01
        page.get_by_role("button", name="正交", exact=True).click()
        expect(app).to_have_attribute("data-mode", "orthographic")
        page.mouse.click(680, 490)
        expect(app).to_have_attribute("data-picks", "2")
        assert float(app.get_attribute("data-pixel-error")) < 0.01
        before = app.get_attribute("data-orbit")
        page.mouse.move(725, 480)
        page.mouse.down()
        page.mouse.move(840, 495, steps=9)
        page.mouse.up()
        assert app.get_attribute("data-orbit") != before
        button = page.get_by_role("button", name="参考视锥")
        button.click()
        expect(button).to_have_attribute("aria-pressed", "false")
        button.click()
        expect(button).to_have_attribute("aria-pressed", "true")
        page.get_by_role("button", name="重置").click()
        expect(app).to_have_attribute("data-mode", "perspective")
        expect(app).to_have_attribute("data-picks", "0")
        if screenshot:
            screenshot.parent.mkdir(parents=True, exist_ok=True)
            page.screenshot(path=screenshot)
        browser.close()
    assert not errors, "Browser errors: " + " | ".join(errors)
    print("SpaceLab loaded; tested perspective, orthographic, two picks, orbit, frustum toggle and reset.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument("--dist", type=Path)
    source.add_argument("--url")
    parser.add_argument("--browser")
    parser.add_argument("--screenshot", type=Path)
    parser.add_argument("--game-screenshot", type=Path)
    args = parser.parse_args()
    if args.dist:
        with local_site(args.dist.resolve()) as url:
            run(url, args.browser, args.screenshot, args.game_screenshot)
    else:
        run(args.url, args.browser, args.screenshot, args.game_screenshot)
