"""PreToolUse hook (matcher Bash): warn when a worker CLI starts without the wrapper.

It never blocks and never allows. It adds a warning only.
"""
import json
import re
import sys

from _common import force_utf8, load_config

CMD_WORD_RE = re.compile(
    r'(?:^|&&|\|\||[;|\n(])[ \t\r]*("(?:[^"]+)"|\'(?:[^\']+)\'|[^\s;&|()\n]+)'
)
SEG_END_RE = re.compile(r"(?:&&|\|\||[;|\n])")
HELP_VER_RE = re.compile(r"(?:^|\s)--(?:help|version)(?=$|\s)")


def is_unwrapped_worker(command: str, workers: list, wrapper: str) -> bool:
    norm = command.replace("\\", "/")
    if wrapper in norm:
        return False
    names = {w.lower() for w in workers}
    for match in CMD_WORD_RE.finditer(norm):
        word = match.group(1).strip("\"'").lower()
        base = word.rsplit("/", 1)[-1]
        for suffix in (".exe", ".cmd", ".bat"):
            if base.endswith(suffix):
                base = base[: -len(suffix)]
        if base not in names:
            continue
        tail = norm[match.end():]
        seg_end = SEG_END_RE.search(tail)
        rest = tail[: seg_end.start()] if seg_end else tail
        if HELP_VER_RE.search(rest):
            continue
        return True
    return False


def main() -> None:
    force_utf8()
    raw = sys.stdin.read()
    if not raw.strip():
        return
    tool_input = json.loads(raw).get("tool_input")
    if not isinstance(tool_input, dict):
        return
    command = tool_input.get("command")
    if not isinstance(command, str) or not command.strip():
        return
    config = load_config()
    wrapper = config.get("wrapper", "scripts/run_agent.py")
    workers = config.get("worker_commands", [])
    if is_unwrapped_worker(command, workers, wrapper):
        msg = (
            f"Start workers through {wrapper} so the quota is checked "
            "and tokens are logged."
        )
        print(json.dumps({
            "systemMessage": msg,
            "hookSpecificOutput": {"hookEventName": "PreToolUse", "additionalContext": msg},
        }))


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
