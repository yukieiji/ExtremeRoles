#!/usr/bin/env bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

COVERAGE_CONFIG="$SCRIPT_DIR/ExtremeRoles.UnitTest/coverage.config"
UNIT_TEST_PROJ="$SCRIPT_DIR/ExtremeRoles.UnitTest/ExtremeRoles.UnitTest.csproj"
DEBUG_API_TEST_PROJ="$SCRIPT_DIR/ExtremeRoles.DebugApi.UnitTest/ExtremeRoles.DebugApi.UnitTest.csproj"

EXTRA_ARGS=("$@")
if [[ ${#EXTRA_ARGS[@]} -gt 0 && "${EXTRA_ARGS[0]}" == "--" ]]; then
    EXTRA_ARGS=("${EXTRA_ARGS[@]:1}")
fi

HAS_DEBUG_API_FILTER=false
for arg in "${EXTRA_ARGS[@]}"; do
    if [[ "$arg" == *"ExtremeRoles.DebugApi.UnitTest"* ]]; then
        HAS_DEBUG_API_FILTER=true
        break
    fi
done

if [[ "$HAS_DEBUG_API_FILTER" == true ]]; then
    echo "=== Running DebugApi Unit Tests with Coverage ==="
    dotnet test --project "$DEBUG_API_TEST_PROJ" -- \
      --coverage \
      --coverage-output-format cobertura \
      --coverage-output debugapi.coverage.cobertura.xml \
      "${EXTRA_ARGS[@]}"
elif [[ ${#EXTRA_ARGS[@]} -eq 0 ]]; then
    echo "=== Building ExtremeRoles with Mock ==="
    bash "$SCRIPT_DIR/ExtremeRoles.UnitTest/build_with_mock.sh"

    echo "=== Running Unit Tests with Coverage ==="
    dotnet test --project "$UNIT_TEST_PROJ" -- \
      --coverage \
      --coverage-output-format cobertura \
      --coverage-output coverage.cobertura.xml \
      --coverage-settings "$COVERAGE_CONFIG"

    echo "=== Running DebugApi Unit Tests with Coverage ==="
    dotnet test --project "$DEBUG_API_TEST_PROJ" -- \
      --coverage \
      --coverage-output-format cobertura \
      --coverage-output debugapi.coverage.cobertura.xml
else
    echo "=== Building ExtremeRoles with Mock ==="
    bash "$SCRIPT_DIR/ExtremeRoles.UnitTest/build_with_mock.sh"

    echo "=== Running Unit Tests with Coverage ==="
    dotnet test --project "$UNIT_TEST_PROJ" -- \
      --coverage \
      --coverage-output-format cobertura \
      --coverage-output coverage.cobertura.xml \
      --coverage-settings "$COVERAGE_CONFIG" \
      "${EXTRA_ARGS[@]}"
fi
