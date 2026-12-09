"""Worker wrapper: check quota, run one worker CLI, save raw output, log tokens.

Usage:
  python scripts/run_agent.py --step <id> --role <role> --tool <name> \
      --model <model> --prompt-file <path> [--timeout <seconds>] [-- <extra tool args>]

Tools, models and quota commands are set in scripts/harness_config.json.
Python 3 standard library only. The exit code is the worker's exit code (124 on timeout).
"""
from datetime import datetime, timezone
from pathlib import Path
import argparse
import csv
import io
import json
import os
import re
import shutil
import subprocess
import sys
import time

CSV_HEADER = [
    "step_id", "model", "tool", "role", "messages",
    "tokens_in", "tokens_cached", "tokens_out", "token_source",
]


def project_root() -> Path:
    env_dir = os.environ.get("CLAUDE_PROJECT_DIR")
    return Path(env_dir) if env_dir else Path(__file__).resolve().parents[1]


def load_config(root: Path) -> dict:
    with open(root / "scripts" / "harness_config.json", "r", encoding="utf-8") as f:
        return json.load(f)


def dig(data, dotted: str):
    """Read a dotted path such as 'usage.input_tokens' from nested dicts."""
    cur = data
    for part in dotted.split("."):
        if not isinstance(cur, dict) or part not in cur:
            return None
        cur = cur[part]
    return cur


def to_int(value) -> int:
    if value is None or isinstance(value, bool):
        return 0
    return int(value)


def read_quota(tool_cfg: dict) -> float | None:
    """Return percent used, or None when unknown."""
    cmd = tool_cfg.get("quota_command")
    regex = tool_cfg.get("quota_regex")
    if not cmd or not regex:
        return None
    exe = shutil.which(cmd[0])
    if not exe:
        return None
    try:
        proc = subprocess.run(
            [exe, *cmd[1:]], capture_output=True, text=True,
            encoding="utf-8", errors="replace", timeout=15, shell=False,
        )
        match = re.search(regex, (proc.stdout or "") + "\n" + (proc.stderr or ""))
        if not match:
            return None
        value = float(match.group(1))
        used = 100.0 - value if tool_cfg.get("quota_value_is_remaining") else value
        return max(0.0, min(100.0, used))
    except Exception:
        return None


def check_quota(root: Path, config: dict, tool: str, tool_cfg: dict) -> None:
    cache_path = root / config["paths"]["hook_state_dir"] / "quota.json"
    ttl = float(config.get("quota_cache_minutes", 30)) * 60
    cache = {}
    if cache_path.is_file():
        try:
            loaded = json.loads(cache_path.read_text(encoding="utf-8", errors="replace"))
            cache = loaded if isinstance(loaded, dict) else {}
        except Exception:
            cache = {}
    now = time.time()
    entry = cache.get(tool)
    if isinstance(entry, dict) and now - float(entry.get("checked_at") or 0) < ttl:
        used = entry.get("used_percent")
    else:
        used = read_quota(tool_cfg)
        cache[tool] = {"checked_at": now, "used_percent": used}
        cache_path.parent.mkdir(parents=True, exist_ok=True)
        cache_path.write_text(json.dumps(cache, indent=2), encoding="utf-8")
    limit = float(config.get("quota_warn_percent", 50))
    if used is not None and float(used) >= limit:
        label = tool_cfg.get("label", tool)
        print(f"WARNING: {label} weekly quota {float(used):g} % used. Tell the owner.", flush=True)


def build_command(tool_cfg: dict, exe: str, model: str, prompt: str, extra: list):
    cmd = [exe]
    default_args = list(tool_cfg.get("default_args", []))
    stdin_input = None
    if tool_cfg.get("prompt_mode") == "stdin":
        # Options go before a trailing "-" (read the prompt from stdin).
        trailing = default_args[-1:] if default_args[-1:] == ["-"] else []
        head = default_args[: len(default_args) - len(trailing)]
        cmd += head
        if tool_cfg.get("model_flag"):
            cmd += [tool_cfg["model_flag"], model]
        cmd += extra + trailing
        stdin_input = prompt
    else:
        cmd += default_args
        if tool_cfg.get("model_flag"):
            cmd += [tool_cfg["model_flag"], model]
        cmd += extra + [tool_cfg.get("prompt_flag", "-p"), prompt]
    return cmd, stdin_input


def parse_output(tool_cfg: dict, text: str):
    """Return (final message, (in, cached, out) or None)."""
    paths = tool_cfg.get("usage_paths", {})
    msg_path = tool_cfg.get("message_path", "")
    if tool_cfg.get("output_format") == "json":
        data = None
        try:
            loaded = json.loads(text.strip())
            data = loaded if isinstance(loaded, dict) else None
        except Exception:
            pass
        if data is None:
            return "", None
        msg = dig(data, msg_path)
        usage = [dig(data, paths.get(k, "")) for k in ("tokens_in", "tokens_cached", "tokens_out")]
        if all(v is None for v in usage):
            return (msg if isinstance(msg, str) else ""), None
        return (msg if isinstance(msg, str) else ""), tuple(to_int(v) for v in usage)

    total = [0, 0, 0]
    found = False
    last_msg = ""
    for line in text.splitlines():
        try:
            ev = json.loads(line)
        except Exception:
            continue
        if not isinstance(ev, dict):
            continue
        ev_type = dig(ev, tool_cfg.get("event_type_path", "type"))
        if ev_type == tool_cfg.get("message_event_type"):
            m = dig(ev, msg_path)
            if isinstance(m, str):
                last_msg = m
        if ev_type == tool_cfg.get("usage_event_type"):
            vals = [to_int(dig(ev, paths.get(k, ""))) for k in ("tokens_in", "tokens_cached", "tokens_out")]
            if tool_cfg.get("cached_is_part_of_in"):
                vals[0] = max(0, vals[0] - vals[1])
            total = [a + b for a, b in zip(total, vals)]
            found = True
    return last_msg, (tuple(total) if found else None)


