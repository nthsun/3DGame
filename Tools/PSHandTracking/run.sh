#!/usr/bin/env bash
set -euo pipefail

tool_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
python_bin="${PS_HAND_PYTHON:-/opt/anaconda3/bin/python3}"
if ! command -v "$python_bin" >/dev/null 2>&1; then
    printf 'Python not found: %s. Set PS_HAND_PYTHON to the existing PS Python interpreter.\n' "$python_bin" >&2
    exit 1
fi
exec "$python_bin" -B "$tool_dir/launch.py" "$@"
