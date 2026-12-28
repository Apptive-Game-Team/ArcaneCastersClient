#!/usr/bin/env bash
set -euo pipefail
source_app=$1
archive=$2
mkdir -p verify-app/ArcaneCasters.app
target=verify-app/ArcaneCasters.app
unzip -q "$archive" -d "$target"
diff -qr --no-dereference "$source_app" "$target"
test -x "$target/Contents/MacOS/ArcaneCasters"
test -x "$target/Contents/Resources/Data/StreamingAssets/DesktopUpdater/ArcaneUpdater"
