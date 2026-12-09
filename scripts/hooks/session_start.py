"""SessionStart hook: print the state, the next brief, the principles and the latest lessons.

At most MAX_LINES lines.
"""
import re
import sys

from _common import cfg_path, force_utf8, load_config, project_root, read_lines

MAX_LINES = 60
NUMBERED_RE = re.compile(r"^\d+\.\s")


def collect_state(state_path) -> list:
    if not state_path.is_file():
        return []
    lines = read_lines(state_path)
    out = list(lines[:12])
    for idx, line in enumerate(lines):
        if idx >= 12 and line.strip().startswith("**Open for the owner:**"):
            out.append(line)
    brief = []
    in_brief = False
    for line in lines:
        s = line.strip()
        if not in_brief:
            if s.startswith("## Next brief"):
                in_brief = True
                brief.append(line)
        elif s.startswith("## "):
            break
        else:
            brief.append(line)
    while brief and not brief[-1].strip():
        brief.pop()
    return out + brief


def collect_principles(index_path) -> list:
    if not index_path.is_file():
        return []
    bullets = [
        ln for ln in read_lines(index_path)
        if ln.lstrip().startswith(("- ", "* ")) or NUMBERED_RE.match(ln.lstrip())
    ]
    return ["## Principles", *bullets] if bullets else []


def collect_latest_retro(retros_dir) -> list:
    if not retros_dir.is_dir():
        return []
    files = [p for p in retros_dir.glob("*.md") if p.name != "TEMPLATE.md"]
    if not files:
        return []
    newest = max(files, key=lambda p: (p.stat().st_mtime, p.name))
    bullets = []
    in_fix = False
    for line in read_lines(newest):
        s = line.strip()
        if not in_fix:
            in_fix = s.lower().startswith("## where the fix belongs")
        elif s.startswith("## "):
            break
        elif line.lstrip().startswith(("- ", "* ")):
            bullets.append(line)
            if len(bullets) >= 5:
                break
    return [f"Latest retro: {retros_dir.name}/{newest.name}", *bullets]


def main() -> None:
    force_utf8()
    sys.stdin.read()
    config = load_config()
    root = project_root()
    out = []
    out += collect_state(cfg_path(config, "state", "docs/STATE.md"))
    out += collect_principles(cfg_path(config, "principles_index", "docs/principles/README.md"))
    out += collect_latest_retro(cfg_path(config, "retros_dir", ".claude/retros"))
    if out:
        print("\n".join(out[:MAX_LINES]))
    _ = root


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
