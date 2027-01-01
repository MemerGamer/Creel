#!/usr/bin/env bash
# Seed for the rename-during-watcher-burst scenario ($1 = sandbox home): zeta.txt sorts after the n0001..n0040 files created during renaming.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads"
printf 'hello\n' >"$home/Downloads/zeta.txt"