def append_usage_csv(root: Path, config: dict, row: list) -> None:
    path = root / config["paths"]["usage_csv"]
    path.parent.mkdir(parents=True, exist_ok=True)

    def fmt(values, eol):
        buf = io.StringIO(newline="")
        csv.writer(buf, lineterminator=eol).writerow(values)
        return buf.getvalue().encode("utf-8", errors="replace")

    if not path.exists() or path.stat().st_size == 0:
        eol = "\r\n" if os.name == "nt" else "\n"
        path.write_bytes(fmt(CSV_HEADER, eol) + fmt(row, eol))
        return
    existing = path.read_bytes()
    eol = "\r\n" if b"\r\n" in existing else "\n"
    prefix = b"" if existing.endswith((b"\n", b"\r")) else eol.encode("ascii")
    with open(path, "ab") as f:
        f.write(prefix + fmt(row, eol))


def main() -> int:
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")
    argv = sys.argv[1:]
    extra = []
    if "--" in argv:
        idx = argv.index("--")
        argv, extra = argv[:idx], argv[idx + 1:]

    parser = argparse.ArgumentParser(description="Run a worker CLI and log usage.")
    parser.add_argument("--step", required=True)
    parser.add_argument("--role", required=True)
    parser.add_argument("--tool", required=True)
    parser.add_argument("--model", required=True)
    parser.add_argument("--prompt-file", required=True)
    parser.add_argument("--timeout", type=float, default=None)
    args = parser.parse_args(argv)

    root = project_root()
    config = load_config(root)
    tool_cfg = config.get("tools", {}).get(args.tool)
    if not tool_cfg:
        print(f"Error: tool '{args.tool}' is not in scripts/harness_config.json.", file=sys.stderr)
        return 2
    exe = shutil.which(tool_cfg.get("exe", args.tool))
    if not exe:
        print(f"Error: executable for '{args.tool}' not found.", file=sys.stderr)
        return 127
    try:
        prompt = Path(args.prompt_file).read_text(encoding="utf-8", errors="replace")
    except OSError as exc:
        print(f"Error: cannot read prompt file: {exc}", file=sys.stderr)
        return 2

    check_quota(root, config, args.tool, tool_cfg)
    cmd, stdin_input = build_command(tool_cfg, exe, args.model, prompt, extra)

    stamp = f"{datetime.now(timezone.utc).strftime('%Y%m%dT%H%M%SZ')}-{os.getpid()}"
    safe_step = re.sub(r"[^A-Za-z0-9._-]+", "_", args.step).strip("_") or "step"
    safe_tool = re.sub(r"[^A-Za-z0-9._-]+", "_", args.tool).strip("_") or "tool"
    raw_dir = root / config["paths"]["artifacts_dir"] / "agent-runs"
    raw_dir.mkdir(parents=True, exist_ok=True)
    raw_path = raw_dir / f"{stamp}-{safe_step}-{safe_tool}.out"
    err_path = raw_dir / f"{stamp}-{safe_step}-{safe_tool}.err"

    with open(raw_path, "wb") as out_f, open(err_path, "wb") as err_f:
        proc = subprocess.Popen(
            cmd,
            stdin=subprocess.PIPE if stdin_input is not None else subprocess.DEVNULL,
            stdout=out_f, stderr=err_f, shell=False,
        )
        try:
            data = stdin_input.encode("utf-8", errors="replace") if stdin_input is not None else None
            proc.communicate(input=data, timeout=args.timeout)
            exit_code = proc.returncode
        except subprocess.TimeoutExpired:
            if os.name == "nt":
                subprocess.run(["taskkill", "/T", "/F", "/PID", str(proc.pid)],
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=False)
            else:
                proc.kill()
            proc.wait()
            exit_code = 124

    text = raw_path.read_text(encoding="utf-8", errors="replace")
    try:
        message, tokens = parse_output(tool_cfg, text)
    except Exception:
        message, tokens = "", None

    label = tool_cfg.get("label", args.tool)
    if tokens is not None:
        row = [args.step, args.model, label, args.role, "", *map(str, tokens), "cli-json"]
    else:
        row = [args.step, args.model, label, args.role, "", "", "", "", "unknown"]
    append_usage_csv(root, config, row)

    if message:
        print(message)
    elif exit_code != 0:
        err = err_path.read_text(encoding="utf-8", errors="replace").strip()
        if err:
            print(err, file=sys.stderr)
    shown = raw_path.relative_to(root).as_posix()
    if tokens is not None:
        print(f"tokens: in={tokens[0]} cached={tokens[1]} out={tokens[2]} raw={shown}")
    else:
        print(f"tokens: unknown raw={shown}")
    return exit_code


if __name__ == "__main__":
    sys.exit(main())
