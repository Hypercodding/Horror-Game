#!/usr/bin/env bash
# Rebuild every Harrow Court reference render (docs/tomorrow/refs/*.jpg) from scratch.
#   blender/scripts/tomorrow_refs/render_all.sh [--preview]
# One Blender at a time; refuses to run while Unity is open or with < 11 GB free disk.
set -euo pipefail
cd "$(dirname "$0")/../../.."
B=${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}
PY=tools/.venv/bin/python
guard() {
  if pgrep -x Unity >/dev/null; then echo "Unity is running: close it first" >&2; exit 1; fi
  free=$(df -g / | tail -1 | awk '{print $4}')
  if (( free < 11 )); then echo "only ${free} GB free: stopping" >&2; exit 1; fi
}
run() { guard; "$B" -b --factory-startup -P "blender/scripts/tomorrow_refs/$1.py" -- "${@:2}"; }
python3 blender/scripts/tomorrow_refs/fetch.py                 # CC0 sources -> vendor_downloads/tomorrow_refs
$PY blender/scripts/tomorrow_refs/textures_gen.py               # own-work printed matter -> .../gen
run stairwell_lift --cctv                                       # gen/cctv.png for the lobby monitor
run kitchen_tomorrow --photo                                    # gen/crime_photo.png for the office folder
for s in exterior_night lobby stairwell_lift corridor kitchen_tomorrow darkroom office_drawer; do
  run "$s" "$@"
done
