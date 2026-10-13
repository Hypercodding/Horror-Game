#!/usr/bin/env bash
# CI bootstrap: the Python venv the tools/ wrappers expect, and .NET on PATH under ~/.dotnet like a dev machine.
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
python3 -m venv "$here/tools/.venv"
"$here/tools/.venv/bin/pip" install --quiet -r "$here/tools/requirements.lock"
if [ ! -x "$HOME/.dotnet/dotnet" ] && command -v dotnet >/dev/null; then
  mkdir -p "$HOME/.dotnet" && ln -sf "$(command -v dotnet)" "$HOME/.dotnet/dotnet"
fi
