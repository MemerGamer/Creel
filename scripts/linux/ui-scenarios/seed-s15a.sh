#!/usr/bin/env bash
# Seed for s15a ($1 = sandbox home): Downloads holds 300 files in the default Details layout.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads"
for i in $(seq -f '%03g' 0 299); do echo "$i" >"$home/Downloads/f$i.txt"; done
