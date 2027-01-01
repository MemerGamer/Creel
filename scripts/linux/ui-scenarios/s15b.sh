#!/usr/bin/env bash
# Restored tabs built on demand ($1 = work directory):
# Starts with 4 restored tabs (TabAlpha selected; TabBeta, TabGamma, TabDelta unopened).
# Verifies: titles shown, only TabAlpha listed at start (measured gain), switching to TabBeta lists and shows it,
# closing unopened TabGamma works, quitting and restarting restores exactly TabAlpha, TabBeta, TabDelta.
set -euo pipefail

work="$1"
rm -rf "$work"
mkdir -p "$work"
bin="${FILES_BIN:?}"
dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

home="$work/home"
mkdir -p "$home"/{Desktop,Documents,Downloads,Music,Pictures,Videos,Templates,.config/creel/settings,.local/share,.cache} "$home/.runtime"
chmod 700 "$home/.runtime"
: >"$home/.drives.txt"

for name in TabAlpha TabBeta TabGamma TabDelta; do
	mkdir -p "$home/Downloads/$name"
	printf '%s\n' "$name" >"$home/Downloads/$name/${name,,}.txt"
done

python3 - "$home" <<'PY'
import json, pathlib, sys
home = pathlib.Path(sys.argv[1])
tabs = []
for name in ("TabAlpha", "TabBeta", "TabGamma", "TabDelta"):
    tabs.append(json.dumps({
        "InitialPageType": "Files.App.Views.Shells.ShellPanesPage",
        "NavigationParameter": {"LeftPaneNavPathParam": str(home / "Downloads" / name)},
    }))
settings = {
    "ContinueLastSessionOnStartUp": True,
    "LastSessionSelectedTabIndex": 0,
    "LastSessionTabList": tabs,
}
(home / ".config/creel/settings/user_settings.json").write_text(json.dumps(settings, indent=2))
PY

display=99
while [[ -e "/tmp/.X11-unix/X$display" || -e "/tmp/.X$display-lock" ]]; do display=$((display + 1)); done
Xvfb ":$display" -screen 0 1600x1000x24 -nolisten tcp -noreset >"$work/xvfb.log" 2>&1 &
xvfb_pid=$!
app_pid=""
stop() {
	local sig="$1"
	[[ -n "$app_pid" ]] || return 0
	kill "-$sig" -- "-$app_pid" 2>/dev/null || true
	wait "$app_pid" 2>/dev/null || true
	app_pid=""
}
trap 'stop KILL; kill "$xvfb_pid" 2>/dev/null || true' EXIT
sleep 1

start_app() {
	local logname="$1"
	# shellcheck disable=SC2016
	setsid env -i PATH="$PATH" ${DOTNET_ROOT:+DOTNET_ROOT="$DOTNET_ROOT"} LANG=C.UTF-8 DISPLAY=":$display" LIBGL_ALWAYS_SOFTWARE=1 HOME="$home" \
		XDG_CONFIG_HOME="$home/.config" XDG_DATA_HOME="$home/.local/share" XDG_STATE_HOME="$home/.local/state" XDG_CACHE_HOME="$home/.cache" XDG_RUNTIME_DIR="$home/.runtime" \
		DBUS_SYSTEM_BUS_ADDRESS="unix:path=/nonexistent" GIO_USE_VFS=local GVFS_DISABLE_FUSE=1 FILES_LAUNCH_DRYRUN=1 \
		FILES_TRACE=1 FILES_HEADLESS=1 FILES_HEADLESS_ROOT="$work" FILES_HEADLESS_DRIVES="$home/.drives.txt" \
		bash -c 'cd "$0" && exec dbus-run-session -- dotnet Files.dll' "$bin" >"$work/$logname.log" 2>&1 &
	app_pid=$!
}

wait_window() {
	local win=""
	for _ in $(seq 60); do
		win="$(DISPLAY=":$display" xdotool search --onlyvisible --class Creel 2>/dev/null | tail -1 || true)"
		[[ -n "$win" ]] && break
		sleep 1
	done
	if [[ -z "$win" ]]; then
		echo "FAIL: window did not appear"
		return 1
	fi
	DISPLAY=":$display" xdotool windowfocus --sync "$win" 2>/dev/null || true
}

shot() {
	ffmpeg -nostdin -loglevel error -y -f x11grab -video_size 1600x1000 -i ":$display" -frames:v 1 "$work/$1.png"
	echo "screenshot: $work/$1.png"
}

enum_count() {
	local f="$1"
	grep -c 'operation=folder-enumeration ' "$f" 2>/dev/null || true
}

echo "--- Run 1: start with 4 restored tabs"
start_app run1
wait_window
sleep 8
shot 01-start-four-tabs
c_start="$(enum_count "$work/run1.log")"
echo "--- run1 folder reads at start: $c_start (expect 1 on PR, 4 on main)"

