#!/bin/bash
set -eu
cd "$(dirname "$0")"
if [[ ! -f Inscryption.app/Contents/Resources/Data/Managed/Assembly-CSharp.dll ]]; then
    echo "请把补丁文件夹里的全部内容复制到 Inscryption.app 旁边，再从那里打开「启动联机.command」。"
    exit 1
fi
for file in libdoorstop.dylib run_bepinex.sh BepInEx/core/BepInEx.Preloader.dll BepInEx/plugins/{InscryptionRunPvP,Fix11,Dual}.dll; do
    if [[ ! -s "$file" ]]; then
        echo "缺少 $file，请重新解压完整的 macOS 补丁。"
        exit 1
    fi
done
export SteamAppId=1092790 SteamGameId=1092790
exec /bin/sh ./run_bepinex.sh "$PWD/Inscryption.app" "$@"
