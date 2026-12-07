
#!/bin/bash

set -euo pipefail

echo "======================================"
echo " GAAPP AUTOMATIC TESTFLIGHT UPLOAD"
echo "======================================"

# 1. Validate IPA
if [ -z "${UNITY_PLAYER_PATH:-}" ]; then
    echo "ERROR: UNITY_PLAYER_PATH is missing"
    exit 1
fi

if [ ! -f "$UNITY_PLAYER_PATH" ]; then
    echo "ERROR: IPA does not exist: $UNITY_PLAYER_PATH"
    exit 1
fi

echo "IPA: $UNITY_PLAYER_PATH"
echo "Build number: ${UCB_BUILD_NUMBER:-unknown}"

# 2. Validate App Store Connect credentials
: "${ASC_KEY_ID:?Missing ASC_KEY_ID}"
: "${ASC_ISSUER_ID:?Missing ASC_ISSUER_ID}"
: "${ASC_PRIVATE_KEY_BASE64:?Missing ASC_PRIVATE_KEY_BASE64}"

echo "App Store Connect credentials found."

# 3. Generate temporary Fastlane API key JSON
API_KEY_JSON=$(mktemp "${TMPDIR:-/tmp}/asc-key-XXXXXX.json")
export API_KEY_JSON

trap 'rm -f "$API_KEY_JSON"' EXIT

ruby -rbase64 -rjson -e '
  key = Base64.decode64(ENV.fetch("ASC_PRIVATE_KEY_BASE64"))

  abort "Invalid private key" unless key.include?("BEGIN PRIVATE KEY")

  data = {
    key_id: ENV.fetch("ASC_KEY_ID"),
    issuer_id: ENV.fetch("ASC_ISSUER_ID"),
    key: key,
    duration: 1200,
    in_house: false
  }

  File.write(ENV.fetch("API_KEY_JSON"), JSON.pretty_generate(data))
'

chmod 600 "$API_KEY_JSON"

echo "Fastlane API authentication configured."

# 4. Install Fastlane if necessary
if ! command -v fastlane >/dev/null 2>&1; then
    echo "Installing Fastlane..."
    gem install fastlane --no-document
fi

echo "Fastlane version:"
fastlane --version

# 5. Upload to TestFlight
echo "======================================"
echo " UPLOADING IPA TO TESTFLIGHT"
echo "======================================"

fastlane pilot upload \
    --ipa "$UNITY_PLAYER_PATH" \
    --api_key_path "$API_KEY_JSON" \
    --skip_waiting_for_build_processing

echo "======================================"
echo " TESTFLIGHT UPLOAD COMPLETED"
echo "======================================"
