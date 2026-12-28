"""Build portable Call AI release archives from an explicit file allowlist."""

# Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

import hashlib
import json
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SKILL = ROOT / "skills/call"
VERSION = "1.1.0"
RESOURCES = {
    "references/integration.md": "docs/AI.md",
    "references/installation.md": "docs/AI-INSTALLATION.md",
    "references/contract.md": "docs/SDK.md",
    "references/LEARN-CALL.md": "docs/LEARN-CALL.md",
    "references/HOW-IT-WORKS.md": "docs/HOW-IT-WORKS.md",
    "references/TRANSPORT.md": "docs/TRANSPORT.md",
    "references/VERSION-2024.md": "docs/VERSION-2024.md",
    "assets/UseCall.cs": "src/shared/UseCall.cs",
    "LICENSE": "LICENSE",
    "NOTICE.md": "NOTICE.md",
    "THIRD-PARTY-NOTICES.md": "THIRD-PARTY-NOTICES.md",
}
FILES = ("SKILL.md", *RESOURCES)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def archive(path, files):
    """Fixed ZIP metadata makes identical release inputs produce identical bytes."""
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as target:
        for name, data in sorted(files.items()):
            entry = zipfile.ZipInfo(name, (2026, 10, 8, 0, 0, 0))
            entry.compress_type = zipfile.ZIP_DEFLATED
            entry.external_attr = 0o100644 << 16
            target.writestr(entry, data)
    with zipfile.ZipFile(path) as result:
        assert result.testzip() is None
        assert set(result.namelist()) == set(files)
        for name, data in files.items():
            assert result.read(name) == data


def build():
    for destination, source in RESOURCES.items():
        path = SKILL / destination
        path.parent.mkdir(parents=True, exist_ok=True)
        data = (ROOT / source).read_bytes()
        if destination.startswith("references/") and source.endswith(".md"):
            text = data.decode("utf-8")
            for old, new in {
                "../examples/UseCall.cs": "../assets/UseCall.cs",
                "INSTALL.md": "installation.md", "AI-INSTALLATION.md": "installation.md",
                "AI.md": "integration.md", "SDK.md": "contract.md",
                "../src/shared/UseCall.cs": "../assets/UseCall.cs",
                "../dist/README.md": "installation.md",
                "../dist/4.3.200/": "installation.md",
                "../dist/5.1.100/": "installation.md",
                "../dist/5.2.100/": "installation.md",
            }.items():
                # Links can name a whole page or a section of it.
                for end in (")", "#"):
                    text = text.replace("](" + old + end, "](" + new + end)
            text = text.replace("`RestCore` and `ReadSignature` are private implementation Functions. Do not use them as consumer entry points.",
                                "Use only the five public entry points listed above.")
            data = text.encode("utf-8")
        path.write_bytes(data)
    contents = {name: (SKILL / name).read_bytes() for name in FILES}
    manifest = {
        "product": "Call",
        "skill": "call",
        "version": VERSION,
        "methodsContract": 1,
        "nativePackages": {
            path.relative_to(ROOT).as_posix(): digest(path.read_bytes())
            for path in sorted((ROOT / "dist").glob("*/*"))
            if path.suffix in (".efxj", ".baq")
        },
        "packageLanes": list(json.loads((ROOT / "src/package/lanes.json").read_text(encoding="utf-8"))),
        "copyright": "Copyright 2026 Simia LLC",
        "license": "Apache-2.0",
        "licenseStatus": "Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.",
        "files": {name: digest(data) for name, data in contents.items()},
    }
    contents["manifest.json"] = (json.dumps(manifest, indent=2) + "\n").encode()
    (SKILL / "manifest.json").write_bytes(contents["manifest.json"])
    output = ROOT / "ai"
    output.mkdir(parents=True, exist_ok=True)
    skill_files = {"call/" + name: data for name, data in contents.items()}
    archive(output / "Call-skill.zip", skill_files)
    # The kit holds the SDK guide only inside the skill, so its top-level pages link there.
    def kit_page(name):
        text = (ROOT / "docs" / name).read_text(encoding="utf-8")
        return text.replace("](SDK.md", "](call/references/contract.md").encode("utf-8")

    kit = {
        **skill_files,
        "README.md": (ROOT / "docs/AI-RELEASE.md").read_bytes(),
        "AI-INTEGRATION.md": kit_page("AI.md"),
        "AI-INSTALLATION.md": kit_page("AI-INSTALLATION.md"),
        "LICENSE": (ROOT / "LICENSE").read_bytes(),
        "NOTICE.md": (ROOT / "NOTICE.md").read_bytes(),
        "THIRD-PARTY-NOTICES.md": (ROOT / "THIRD-PARTY-NOTICES.md").read_bytes(),
    }
    archive(output / "Call-AI-Kit.zip", kit)
    result = {
        "version": manifest["version"],
        "files": {
            path.name: digest(path.read_bytes())
            for path in (output / "Call-skill.zip", output / "Call-AI-Kit.zip")
        },
        "skillFiles": len(skill_files),
        "kitFiles": len(kit),
    }
    (output / "manifest.json").write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    build()
