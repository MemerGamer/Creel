#!/usr/bin/env bash
# Seed for the deep Columns focus scenario ($1 = sandbox home): d1/d2/d3/leaf.txt with Columns mode configured on every folder along the path.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads/d1/d2/d3" "$home/.local/share/creel"
printf 'top\n' >"$home/Downloads/top.txt"
printf 'mid1\n' >"$home/Downloads/d1/mid1.txt"
printf 'mid2\n' >"$home/Downloads/d1/d2/mid2.txt"
printf 'leaf\n' >"$home/Downloads/d1/d2/d3/leaf.txt"
printf '[{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}}]' \
	"$home/Downloads" "$home/Downloads/d1" "$home/Downloads/d1/d2" "$home/Downloads/d1/d2/d3" \
	>"$home/.local/share/creel/layoutpreferences.json"
