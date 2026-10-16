#!/usr/bin/env bash
# The motion-capture takes the Wardens' clips are made from (blender/scripts/warden/mocap_clips.py), fetched from the
# CMU Graphics Lab Motion Capture Database into blender/incoming/cmu/ (git-ignored, like every downloaded source) and
# checked against the checksums below. Terms: provenance/terms/CMU_mocap_terms.txt (free for all uses; may be
# included in commercially sold products; the data itself may not be resold).
#   scripts/fetch_cmu.sh
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
dst="$here/blender/incoming/cmu"
mkdir -p "$dst"
# the Wardens' takes and the Tomorrow's Files people's (blender/scripts/people/mocap_clips.py)
cat "$here/blender/scripts/warden/cmu_takes.sha256" "$here/blender/scripts/people/cmu_takes.sha256" | while read -r sum file; do
  [ -n "$file" ] || continue
  if [ ! -f "$dst/$file" ] || [ "$(shasum -a 256 "$dst/$file" | cut -d' ' -f1)" != "$sum" ]; then
    subject="${file%%[_.]*}"
    curl -sf -m 900 -o "$dst/$file" "http://mocap.cs.cmu.edu/subjects/$subject/$file"
  fi
  got="$(shasum -a 256 "$dst/$file" | cut -d' ' -f1)"
  [ "$got" = "$sum" ] || { echo "checksum mismatch: $file" >&2; exit 1; }
done
echo "CMU takes in $dst"
