#!/usr/bin/env bash
set -euo pipefail
SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
OUT_DIR="$SCRIPT_DIR/out"

if [ ! -f "$OUT_DIR/com/ailens/robotvac/Main.class" ]; then
    bash "$SCRIPT_DIR/build.sh"
fi

java -Dfile.encoding=UTF-8 -cp "$OUT_DIR" com.ailens.robotvac.Main
