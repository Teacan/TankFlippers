#!/bin/bash
# sit.sh <function in sitters.py> ...   renders the models for the pictures (without a window). The models come from: Tools/seq.sh models
cd "$(dirname "$0")/../.."
export BLENDER_USER_RESOURCES="$(cygpath -w "$PWD/Tools/out/blender/user")"; mkdir -p Tools/out/blender/user
nice -n 10 "${BLENDER_EXE:-/e/SteamLibrary/steamapps/common/Blender/blender.exe}" --background --factory-startup --python "$(cygpath -w "$PWD/Tools/art/sitters.py")" -- "$@" 2>&1 | grep -E "^CUT|Error|error|line [0-9]+|DONE"
