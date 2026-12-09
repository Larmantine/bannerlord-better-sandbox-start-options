"""UserPromptSubmit hook: write a turn marker (a timestamp). Prints nothing."""
import sys
import time

from _common import cfg_path, force_utf8, load_config


def main() -> None:
    force_utf8()
    sys.stdin.read()
    state_dir = cfg_path(load_config(), "hook_state_dir", ".claude/hook-state")
    state_dir.mkdir(parents=True, exist_ok=True)
    with open(state_dir / "turn-start.txt", "w", encoding="utf-8") as f:
        f.write(f"{time.time()}\n")


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
