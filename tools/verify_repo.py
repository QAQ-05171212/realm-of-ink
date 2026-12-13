"""Check project layout, assembly graph, metadata, and public source hygiene."""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "code/Assets"
GENERATED_DIRS = {"bin", "obj", "library", "temp", "logs", "usersettings", "__pycache__"}


def verify():
    required = [
        "README.md", "AGENTS.md", "docs/ARCHITECTURE.md", "docs/CONTRACTS.md",
        "docs/TEAM.md", "docs/STATUS.md", "docs/ENVIRONMENT.md", "docs/ACCEPTANCE.md",
        "code/ProjectSettings/ProjectVersion.txt", "code/Packages/manifest.json",
        "code/Assets/RealmOfInk/Shared/GameContracts.cs",
        "code/Assets/RealmOfInk/Spatial/Math/SpaceMath.cs",
        "code/Assets/RealmOfInk/Spatial/Math/RayPicker.cs",
        "code/Assets/RealmOfInk/Editor/ProjectBootstrap.cs",
        "code/Assets/RealmOfInk/Editor/ProjectBuild.cs",
        "tools/SpaceTests/SpaceTests.csproj", "tools/unity.ps1",
    ]
    for name in required:
        if not (ROOT / name).is_file():
            raise ValueError("Missing required file: " + name)
    manifest = json.loads((ROOT / "code/Packages/manifest.json").read_text(encoding="utf-8"))
    assert manifest["dependencies"]["com.unity.render-pipelines.universal"] == "17.0.4"
    assert manifest["dependencies"]["com.unity.test-framework"] == "1.4.6"
    guids = {}
    for path in sorted(ASSETS.rglob("*")):
        if path.suffix == ".meta":
            owner = path.with_name(path.name[:-5])
            if not owner.exists():
                raise ValueError("Orphan metadata: " + str(path.relative_to(ROOT)))
            match = re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(encoding="utf-8"), re.M)
            if not match or match[1] in guids:
                raise ValueError("Invalid or duplicate GUID: " + str(path.relative_to(ROOT)))
            guids[match[1]] = path
        elif not path.with_name(path.name + ".meta").is_file():
            raise ValueError("Missing metadata: " + str(path.relative_to(ROOT)))
    assemblies = {}
    for path in sorted(ASSETS.rglob("*.asmdef")):
        record = json.loads(path.read_text(encoding="utf-8"))
        name = record["name"]
        if name in assemblies:
            raise ValueError("Duplicate assembly: " + name)
        assemblies[name] = record.get("references", [])
    done, visiting = set(), set()

    def visit(name):
        if name in visiting:
            raise ValueError("Assembly dependency cycle: " + name)
        if name in done:
            return
        visiting.add(name)
        for dependency in assemblies[name]:
            if dependency in assemblies:
                visit(dependency)
            elif not dependency.startswith("Unity."):
                raise ValueError("Unresolved assembly: " + dependency)
        visiting.remove(name)
        done.add(name)

    for name in assemblies:
        visit(name)
    source_roots = [ASSETS, ROOT / "code/Packages", ROOT / "code/ProjectSettings",
                    ROOT / "docs", ROOT / "tools", ROOT / ".github"]
    for base in source_roots:
        for path in base.rglob("*"):
            if path.suffix not in {".cs", ".md", ".json", ".yml", ".yaml", ".ps1", ".py", ".asmdef"}:
                continue
            if any(part.lower() in GENERATED_DIRS for part in path.relative_to(base).parts[:-1]):
                continue
            content = path.read_text(encoding="utf-8-sig")
            if re.search(r"gh[pousr]_" + r"[A-Za-z0-9]{30,}|C:[\\/]Users[\\/]", content):
                raise ValueError("Review private material in " + str(path.relative_to(ROOT)))
    print(f"Project checks passed: {len(required)} required files, {len(guids)} GUIDs, {len(assemblies)} assemblies.")


if __name__ == "__main__":
    verify()
