"""Shared helpers for the hook scripts. Python 3 standard library only."""
from pathlib import Path
import json
import os
import sys


def project_root() -> Path:
    env_dir = os.environ.get("CLAUDE_PROJECT_DIR")
    if env_dir:
        return Path(env_dir)
    return Path(__file__).resolve().parents[2]


def load_config() -> dict:
    path = project_root() / "scripts" / "harness_config.json"
    try:
        with open(path, "r", encoding="utf-8", errors="replace") as f:
            data = json.load(f)
        return data if isinstance(data, dict) else {}
    except Exception:
        return {}


def cfg_path(config: dict, key: str, default: str) -> Path:
    paths = config.get("paths")
    rel = paths.get(key, default) if isinstance(paths, dict) else default
    return project_root() / rel


def force_utf8() -> None:
    for stream in (sys.stdin, sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")


def read_lines(path: Path) -> list:
    with open(path, "r", encoding="utf-8", errors="replace") as f:
        return f.read().splitlines()
