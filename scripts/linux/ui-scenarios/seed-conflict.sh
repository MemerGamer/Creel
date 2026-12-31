#!/usr/bin/env bash
# Seed for the conflict dialog scenarios ($1 = sandbox home): src and dest both hold alpha.txt and beta.txt with distinct bytes.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads/src" "$home/Downloads/dest"
printf 'NEW_ALPHA_BYTES\n' >"$home/Downloads/src/alpha.txt"
printf 'NEW_BETA_BYTES\n' >"$home/Downloads/src/beta.txt"
printf 'OLD_ALPHA_BYTES\n' >"$home/Downloads/dest/alpha.txt"
printf 'OLD_BETA_BYTES\n' >"$home/Downloads/dest/beta.txt"
