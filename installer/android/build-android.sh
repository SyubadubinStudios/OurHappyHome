#!/usr/bin/env bash
# Our Happy Home - builds the signed Android packages (Windows Git Bash, Linux or macOS):
#   artifacts/OurHappyHome-<version>.aab        (upload to Google Play)
#   artifacts/OurHappyHome-<version>.apk        (sideload / testing; arm64 + x86_64)
#
# Needs the .NET 10 Android workload, the Android SDK and the upload key:
#   OHH_KEYSTORE           path to the upload keystore (.jks), kept outside the repository
#   OHH_KEYSTORE_PASSWORD  keystore password
#   OHH_KEY_PASSWORD       key password (same as the keystore password when created with keytool -storetype PKCS12)
# Bump <ApplicationVersion> (versionCode) in src/OurHappyHome.Android/OurHappyHome.Android.csproj before
# every Play upload; Play rejects a versionCode it has already seen.
set -euo pipefail
VERSION="${1:-1.5.0}"
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
ART="$ROOT/artifacts"
OUT="$ART/publish/android"

: "${OHH_KEYSTORE:?set OHH_KEYSTORE to the upload keystore}"
: "${OHH_KEYSTORE_PASSWORD:?set OHH_KEYSTORE_PASSWORD}"
: "${OHH_KEY_PASSWORD:=$OHH_KEYSTORE_PASSWORD}"
export OHH_KEY_PASSWORD

echo "Building Our Happy Home $VERSION for Android..."
rm -rf "$OUT"
dotnet publish "$ROOT/src/OurHappyHome.Android" -c Release -p:Version="$VERSION" \
  -p:AndroidKeyStorePath="$OHH_KEYSTORE" -p:AndroidKeyAliasName=upload -o "$OUT"

mkdir -p "$ART"
cp "$OUT/com.syubadubin.ourhappyhome-Signed.aab" "$ART/OurHappyHome-$VERSION.aab"
apk="$(ls "$OUT"/*-Signed.apk | head -1)"
cp "$apk" "$ART/OurHappyHome-$VERSION.apk"
ls -l "$ART/OurHappyHome-$VERSION.aab" "$ART/OurHappyHome-$VERSION.apk"
