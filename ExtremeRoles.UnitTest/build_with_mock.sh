#!/usr/bin/env bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
MOCK_DIR="$SCRIPT_DIR/.mockbuilder"
ASSET_NAME="MockedAmongUs-linux-x64.zip"
ZIP_PATH="$MOCK_DIR/$ASSET_NAME"
TARGET_PROJ="$REPO_ROOT/ExtremeRoles"
CONFIG="Debug"
LOG_LEVEL="None"

while [[ $# -gt 0 ]]; do
    case "$1" in
        -l|--log-level|--loglevel)
            if [[ $# -lt 2 ]]; then
                echo "Error: $1 requires a log level value (Debug, Info, Warning, Error, None)." >&2
                exit 1
            fi
            LOG_LEVEL="$2"
            shift 2
            ;;
        --log-level=*|--loglevel=*)
            LOG_LEVEL="${1#*=}"
            shift
            ;;
        *)
            echo "Error: Unknown argument '$1'." >&2
            exit 1
            ;;
    esac
done

case "$LOG_LEVEL" in
    Debug|Info|Warning|Error|None)
        ;;
    *)
        echo "Error: Invalid log level '$LOG_LEVEL'. Allowed values: Debug, Info, Warning, Error, None." >&2
        exit 1
        ;;
esac

mkdir -p "$MOCK_DIR"

BUILDER_EXEC=""
if [ -f "$MOCK_DIR/MockedAmongUs.Builder" ]; then
    BUILDER_EXEC="$MOCK_DIR/MockedAmongUs.Builder"
elif [ -f "$MOCK_DIR/MockedAmongUs.Builder.dll" ]; then
    BUILDER_EXEC="$MOCK_DIR/MockedAmongUs.Builder.dll"
fi

if [ -z "$BUILDER_EXEC" ]; then
    echo "Mock builder not found in $MOCK_DIR. Fetching latest release..."

    TESTABLE_AMONG_US_ACCESS="${TestableAmongUsAccess:-}"
    if [ -z "$TESTABLE_AMONG_US_ACCESS" ]; then
        while IFS= read -r var_name; do
            var_lower="$(printf '%s' "$var_name" | tr '[:upper:]' '[:lower:]')"
            if [ "$var_lower" = "testableamongusaccess" ] && [ -n "${!var_name:-}" ]; then
                TESTABLE_AMONG_US_ACCESS="${!var_name}"
                break
            fi
        done < <(compgen -e)
    fi

    RELEASE_JSON=""
    # Try without token first
    RELEASE_JSON=$(curl -sSL "https://api.github.com/repos/yukieiji/TestableAmongUsModBuilder/releases/latest" 2>/dev/null || true)

    # Check if response contains valid asset info
    if ! echo "$RELEASE_JSON" | grep -q "$ASSET_NAME"; then
        echo "Fetching release info without token failed. Trying with TestableAmongUsAccess token..."
        if [ -n "$TESTABLE_AMONG_US_ACCESS" ]; then
            RELEASE_JSON=$(curl -sSL -H "Authorization: token $TESTABLE_AMONG_US_ACCESS" "https://api.github.com/repos/yukieiji/TestableAmongUsModBuilder/releases/latest")
        else
            echo "Error: Failed to fetch release info and TestableAmongUsAccess environment variable is not set." >&2
            exit 1
        fi
    fi

    # Extract asset API url and browser download url using python3
    ASSET_INFO=$(python3 -c "
import sys, json
data = json.loads(sys.stdin.read())
for asset in data.get('assets', []):
    if asset.get('name') == '$ASSET_NAME':
        print(asset.get('url', '') + '|' + asset.get('browser_download_url', ''))
        sys.exit(0)
sys.exit(1)
" <<< "$RELEASE_JSON" || true)

    if [ -z "$ASSET_INFO" ]; then
        echo "Error: Asset $ASSET_NAME not found in latest release." >&2
        exit 1
    fi

    ASSET_API_URL=$(echo "$ASSET_INFO" | cut -d'|' -f1)
    ASSET_BROWSER_URL=$(echo "$ASSET_INFO" | cut -d'|' -f2)

    # Try downloading without token first
    DOWNLOAD_SUCCESS=0
    if [ -n "$ASSET_BROWSER_URL" ]; then
        curl -sSL "$ASSET_BROWSER_URL" -o "$ZIP_PATH" 2>/dev/null || true
        if [ -f "$ZIP_PATH" ] && unzip -t "$ZIP_PATH" >/dev/null 2>&1; then
            DOWNLOAD_SUCCESS=1
        fi
    fi

    if [ "$DOWNLOAD_SUCCESS" -ne 1 ]; then
        echo "Downloading asset without token failed. Retrying with token..."
        if [ -n "$TESTABLE_AMONG_US_ACCESS" ]; then
            curl -sSL -H "Authorization: token $TESTABLE_AMONG_US_ACCESS" -H "Accept: application/octet-stream" "$ASSET_API_URL" -o "$ZIP_PATH"
        else
            echo "Error: Download failed and TestableAmongUsAccess environment variable is not set." >&2
            exit 1
        fi
    fi

    # Verify zip
    if ! unzip -t "$ZIP_PATH" >/dev/null 2>&1; then
        echo "Error: Downloaded zip file is corrupted or invalid." >&2
        exit 1
    fi

    # Extract zip
    unzip -o -q "$ZIP_PATH" -d "$MOCK_DIR"

    # Ensure binary is executable
    if [ -f "$MOCK_DIR/MockedAmongUs.Builder" ]; then
        chmod +x "$MOCK_DIR/MockedAmongUs.Builder"
        BUILDER_EXEC="$MOCK_DIR/MockedAmongUs.Builder"
    elif [ -f "$MOCK_DIR/MockedAmongUs.Builder.dll" ]; then
        BUILDER_EXEC="$MOCK_DIR/MockedAmongUs.Builder.dll"
    fi

    if [ -f "$MOCK_DIR/bin/DllStripper" ]; then
        chmod +x "$MOCK_DIR/bin/DllStripper"
    fi
else
    echo "Mock builder already exists in $MOCK_DIR. Skipping download."
fi

# Run MockedAmongUs.Builder
echo "Running MockedAmongUs.Builder on $TARGET_PROJ ($CONFIG, LogLevel: $LOG_LEVEL)..."
if [ "$BUILDER_EXEC" = "$MOCK_DIR/MockedAmongUs.Builder" ]; then
    "$BUILDER_EXEC" "$TARGET_PROJ" "$CONFIG" --log-level "$LOG_LEVEL"
elif [ -n "$BUILDER_EXEC" ]; then
    dotnet "$BUILDER_EXEC" "$TARGET_PROJ" "$CONFIG" --log-level "$LOG_LEVEL"
else
    echo "Error: MockedAmongUs.Builder executable or DLL not found in extracted files." >&2
    exit 1
fi
