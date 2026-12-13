"""Start the exported Unity player under the GitHub Pages project prefix."""
import argparse
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from verify_webgl import verify

PREFIX = "/realm-of-ink/"


class ProjectServer(SimpleHTTPRequestHandler):
    extensions_map = dict(SimpleHTTPRequestHandler.extensions_map, **{".wasm": "application/wasm"})

    def send_head(self):
        if not self.path.startswith(PREFIX):
            self.send_error(404)
            return None
        self.path = "/" + self.path[len(PREFIX):]
        return super().send_head()

    def log_message(self, *args):
        pass


def smoke(root):
    verify(root)
    from playwright.sync_api import sync_playwright

    handler = partial(ProjectServer, directory=root)
    errors = []
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
        worker = Thread(target=server.serve_forever, daemon=True)
        worker.start()
        url = f"http://127.0.0.1:{server.server_port}{PREFIX}"
        try:
            with sync_playwright() as playwright:
                browser = playwright.chromium.launch(args=["--enable-unsafe-swiftshader"])
                page = browser.new_page(viewport={"width": 1280, "height": 900})
                page.on("pageerror", lambda error: errors.append(str(error)))
                page.on("console", lambda msg: errors.append(msg.text) if msg.type == "error" else None)
                page.on("response", lambda resp: errors.append(f"HTTP {resp.status}: {resp.url}")
                        if resp.url.startswith(url) and resp.status >= 400 else None)

                def dismiss(dialog):
                    errors.append(dialog.message)
                    dialog.dismiss()

                page.on("dialog", dismiss)
                try:
                    with page.expect_console_message(
                        lambda msg: "Realm of Ink: MainGame ready." in msg.text, timeout=120_000
                    ):
                        page.goto(url, wait_until="domcontentloaded")
                    page.locator("#unity-canvas").wait_for(state="visible")
                    page.screenshot(path="artifacts/WebGL-startup.png")
                except Exception as exc:
                    raise RuntimeError("WebGL startup failed. Browser messages: " + " | ".join(errors)) from exc
                finally:
                    browser.close()
        finally:
            server.shutdown()
            worker.join()
    if errors:
        raise RuntimeError(" | ".join(errors))
    print(f"Unity MainGame started in Chromium under {PREFIX}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("path", type=Path)
    smoke(parser.parse_args().path.resolve())
