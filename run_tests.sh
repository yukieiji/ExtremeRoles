#!/usr/bin/env bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LOG_LEVEL="None"
TEST_ARGS=()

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
        --)
            TEST_ARGS+=("$@")
            break
            ;;
        *)
            TEST_ARGS+=("$1")
            shift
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

echo "=== Building ExtremeRoles with Mock ==="
bash "$SCRIPT_DIR/ExtremeRoles.UnitTest/build_with_mock.sh" --log-level "$LOG_LEVEL"

echo "=== Running Unit Tests ==="
dotnet test --project "$SCRIPT_DIR/ExtremeRoles.UnitTest/ExtremeRoles.UnitTest.csproj" "${TEST_ARGS[@]}"
