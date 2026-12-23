#!/bin/bash
# The headless Blender the models are made in: MCP port 9896, below-normal priority. Leave it running in the background.
cd "$(dirname "$0")/../out/blender" 2>/dev/null || { mkdir -p "$(dirname "$0")/../out/blender" && cd "$(dirname "$0")/../out/blender"; }
export BLENDER_USER_RESOURCES="$(cygpath -w "$PWD/user")"
exec nice -n 10 "${BLENDER_EXE:-/e/SteamLibrary/steamapps/common/Blender/blender.exe}" --background --online-mode --command blender_mcp --port 9896
