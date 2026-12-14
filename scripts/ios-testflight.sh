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
# Archive ad-hoc signed incl. embedded frameworks (no test devices needed); exportArchive signs it for App Store with Apple Distribution.
# Accept the key with or without the BEGIN/END lines, any spacing
BODY=$(printf '%s' "$ASC_KEY_P8" | sed -e 's/-----[A-Z ]*-----//g' | tr -d ' \r\n\t')
{ echo "-----BEGIN PRIVATE KEY-----"; printf '%s' "$BODY" | fold -w 64; echo; echo "-----END PRIVATE KEY-----"; } > "$KEY"
AUTH=(-allowProvisioningUpdates -authenticationKeyPath "$KEY" -authenticationKeyID "$ASC_KEY_ID" -authenticationKeyIssuerID "$ASC_ISSUER_ID")
ARCHIVE="$RUNNER_TEMP/$SCHEME.xcarchive"

xcodebuild "$KIND" "$CONTAINER" -scheme "$SCHEME" -configuration Release \
  -destination 'generic/platform=iOS' -archivePath "$ARCHIVE" \
  DEVELOPMENT_TEAM="$APPLE_TEAM_ID" CURRENT_PROJECT_VERSION="$BUILD" \
  CODE_SIGN_STYLE=Manual CODE_SIGN_IDENTITY="-" CODE_SIGNING_REQUIRED=NO CODE_SIGNING_ALLOWED=YES PROVISIONING_PROFILE_SPECIFIER="" \
  archive > archive.log 2>&1 || { grep -nE "error:|warning: .*provision" archive.log | head -60; tail -30 archive.log; exit 1; }
tail -3 archive.log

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
