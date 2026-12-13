"""Validate a real uncompressed Unity WebGL output before uploading it."""
import argparse
from pathlib import Path


def verify(root):
    root = root.resolve()
    index = root / "index.html"
    if not index.is_file() or "createUnityInstance" not in index.read_text(encoding="utf-8"):
        raise ValueError("Unity WebGL index.html is required")
    for suffix in [".loader.js", ".framework.js", ".data", ".wasm"]:
        files = list((root / "Build").glob("*" + suffix))
        if not files or any(path.stat().st_size == 0 for path in files):
            raise ValueError("Missing WebGL payload: " + suffix)
        if suffix == ".wasm":
            for path in files:
                with path.open("rb") as stream:
                    if stream.read(4) != b"\x00asm":
                        raise ValueError("Invalid WebAssembly header")
    print("WebGL payload verified:", sum(p.stat().st_size for p in root.rglob("*") if p.is_file()), "bytes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("path", type=Path)
    verify(parser.parse_args().path)
