#!/usr/bin/env bash
# Zips GameData/StrutAll and writes a matching StrutAll.ckan (with size + hashes).
# Usage: ./package.sh 0.0.1
set -euo pipefail
cd "$(dirname "$0")"

VERSION="${1:?Usage: ./package.sh <version>}"
REPO="FaradayMicrosystems/ksp-ckan-strutting-my-attachments"
ZIP="StrutAll-${VERSION}.zip"

[ -f GameData/StrutAll/Plugins/StrutAll.dll ] || { echo "Run ./build.sh first"; exit 1; }

mkdir -p dist
rm -f "dist/$ZIP"
cp LICENSE GameData/StrutAll/LICENSE.txt
(cd . && zip -qr -X "dist/$ZIP" GameData/StrutAll)

SIZE=$(stat -c %s "dist/$ZIP")
SHA1=$(sha1sum "dist/$ZIP" | cut -d' ' -f1 | tr a-f A-F)
SHA256=$(sha256sum "dist/$ZIP" | cut -d' ' -f1 | tr a-f A-F)

sed -e "s|@VERSION@|$VERSION|g" \
    -e "s|@DOWNLOAD@|https://github.com/$REPO/releases/download/v$VERSION/$ZIP|g" \
    -e "s|@SIZE@|$SIZE|g" \
    -e "s|@SHA1@|$SHA1|g" \
    -e "s|@SHA256@|$SHA256|g" \
    StrutAll.ckan.in > dist/StrutAll.ckan

echo "dist/$ZIP  ($SIZE bytes)"
echo "dist/StrutAll.ckan"
