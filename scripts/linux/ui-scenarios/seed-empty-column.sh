#!/usr/bin/env bash
# Seed for the empty folder column scenario ($1 = sandbox home): deep path in Columns layout ending in an empty folder.
set -euo pipefail
home="$1"
base="$home/Downloads/col1/col2/col3/col4/empty"
mkdir -p "$base" "$home/.local/share/creel"
for d in "$home/Downloads" "$home/Downloads/col1" "$home/Downloads/col1/col2" "$home/Downloads/col1/col2/col3" "$home/Downloads/col1/col2/col3/col4"; do
	printf 'item\n' >"$d/sibling.txt"
done
printf '[{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}}]' \
	"$home/Downloads" "$home/Downloads/col1" "$home/Downloads/col1/col2" "$home/Downloads/col1/col2/col3" "$home/Downloads/col1/col2/col3/col4" "$base" \
	>"$home/.local/share/creel/layoutpreferences.json"
