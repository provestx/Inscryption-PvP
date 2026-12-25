#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
g="${GAME_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/Inscryption}"
m="${MAC_MANAGED:-$g/Inscryption.app/Contents/Resources/Data/Managed}"
sdk=$(dotnet --list-sdks | grep "^10\." | tail -1 | sed -E 's/^([^ ]+) \[(.*)\]$/\2\/\1/')
refs=()
for n in mscorlib netstandard UnityEngine System System.Core Assembly-CSharp Sirenix.Serialization UnityEngine.CoreModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule com.rlabrecque.steamworks.net; do refs+=("-r:$m/$n.dll");done
for f in out/macOS/BepInEx/plugins/*.dll;do refs+=("-r:$f");done
dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -target:library -out:qa/Watch.dll "${refs[@]}" -r:"$g/BepInEx/core/BepInEx.dll" -r:"$g/BepInEx/core/0Harmony.dll" qa/Watch.cs.txt
q=$(mktemp -d /tmp/pvp11.XXXXXX)
echo "$q" >qa/path$1
for side in host join;do
 d="$q/$side";mkdir -p "$d/BepInEx/plugins"
 cp -cR "$g/Inscryption.app" "$g/run_bepinex.sh" "$g/libdoorstop.dylib" "$d/"
 cp -cR "$g/BepInEx/core" "$d/BepInEx/"
 cp out/macOS/BepInEx/plugins/*.dll qa/Watch.dll "$d/BepInEx/plugins/"
 (cd "$d"; export TRAIL_SIDE="$side" QA_ACT="$1" SteamAppId=1092790 SteamGameId=1092790; ./run_bepinex.sh "$d/Inscryption.app" -screen-fullscreen 0 -screen-width 800 -screen-height 500 -logFile "$d/game.log" >start.log 2>&1) &
 sleep 2
done
wait
