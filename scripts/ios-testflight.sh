#!/bin/bash
# Archive an iOS app and upload it to TestFlight using an App Store Connect API key.
# Usage: ios-testflight.sh <-project X.xcodeproj | -workspace X.xcworkspace> <scheme> <build-number>
# Needs env: ASC_KEY_ID, ASC_ISSUER_ID, ASC_KEY_P8 (contents of the .p8 file), APPLE_TEAM_ID
set -euo pipefail
KIND="$1"; CONTAINER="$2"; SCHEME="$3"; BUILD="$4"

for v in ASC_KEY_ID ASC_ISSUER_ID ASC_KEY_P8 APPLE_TEAM_ID; do
  if [ -z "${!v:-}" ]; then echo "::error::Missing secret $v — add it in GitHub → Settings → Secrets → Actions"; exit 1; fi
done

KEY="$RUNNER_TEMP/AuthKey_${ASC_KEY_ID}.p8"
# Archive unsigned (no test devices needed); signed for App Store afterwards; exportArchive signs it for App Store with Apple Distribution.
# Accept the key with or without the BEGIN/END lines, any spacing
BODY=$(printf '%s' "$ASC_KEY_P8" | sed -e 's/-----[A-Z ]*-----//g' | tr -d ' \r\n\t')
{ echo "-----BEGIN PRIVATE KEY-----"; printf '%s' "$BODY" | fold -w 64; echo; echo "-----END PRIVATE KEY-----"; } > "$KEY"
AUTH=(-allowProvisioningUpdates -authenticationKeyPath "$KEY" -authenticationKeyID "$ASC_KEY_ID" -authenticationKeyIssuerID "$ASC_ISSUER_ID")
ARCHIVE="$RUNNER_TEMP/$SCHEME.xcarchive"

xcodebuild "$KIND" "$CONTAINER" -scheme "$SCHEME" -configuration Release \
  -destination 'generic/platform=iOS' -archivePath "$ARCHIVE" \
  DEVELOPMENT_TEAM="$APPLE_TEAM_ID" CURRENT_PROJECT_VERSION="$BUILD" \
  CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY="" \
  archive > archive.log 2>&1 || { grep -nE "error:|warning: .*provision" archive.log | head -60; tail -30 archive.log; exit 1; }
tail -3 archive.log

APP=$(ls -d "$ARCHIVE"/Products/Applications/*.app | head -1)
if [ -d "$APP/Frameworks" ]; then
  echo "App embeds frameworks → manual App Store signing"
  BUNDLE_ID=$(/usr/libexec/PlistBuddy -c "Print :CFBundleIdentifier" "$APP/Info.plist")
  W="$RUNNER_TEMP/sign"; mkdir -p "$W"; cd "$W"
  openssl req -new -newkey rsa:2048 -nodes -keyout dist.key -out dist.csr -subj "/CN=CI Distribution/C=JO" 2>/dev/null
  PY=/tmp/py/bin/python
  if ! [ -x "$PY" ] || ! "$PY" -c "import jwt, cryptography, requests" 2>/dev/null; then
    echo "setting up python tools"; python3 -m venv /tmp/py
    /tmp/py/bin/pip install -q --only-binary=:all: --timeout 30 --retries 3 pyjwt cryptography requests
  fi
  echo "requesting distribution certificate + profile"
  KEYFILE="$KEY" BUNDLE_ID="$BUNDLE_ID" "$PY" "$GITHUB_WORKSPACE/scripts/asc_sign.py" create
  openssl x509 -inform DER -in dist.cer -out dist.pem
  P12PW=ci$RANDOM$RANDOM
  openssl pkcs12 -export -legacy -inkey dist.key -in dist.pem -out dist.p12 -passout pass:$P12PW 2>/dev/null || openssl pkcs12 -export -inkey dist.key -in dist.pem -out dist.p12 -passout pass:$P12PW
  KC="$RUNNER_TEMP/ci.keychain-db"; security create-keychain -p ci "$KC"; security set-keychain-settings "$KC"; security unlock-keychain -p ci "$KC"
  security import dist.p12 -k "$KC" -P "$P12PW" -T /usr/bin/codesign
  security set-key-partition-list -S apple-tool:,apple: -s -k ci "$KC" >/dev/null
  security list-keychains -d user -s "$KC" $(security list-keychains -d user | tr -d '"')
  IDENT=$(security find-identity -v -p codesigning "$KC" | awk 'NR==1{print $2}')
  cp profile.mobileprovision "$APP/embedded.mobileprovision"
  security cms -D -i profile.mobileprovision > prof.plist
  /usr/libexec/PlistBuddy -x -c "Print :Entitlements" prof.plist > ent.plist
  find "$APP/Frameworks" -maxdepth 1 \( -name "*.framework" -o -name "*.dylib" \) -print0 | while IFS= read -r -d '' f; do
    codesign -f -s "$IDENT" --keychain "$KC" --timestamp=none "$f"
  done
  codesign -f -s "$IDENT" --keychain "$KC" --entitlements ent.plist --timestamp=none "$APP"
  codesign -v --deep --strict "$APP"
  rm -rf Payload && mkdir Payload && cp -R "$APP" Payload/ && /usr/bin/zip -qry app.ipa Payload
  mkdir -p ~/.appstoreconnect/private_keys && cp "$KEY" ~/.appstoreconnect/private_keys/
  echo "uploading"
  RC=0; xcrun altool --upload-app -f app.ipa -t ios --apiKey "$ASC_KEY_ID" --apiIssuer "$ASC_ISSUER_ID" || RC=$?
  KEYFILE="$KEY" "$PY" "$GITHUB_WORKSPACE/scripts/asc_sign.py" cleanup || true
  security delete-keychain "$KC" || true
  [ $RC -eq 0 ] || exit $RC
  echo "Uploaded $SCHEME build $BUILD to App Store Connect (TestFlight)."
  exit 0
fi

cat > "$RUNNER_TEMP/ExportOptions.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>method</key><string>app-store-connect</string>
  <key>destination</key><string>upload</string>
  <key>teamID</key><string>${APPLE_TEAM_ID}</string>
  <key>signingStyle</key><string>automatic</string>
  <key>manageAppVersionAndBuildNumber</key><false/>
</dict></plist>
EOF

xcodebuild -exportArchive -archivePath "$ARCHIVE" -exportOptionsPlist "$RUNNER_TEMP/ExportOptions.plist" \
  -exportPath "$RUNNER_TEMP/export" "${AUTH[@]}" > export.log 2>&1 || { grep -nE "error|Error" export.log | head -40; tail -30 export.log; exit 1; }
tail -5 export.log
echo "Uploaded $SCHEME build $BUILD to App Store Connect (TestFlight)."
