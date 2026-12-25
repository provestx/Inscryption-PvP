#!/bin/bash
set -eu
cd "$(dirname "$0")"
g="${GAME_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/Inscryption}"
c="$PWD/deps/core"
(cd deps && shasum -a 256 -c SHA256SUMS.txt)
sdk=$(dotnet --list-sdks | grep "^10\." | tail -1 | sed -E 's/^([^ ]+) \[(.*)\]$/\2\/\1/')
for dir in patch verify test;do cp "$c/Mono.Cecil.dll" "$dir/"; dotnet build "$dir" -v:q;done
tool=patch/bin/Debug/net10.0/float.dll
for os in macOS Windows;do
 p="$os/BepInEx/plugins"
 m="${MAC_MANAGED:-$g/Inscryption.app/Contents/Resources/Data/Managed}"
 if [[ "$os" = Windows ]];then m="${WIN_MANAGED:-$g/Inscryption_Data/Managed}";fi
 mkdir -p "out/$p" "refs/$os"
 dotnet "$tool" "deps/mod/$p" "refs/$os"
 refs=()
 for n in mscorlib netstandard UnityEngine System System.Core Assembly-CSharp Sirenix.Serialization UnityEngine.CoreModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule; do refs+=("-r:$m/$n.dll");done
 if [[ "$os" = macOS ]];then refs+=("-r:$m/com.rlabrecque.steamworks.net.dll");fi
 dotnet "$sdk/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -target:library -optimize+ -deterministic -out:"out/$p/Fix11.dll" "${refs[@]}" -r:"deps/mod/$p/InscryptionRunPvP.dll" -r:"refs/$os/Dual.dll" -r:"$c/BepInEx.dll" -r:"$c/0Harmony.dll" Fix.cs.txt
 dotnet "$tool" "deps/mod/$p" "out/$p" "out/$p/Fix11.dll"
 for dir in verify test; do dotnet "$dir/bin/Debug/net10.0/float.dll" "$PWD/out/$p" "$m" "$c";done
done
