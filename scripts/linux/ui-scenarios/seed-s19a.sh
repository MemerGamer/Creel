#!/usr/bin/env bash
# Seed for s19a ($1 = sandbox home): DetailsThree, DetailsEmpty (Details) and ColTest (Columns) to verify keyboard focus after delete and cancel.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads/DetailsThree" "$home/Downloads/DetailsEmpty" "$home/Downloads/ColTest/ColTwo" "$home/.local/share/creel"
printf 'a\n' >"$home/Downloads/DetailsThree/a.txt"
printf 'b\n' >"$home/Downloads/DetailsThree/b.txt"
printf 'c\n' >"$home/Downloads/DetailsThree/c.txt"
printf 'keep\n' >"$home/Downloads/DetailsThree/cancel_keep.txt"
printf 'copy\n' >"$home/Downloads/DetailsThree/copy_src.txt"
printf 'empty\n' >"$home/Downloads/DetailsEmpty/empty_me.txt"
printf 'one\n' >"$home/Downloads/ColTest/ColTwo/one.txt"
printf 'two\n' >"$home/Downloads/ColTest/ColTwo/two.txt"
printf 'outside\n' >"$home/Downloads/ColTest/outside.txt"
printf '[{"FilePath":"%s","Preferences":{"LayoutMode":0,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":0,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":0,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}},{"FilePath":"%s","Preferences":{"LayoutMode":3,"IsAdaptiveLayoutOverridden":true}}]' \
	"$home/Downloads" \
	"$home/Downloads/DetailsThree" \
	"$home/Downloads/DetailsEmpty" \
	"$home/Downloads/ColTest" \
	"$home/Downloads/ColTest/ColTwo" \
	>"$home/.local/share/creel/layoutpreferences.json"
