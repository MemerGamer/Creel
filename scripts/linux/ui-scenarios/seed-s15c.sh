#!/usr/bin/env bash
# Seed for s15c ($1 = sandbox home): Downloads opens in Columns with folders F1..F8, each containing one file.
set -euo pipefail
home="$1"
mkdir -p "$home/.local/share/creel"
prefs=""
for i in $(seq 1 8); do
	mkdir -p "$home/Downloads/F$i"
	printf 'item %s\n' "$i" >"$home/Downloads/F$i/f${i}_item.txt"
	prefs+=",{\"FilePath\":\"$home/Downloads/F$i\",\"Preferences\":{\"LayoutMode\":3,\"IsAdaptiveLayoutOverridden\":true}}"
done
printf '[{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}}%s]' "$home/Downloads" "$prefs" \
	>"$home/.local/share/creel/layoutpreferences.json"
