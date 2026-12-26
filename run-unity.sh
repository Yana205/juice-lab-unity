#!/bin/bash
# Runs Unity with no window. Usage: ./run-unity.sh <log name> <unity arguments...>
# Examples are in the README, "Build it from nothing".
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.14f1/Unity.app/Contents/MacOS/Unity}"
cd "$(dirname "$0")" || exit 1
mkdir -p Logs
name="$1"; shift
"$UNITY" -batchmode -projectPath "$(pwd)" -logFile "Logs/$name.log" "$@"
code=$?
echo "Unity exited with $code. Log: Logs/$name.log"
exit $code
