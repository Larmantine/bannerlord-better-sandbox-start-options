"""L4 convention checks. Python 3 standard library only.

Run: python scripts/check_conventions.py
Exit code 0 = all pass. Add project checks (forbidden tokens in a folder) in PROJECT_CHECKS.
"""
from pathlib import Path
import fnmatch
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
MAX_CLAUDE_LINES = 200
MAX_STATE_LINES = 40

# Project checks: (label, folder, glob, [forbidden text, ...]). Example for a threading rule:
# ("models only read", "src/models", "*.cs", ["MarkDirty(", "Rebuild("])
# Core\ is the functional core. The tests project compiles it with no game assembly, so the compiler
# already rejects engine types there. This check covers what the compiler cannot: no clock and no
# unseeded randomness, so a start plan is reproducible from the campaign seed.
PROJECT_CHECKS: list = [
    ("Core is deterministic", "Core", "**/*.cs",
     ["DateTime.Now", "DateTime.UtcNow", "Environment.TickCount", "new Random()", "Guid.NewGuid"]),
]


def check_length(rel: str, limit: int, errors: list) -> None:
    path = ROOT / rel
    if path.is_file():
        n = len(path.read_text(encoding="utf-8", errors="replace").splitlines())
        if n > limit:
            errors.append(f"{rel} has {n} lines; limit {limit}.")


def anchors(path: Path) -> set:
    out = set()
    for line in path.read_text(encoding="utf-8", errors="replace").splitlines():
        m = re.match(r"^#+\s+(.*)$", line)
        if m:
            slug = re.sub(r"[^\w\- ]", "", m.group(1).strip().lower()).replace(" ", "-")
            out.add(slug)
    return out


def check_map(errors: list) -> None:
    path = ROOT / "CLAUDE.md"
    if not path.is_file():
        return
    in_map = False
    for line in path.read_text(encoding="utf-8", errors="replace").splitlines():
        if line.strip() == "## Map":
            in_map = True
            continue
        if in_map and line.startswith("## "):
            break
        if not in_map or not line.strip().startswith("|"):
            continue
        cells = line.strip().strip("|").split("|")
        if len(cells) < 2 or cells[0].strip() in ("When you...",) or set(cells[0].strip()) <= set(":- "):
            continue
        for token in re.findall(r"`([^`]+)`", cells[1]):
            rel, _, anchor = token.partition("#")
            if not rel:
                continue
            target = ROOT / rel
            if not target.is_file():
                errors.append(f"Map path missing: {rel}")
            elif anchor and anchor not in anchors(target):
                errors.append(f"Map anchor missing: {token}")


def check_rules(errors: list) -> None:
    rules = ROOT / ".claude" / "rules"
    if not rules.is_dir():
        return
    files = [p.relative_to(ROOT).as_posix() for p in ROOT.rglob("*")
             if p.is_file() and ".git" not in p.parts]
    for rule in sorted(rules.glob("*.md")):
        text = rule.read_text(encoding="utf-8", errors="replace")
        if not text.startswith("---"):
            errors.append(f"{rule.name}: must start with a 'paths:' front block.")
            continue
        globs = re.findall(r'^\s*-\s*"([^"]+)"', text.split("---")[1], re.M)
        if not globs:
            errors.append(f"{rule.name}: no paths listed.")
        for g in globs:
            if not any(fnmatch.fnmatch(f, g) for f in files):
                errors.append(f"{rule.name}: glob '{g}' matches no file.")


def check_project(errors: list) -> None:
    for label, folder, pattern, tokens in PROJECT_CHECKS:
        for path in sorted((ROOT / folder).glob(pattern)):
            text = path.read_text(encoding="utf-8", errors="replace")
            for token in tokens:
                if token in text:
                    errors.append(f"{label}: {path.relative_to(ROOT).as_posix()} contains '{token}'.")


def main() -> int:
    errors: list = []
    check_length("CLAUDE.md", MAX_CLAUDE_LINES, errors)
    check_length("docs/STATE.md", MAX_STATE_LINES, errors)
    check_map(errors)
    check_rules(errors)
    check_project(errors)
    for e in errors:
        print("FAIL:", e)
    print("OK" if not errors else f"{len(errors)} failure(s)")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
