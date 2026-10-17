#!/usr/bin/env bash
# Copy the rules engine and game data into Unity (research/27 Day 23). Everything it writes is generated and git-ignored.
#   scripts/sync_sim.sh
# - sim/HollowLaws.Sim (netstandard2.1, Release) + YamlDotNet  -> unity/Assets/Plugins/
# - data/**/*.yaml as TextAssets + index.txt                  -> unity/Assets/Resources/HollowLawsData/
# - reference fingerprint from .NET for Unity's determinism test -> unity/Assets/Resources/HollowLawsData/fingerprint.txt
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

dotnet build "$here/sim/HollowLaws.Sim" -c Release -v q -nologo >/dev/null
out="$here/sim/HollowLaws.Sim/bin/Release/netstandard2.1"
plugins="$here/unity/Assets/Plugins"
mkdir -p "$plugins"
cp "$out/HollowLaws.Sim.dll" "$out/HollowLaws.Sim.pdb" "$plugins/"
yaml_dll="$(ls "$HOME"/.nuget/packages/yamldotnet/*/lib/netstandard2.1/YamlDotNet.dll | sort -V | tail -1)"
cp "$yaml_dll" "$plugins/YamlDotNet.dll"

res="$here/unity/Assets/Resources/HollowLawsData"
rm -rf "$res"
mkdir -p "$res"
: > "$res/index.txt"
for dir in laws bodies items maps director puzzles controller obstacles scenarios audio; do
  [ -d "$here/data/$dir" ] || continue
  mkdir -p "$res/$dir"
  for f in "$here/data/$dir"/*.yaml; do
    cp "$f" "$res/$dir/"
    echo "$dir/$(basename "$f")" >> "$res/index.txt"
  done
done

# Photon App IDs for the online build: copied from the git-ignored config/photon.secret.json into a git-ignored
# Resources file the Fusion adapter reads at runtime. No tracked file ever holds them (tools/secrets_check).
secrets="$here/unity/Assets/Resources/HollowLawsSecrets"
rm -rf "$secrets" "$secrets.meta"
if [ -f "$here/config/photon.secret.json" ]; then
  mkdir -p "$secrets"
  # only the fields the app needs: anything else added to the secrets file later never ships
  "$here/tools/.venv/bin/python" - "$here/config/photon.secret.json" "$secrets/photon.json" <<'PY'
import json, sys
d = json.load(open(sys.argv[1]))
json.dump({k: d.get(k, "") for k in ("fusionAppId", "voiceAppId", "region")}, open(sys.argv[2], "w"))
PY
fi

# reference values "seed seconds eventFingerprint entityX entityY": seed 7 for 300 s, seed 42 and 101 for a full match
{
  for run in "7 300" "42 1100" "101 1100"; do
    set -- $run
    echo "$1 $2 $("$here/tools/run_match" --fingerprint --seed "$1" --seconds "$2")"
  done
} > "$res/fingerprint.txt"

echo "synced: $(ls "$plugins" | grep -c '\.dll$') DLLs, $(wc -l < "$res/index.txt" | tr -d ' ') data files, fingerprints:"
cat "$res/fingerprint.txt"
