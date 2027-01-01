#!/usr/bin/env bash
# Seed for the address bar path suggestions scenario ($1 = sandbox home).
set -euo pipefail
home="$1"
mkdir -p "$home/Downloads/ZebraLongFolderName/InnerSubfolder" "$home/Downloads/OtherFolder"
: > "$home/Downloads/ZebraLongFolderName/target.txt"
: > "$home/Downloads/outside.txt"
