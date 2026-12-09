"""Stop hook: send the agent back once when code changed without paperwork.

Skips when stop_hook_active is true (no loop), when the turn marker is missing,
or when the pause marker <hook_state_dir>/playtest-mode exists.
"""
from fnmatch import fnmatch
import json
import subprocess
import sys

from _common import cfg_path, force_utf8, load_config, project_root

BLOCK_REASON = (
    "Code changed this turn without paperwork. Run the post-step gatekeeper, "
    "update docs/STATE.md and the progress log, log stats, "
    "and write a retro if the step is done."
)


def is_paperwork(rel: str, config: dict) -> bool:
    if rel in config.get("paperwork_files", []):
        return True
    return any(fnmatch(rel, g) for g in config.get("paperwork_globs", []))


def is_code(rel: str, config: dict) -> bool:
    if any(rel.startswith(p) for p in config.get("non_code_prefixes", [])):
        return False
    return not any(rel.lower().endswith(s) for s in config.get("non_code_suffixes", []))


def main() -> None:
    force_utf8()
    raw = sys.stdin.read()
    data = json.loads(raw) if raw.strip() else {}
    if isinstance(data, dict) and data.get("stop_hook_active"):
        return

    config = load_config()
    root = project_root()
    state_dir = cfg_path(config, "hook_state_dir", ".claude/hook-state")
    if (state_dir / "playtest-mode").exists():
        return
    marker = state_dir / "turn-start.txt"
    if not marker.is_file():
        return
    marker_ts = float(marker.read_text(encoding="utf-8", errors="replace").strip())

    proc = subprocess.run(
        ["git", "status", "--porcelain=v1", "-z", "--untracked-files=all"],
        cwd=str(root), capture_output=True, text=True,
        encoding="utf-8", errors="replace", timeout=10,
    )
    if proc.returncode != 0:
        return

    code_changed = False
    paperwork_changed = False
    entries = proc.stdout.split("\0")
    i = 0
    while i < len(entries):
        entry = entries[i]
        i += 1
        if len(entry) < 4:
            continue
        status = entry[:2]
        if "R" in status or "C" in status:
            i += 1
        rel = entry[3:].replace("\\", "/")
        full = root / rel
        if not full.is_file() or full.stat().st_mtime <= marker_ts:
            continue
        if is_paperwork(rel, config):
            paperwork_changed = True
        elif is_code(rel, config):
            code_changed = True

    if code_changed and not paperwork_changed:
        print(json.dumps({"decision": "block", "reason": BLOCK_REASON}))


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
