"""Create stable initial Unity GUIDs; preserve metadata already in the project."""
from pathlib import Path
from uuid import NAMESPACE_URL, uuid5

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "code" / "Assets"


def sync():
    count = 0
    for path in sorted(ASSETS.rglob("*")):
        if path.suffix == ".meta":
            continue
        meta = path.with_name(path.name + ".meta")
        if meta.exists():
            continue
        relative = path.relative_to(ROOT).as_posix()
        guid = uuid5(NAMESPACE_URL, "realm-of-ink/" + relative).hex
        data = "fileFormatVersion: 2\nguid: " + guid + "\n"
        if path.is_dir():
            data += "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
        elif path.suffix == ".cs":
            data += "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n"
        elif path.suffix == ".asmdef":
            data += "AssemblyDefinitionImporter:\n  externalObjects: {}\n"
        elif path.suffix == ".shader":
            data += "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n"
        elif path.suffix == ".hlsl":
            data += "ShaderIncludeImporter:\n  externalObjects: {}\n"
        else:
            data += "DefaultImporter:\n  externalObjects: {}\n"
        meta.write_text(data, encoding="utf-8", newline="\n")
        count += 1
    print(f"Created {count} metadata files; existing GUIDs preserved.")


if __name__ == "__main__":
    sync()
