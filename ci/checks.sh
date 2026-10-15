#!/usr/bin/env bash
# Everything a pull request must pass that needs no Unity licence (research/27 Day 39). Same commands as a dev machine.
#   ci/checks.sh
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
cd "$here"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
echo "::group::validate data"; tools/validate; echo "::endgroup::"
echo "::group::Law combinations"; tools/combos; echo "::endgroup::"
echo "::group::sim tests"; ~/.dotnet/dotnet test sim/ -v q --nologo; echo "::endgroup::"
echo "::group::tool tests"; tools/.venv/bin/pytest tools/tests -q; echo "::endgroup::"
echo "::group::licences"; tools/licences; echo "::endgroup::"
echo "::group::provenance"; tools/provenance check --strict; echo "::endgroup::"
