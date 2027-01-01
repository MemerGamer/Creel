#!/usr/bin/env bash
# Seed for the Info pane item count scenario ($1 = sandbox home): Downloads starts with two files.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads"
printf 'one\n' >"$home/Downloads/one.txt"
printf 'two\n' >"$home/Downloads/two.txt"
