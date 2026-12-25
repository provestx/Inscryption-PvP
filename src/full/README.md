# 从 v1.2 源码制作独立补丁

先按[构建指南](../README.md)配置两端游戏程序集及 .NET SDK，再在仓库根目录执行以下命令。构建机需要 Python 3.9+，模拟测试另需 POSIX 环境、Bash 和 unzip。玩家无需这些工具。

```sh
bash src/build.sh
python3 src/full/package.py
python3 src/full/test.py
```

脚本从 src/out 读取刚编译的两套插件，下载并校验[BepInEx 5.4.23.6](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) 和 [UnityDoorstop 4.6.0 源码](https://github.com/NeighTools/UnityDoorstop/tree/v4.6.0)。首次下载后缓存到 src/out/downloads。用 `--cache` 和 `--dest` 指定其他路径。两个 ZIP 输出到仓库根目录。来源清单保留首次发布时的插件包地址，仅作历史记录，构建无需下载旧插件包。

完整包保留 BepInEx 核心和平台启动文件，附带上游许可证及 Doorstop 源码。其余许可证来自 [MonoMod](https://github.com/MonoMod/MonoMod/blob/v22.01.29.01/LICENSE)、[BepInEx.Harmony](https://github.com/BepInEx/BepInEx.Harmony/blob/d4cdcb4cdeac14a0b77012165f5f5a9f5032a9fa/LICENSE) 和仓库 deps/core/licenses。

模拟测试覆盖解压、平台插件、加载器配置、启动脚本参数和移除补丁。正式发布前仍需在 Steam 纯净游戏上检查 Windows、macOS 首次启动、VS 入口、跨平台建房对战和卸载后原版启动。未验证其他商店或平台。
