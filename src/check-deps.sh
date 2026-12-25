#!/bin/bash
set -eu
cd "$(dirname "$0")"
for cmd in shasum python3 dotnet; do
  command -v "$cmd" >/dev/null || { echo "缺少 $cmd，请查看 src/README.md" >&2; exit 1; }
done
dotnet --list-sdks | grep '^10\.' || { echo '需要 .NET SDK 10' >&2; exit 1; }
(cd deps && shasum -a 256 -c SHA256SUMS.txt)
g="${GAME_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/Inscryption}"
mac="${MAC_MANAGED:-$g/Inscryption.app/Contents/Resources/Data/Managed}"
win="${WIN_MANAGED:-$g/Inscryption_Data/Managed}"
failed=0
for platform in macOS Windows; do
  if [[ "$platform" = macOS ]]; then dir="$mac"; else dir="$win"; fi
  echo "$platform: $dir"
  if [[ ! -d "$dir" ]]; then
    echo "找不到 Managed 目录，请检查 MAC_MANAGED 和 WIN_MANAGED" >&2
    failed=1
    continue
  fi
  for manifest in deps/game.sha256 deps/runtime.sha256; do
    sed -n "s|  $platform/|  |p" "$manifest" | (cd "$dir" && shasum -a 256 -c -) || failed=1
  done
done
if [[ $failed != 0 ]]; then
  echo '未通过 1.1 基线检查，请核对平台、缺失文件和游戏版本。' >&2
  exit 1
fi
