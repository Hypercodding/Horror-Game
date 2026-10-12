#!/usr/bin/env bash
# Toolchain check (research/27 Day 4). Prints OK or a fix for each tool; exits 1 if anything required is missing.
#   scripts/doctor.sh
set -u
fail=0
ok()   { printf "  OK    %-14s %s\n" "$1" "$2"; }
bad()  { printf "  MISS  %-14s %s\n" "$1" "$2"; fail=1; }
warn() { printf "  WARN  %-14s %s\n" "$1" "$2"; }

echo "Hollow Laws toolchain"

# Unity 6.3 LTS (6000.3.x) installed through Unity Hub
unity=$(ls -d /Applications/Unity/Hub/Editor/6000.3.* 2>/dev/null | sort -V | tail -1)
if [ -n "$unity" ]; then
  ok unity "$(basename "$unity")"
  for m in AndroidPlayer iOSSupport; do
    { [ -d "$unity/PlaybackEngines/$m" ] || [ -d "$unity/Unity.app/Contents/PlaybackEngines/$m" ]; } && ok "unity-$m" "module installed" || bad "unity-$m" "Unity Hub > Installs > 6000.3 > Add modules > ${m/AndroidPlayer/Android Build Support (SDK, NDK, OpenJDK)}"
  done
else
  [ -d "/Applications/Unity Hub.app" ] && bad unity "Unity Hub is installed; add Unity 6.3 LTS (6000.3.x) with Android + iOS modules" \
                                       || bad unity "install Unity Hub (unity.com/download), sign in, then add Unity 6.3 LTS with Android + iOS modules"
fi

# Android: adb from Unity's bundled SDK or a standalone SDK
adb_path=$(command -v adb || ls "$unity"/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb 2>/dev/null || ls ~/Library/Android/sdk/platform-tools/adb 2>/dev/null)
[ -n "$adb_path" ] && ok adb "$("$adb_path" version | head -1)" || bad adb "comes with Unity's Android module (or install Android platform-tools)"

# Xcode (full app, not only the command line tools)
if xcodebuild -version >/dev/null 2>&1; then ok xcode "$(xcodebuild -version | head -1)"
else bad xcode "install Xcode from the App Store, open it once, then: sudo xcode-select -s /Applications/Xcode.app"; fi

# Blender 5.2 LTS
blender=$(command -v blender || ls /Applications/Blender.app/Contents/MacOS/Blender 2>/dev/null)
if [ -n "$blender" ]; then
  v=$("$blender" --version 2>/dev/null | head -1)
  case "$v" in *"Blender 5.2"*) ok blender "$v" ;; *) bad blender "found '$v'; need Blender 5.2 LTS (blender.org/download/lts)" ;; esac
else bad blender "install Blender 5.2 LTS from blender.org/download/lts"; fi

# .NET 8 (sim and tools)
dn=$(command -v dotnet || ls ~/.dotnet/dotnet 2>/dev/null)
if [ -n "$dn" ] && "$dn" --list-sdks 2>/dev/null | grep -q '^8\.'; then ok dotnet "$("$dn" --list-sdks | grep '^8\.' | tail -1)"
else bad dotnet "install the .NET 8 SDK (dot.net) or ~/.dotnet via dotnet-install.sh"; fi

# Python 3.11+ and the tools venv
if python3 -c 'import sys; sys.exit(0 if sys.version_info >= (3, 11) else 1)' 2>/dev/null; then ok python3 "$(python3 --version)"
else bad python3 "install Python 3.11+"; fi
here="$(cd "$(dirname "$0")/.." && pwd)"
[ -x "$here/tools/.venv/bin/python" ] && ok tools-venv "tools/.venv" || bad tools-venv "python3 -m venv tools/.venv && tools/.venv/bin/pip install -r tools/requirements.txt"

# git-lfs (Blender sources and binary assets)
command -v git-lfs >/dev/null && ok git-lfs "$(git lfs version | cut -d' ' -f1)" || bad git-lfs "brew install git-lfs && git lfs install"

# node (MCP servers for Unity/Blender, Day 5) — optional until then
command -v node >/dev/null && ok node "$(node --version)" || warn node "needed for MCP servers on Day 5: brew install node"

echo
[ $fail -eq 0 ] && echo "All required tools present." || echo "Some tools are missing (see MISS lines)."
exit $fail
