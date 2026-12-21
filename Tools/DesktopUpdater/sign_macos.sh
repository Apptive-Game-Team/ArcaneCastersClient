#!/usr/bin/env bash
# Ad-hoc signing only. Run after adding every helper and configuration file.
set -euo pipefail
app=${1:?missing app path}
shift
tmp=$(mktemp -d)
trap 'rm -f "$tmp"/{archive,rcodesign}; rmdir "$tmp"' EXIT
curl -fsSL --retry 3 -o "$tmp/archive" \
  https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign/0.29.0/apple-codesign-0.29.0-x86_64-unknown-linux-musl.tar.gz
echo "dbe85cedd8ee4217b64e9a0e4c2aef92ab8bcaaa41f20bde99781ff02e600002  $tmp/archive" | sha256sum -c -
tar -xOzf "$tmp/archive" --wildcards '*/rcodesign' > "$tmp/rcodesign"
chmod +x "$tmp/rcodesign"
main=$(python3 -c 'import plistlib,sys; print(plistlib.load(open(sys.argv[1], "rb"))["CFBundleExecutable"])' "$app/Contents/Info.plist")
test -n "$main" && test "$main" = "$(basename "$main")" || exit 1
chmod +x "$app/Contents/MacOS/$main"
"$tmp/rcodesign" sign "$app"
test -s "$app/Contents/_CodeSignature/CodeResources"
for binary in "MacOS/$main" Frameworks/UnityPlayer.dylib "$@"; do
  path="$app/Contents/$binary"
  format=$(file -b "$path")
  echo "$binary $format"
  [[ "$format" == *Mach-O*arm64* && "$format" != *x86_64* ]]
  # rcodesign verify expects a CMS certificate even for ad-hoc signatures.
  python3 "$(dirname "$0")/verify_macos.py" "$path"
done
