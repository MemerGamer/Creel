#!/usr/bin/env bash
# Seed for the empty search scenario ($1 = sandbox home): three files in Downloads.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads"
for f in alpha beta gamma; do printf '%s\n' "$f" >"$home/Downloads/$f.txt"; done
