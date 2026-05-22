#!/usr/bin/env bash
set -euo pipefail
SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
SRC_DIR="$SCRIPT_DIR/src/main/java"
OUT_DIR="$SCRIPT_DIR/out"
mkdir -p "$OUT_DIR"

find "$SRC_DIR" -name '*.java' > "$OUT_DIR/sources.txt"
javac -encoding UTF-8 -d "$OUT_DIR" @"$OUT_DIR/sources.txt"
echo "Derleme tamamlandi. Calistirmak icin: ./run.sh"
