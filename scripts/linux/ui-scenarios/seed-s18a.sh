#!/usr/bin/env bash
# Seed for s18a ($1 = sandbox home): Downloads opens in Columns with folders of distinct row counts (5, 4, 1, 3, 2) and one nested subfolder (2 rows).
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads/FiveItems/SubTwo" "$home/Downloads/FourItems" "$home/Downloads/OneItem" "$home/Downloads/ThreeItems" "$home/Downloads/TwoItems" "$home/.local/share/creel"
printf 's1\n' >"$home/Downloads/FiveItems/SubTwo/s1.txt"
printf 's2\n' >"$home/Downloads/FiveItems/SubTwo/s2.txt"
for f in alpha.txt bravo.txt charlie.txt delta.txt; do printf '%s\n' "$f" >"$home/Downloads/FiveItems/$f"; done
for f in north.txt south.txt east.txt west.txt; do printf '%s\n' "$f" >"$home/Downloads/FourItems/$f"; done
printf 'single\n' >"$home/Downloads/OneItem/single.txt"
for f in red.txt green.txt blue.txt; do printf '%s\n' "$f" >"$home/Downloads/ThreeItems/$f"; done
for f in first.txt second.txt; do printf '%s\n' "$f" >"$home/Downloads/TwoItems/$f"; done
prefs=""
for p in "$home/Downloads" "$home/Downloads/FiveItems" "$home/Downloads/FiveItems/SubTwo" "$home/Downloads/FourItems" "$home/Downloads/OneItem" "$home/Downloads/ThreeItems" "$home/Downloads/TwoItems"; do
	prefs+=",{\"FilePath\":\"$p\",\"Preferences\":{\"LayoutMode\":3,\"IsAdaptiveLayoutOverridden\":true}}"
done
printf '[%s]' "${prefs#,}" >"$home/.local/share/creel/layoutpreferences.json"
