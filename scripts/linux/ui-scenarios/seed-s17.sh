#!/usr/bin/env bash
# Seed for s17a/s17b ($1 = sandbox home): Downloads opens in Columns with a direct subfolder ZebraLongFolderName, a sibling folder, and a parent file.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads/ZebraLongFolderName" "$home/Downloads/OtherFolder" "$home/.local/share/creel"
printf 'target\n' >"$home/Downloads/ZebraLongFolderName/target.txt"
printf 'other\n' >"$home/Downloads/ZebraLongFolderName/other.txt"
printf 'keep\n' >"$home/Downloads/OtherFolder/keep.txt"
printf 'outside\n' >"$home/Downloads/outside.txt"
printf '[{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}}]' \
	"$home/Downloads" "$home/Downloads/ZebraLongFolderName" "$home/Downloads/OtherFolder" >"$home/.local/share/creel/layoutpreferences.json"