# Switch to TabBeta (was unopened)
DISPLAY=":$display" xdotool key ctrl+Tab
sleep 4
shot 02-switched-beta
c_after_beta="$(enum_count "$work/run1.log")"
echo "--- run1 folder reads after switching to TabBeta: $c_after_beta (expect 2 on PR)"
[[ "${c_after_beta:-0}" -ge 2 ]] || echo "FAIL: switching to TabBeta did not list it (reads: $c_after_beta)"

# Detect close button of TabGamma (index 2, never opened) from 01-start-four-tabs.png
close_xy="$(python3 - "$work/01-start-four-tabs.png" <<'PY'
import struct, sys, zlib
data = open(sys.argv[1], "rb").read()
pos, chunks = 8, []
while pos < len(data):
    length, kind = struct.unpack(">I4s", data[pos:pos + 8])
    chunks.append((kind, data[pos + 8:pos + 8 + length]))
    pos += 12 + length
w, h, depth, color, _, _, _ = struct.unpack(">IIBBBBB", chunks[0][1])
ch = 3 if color == 2 else 4
raw = zlib.decompress(b"".join(c for k, c in chunks if k == b"IDAT"))
stride = w * ch
prev = bytearray(stride)
def get_row(target_y):
    p = bytearray(stride)
    for y in range(target_y + 1):
        base = y * (stride + 1)
        kind, line = raw[base], bytearray(raw[base + 1:base + 1 + stride])
        for i in range(stride):
            l = line[i - ch] if i >= ch else 0
            u = p[i]
            ul = p[i - ch] if i >= ch else 0
            if kind == 1: line[i] = (line[i] + l) & 255
            elif kind == 2: line[i] = (line[i] + u) & 255
            elif kind == 3: line[i] = (line[i] + (l + u) // 2) & 255
            elif kind == 4:
                pr = l + u - ul
                pa, pb, pc = abs(pr - l), abs(pr - u), abs(pr - ul)
                line[i] = (line[i] + (l if pa <= pb and pa <= pc else u if pb <= pc else ul)) & 255
        p = line
    return p
row = get_row(26)
lum = [(row[x*ch] + row[x*ch+1] + row[x*ch+2]) / 3 for x in range(w)]
# Detect bright selected tab 0 pill on dark/light titlebar by difference from background at x=1200
bg = lum[1200]
active = [x for x in range(0, 500) if abs(lum[x] - bg) > 12]
if active:
    x0, x1 = active[0], active[-1]
    tw = x1 - x0 + 1
    # Tab 2 right edge ~ x0 + 3*tw, close button ~ 20px inside right edge
    print(f"{int(x0 + 3 * tw - 20)} 26 {x0} {x1} {tw}")
else:
    print("580 26 -1 -1 -1")
PY
)"
read -r cx cy dx0 dx1 dtw <<<"$close_xy"
echo "--- tab 2 close button target: ($cx, $cy) [detected tab0 x=$dx0..$dx1 width=$dtw]"
DISPLAY=":$display" xdotool mousemove "$cx" "$cy"
sleep 0.4
DISPLAY=":$display" xdotool click 1
sleep 3
shot 03-after-close-gamma

c_after_close="$(enum_count "$work/run1.log")"
echo "--- run1 folder reads after closing TabGamma: $c_after_close"

# Quit cleanly via WM_DELETE_WINDOW so SaveSessionTabs runs
DISPLAY=":$display" python3 "$dir/close-window.py" || true
for _ in $(seq 20); do
	kill -0 "$app_pid" 2>/dev/null || break
	sleep 0.5
done
stop TERM

echo "--- Checking saved LastSessionTabList after Run 1"
python3 - "$home/.config/creel/settings/user_settings.json" <<'PY'
import json, pathlib, sys
cfg = json.loads(pathlib.Path(sys.argv[1]).read_text())
tabs = cfg.get("LastSessionTabList") or []
paths = [json.loads(t).get("NavigationParameter", {}).get("LeftPaneNavPathParam", "") for t in tabs]
names = [pathlib.Path(p).name for p in paths]
print("saved tabs:", names, "selected:", cfg.get("LastSessionSelectedTabIndex"))
expected = ["TabAlpha", "TabBeta", "TabDelta"]
if names != expected:
    print(f"FAIL: saved tabs {names}, expected {expected}")
PY

echo "--- Run 2: restart on the same home"
start_app run2
wait_window
sleep 8
shot 04-restarted-three-tabs
c_run2="$(enum_count "$work/run2.log")"
echo "--- run2 folder reads at start: $c_run2 (expect 1-2 on PR, 3 on main)"

DISPLAY=":$display" python3 "$dir/close-window.py" || true
for _ in $(seq 15); do
	kill -0 "$app_pid" 2>/dev/null || break
	sleep 0.5
done
stop TERM
echo "--- Done s15b"
