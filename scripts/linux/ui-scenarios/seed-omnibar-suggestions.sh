#!/usr/bin/env bash
# Seed for the Omnibar stale-suggestions scenario ($1 = sandbox home): distinct subfolders so stale suggestions stand out.
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads/AlphaFolder/UniqueSubAlpha" "$home/Downloads/BetaFolder/UniqueSubBeta"
