"""Check the published source snapshot and inline local Markdown links."""

import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import sys
from urllib.parse import unquote, urlsplit


ROOT = Path(__file__).resolve().parents[2]


def check_sources(root):
    errors = []
    try:
        manifest = json.loads((root / "Docs/source-manifest.json").read_text(encoding="utf-8"))
        entries = manifest["files"]
        if not isinstance(entries, list):
            raise ValueError("files must be a list")
        if manifest["source_file_count"] != len(entries):
            errors.append("Source manifest file count does not match its entries.")
        listed = set()
        for entry in entries:
            name = entry["path"]
            relative = PurePosixPath(name)
            if (not name.startswith("Source/Assets/") or ".." in relative.parts
                    or "\\" in name or relative.as_posix() != name):
                errors.append(f"Invalid source path: {name}")
                continue
            if name in listed:
                errors.append(f"Duplicate source entry: {name}")
            listed.add(name)
            source = root / name
            if not source.resolve().is_relative_to(root):
                errors.append(f"Source path escapes the repository: {name}")
            elif not source.is_file():
                errors.append(f"Missing source file: {name}")
            elif hashlib.sha256(source.read_bytes()).hexdigest() != entry["sha256"]:
                errors.append(f"Source hash mismatch: {name}")
        actual = {
            file.relative_to(root).as_posix()
            for file in (root / "Source/Assets").rglob("*") if file.is_file()
        }
        for name in sorted(actual - listed):
            errors.append(f"Source file missing from manifest: {name}")
    except (OSError, ValueError, KeyError, TypeError) as error:
        errors.append(f"Invalid source manifest: {error}")
    return errors


def check_links(root):
    errors = []
    # The repository uses inline Markdown links; remote URLs and anchors are excluded.
    link_pattern = re.compile(r"!?\[[^\]\n]*\]\((<[^>]+>|[^\s)]+)(?:\s+\"[^\"]*\")?\)")
    for document in sorted(root.rglob("*.md")):
        if any(part in {".git", ".venv", "node_modules"} for part in document.relative_to(root).parts):
            continue
        contents = document.read_text(encoding="utf-8")
        contents = re.sub(r"```.*?```", "", contents, flags=re.DOTALL)
        for match in link_pattern.finditer(contents):
            target = match.group(1).strip("<>")
            url = urlsplit(target)
            if url.scheme or url.netloc or not url.path:
                continue
            destination = (document.parent / unquote(url.path)).resolve()
            name = document.relative_to(root).as_posix()
            if not destination.is_relative_to(root):
                errors.append(f"Link escapes the repository in {name}: {target}")
            elif not destination.exists():
                errors.append(f"Broken local link in {name}: {target}")
    return errors


def main():
    errors = check_sources(ROOT) + check_links(ROOT)
    if errors:
        print("Repository checks failed:", file=sys.stderr)
        for error in errors:
            print(f"- {error}", file=sys.stderr)
        return 1
    print("Source manifest and local Markdown links are valid.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
