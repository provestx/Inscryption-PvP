# 构建依赖

- mod/ 存放补丁直接读取的两个平台各 13 个 1.0 MOD 程序集，沿用[原 MIT 许可证](../../LICENSE)。这些是构建输入，不含旧安装包，不能单独作为 1.1 安装。
- core/ 存放本次实际编译所用的三个库，取自 [BepInEx 5.4.23.6](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6)。包括 BepInEx.dll、[HarmonyX 2.9.0](https://github.com/BepInEx/HarmonyX/tree/v2.9.0) 的 0Harmony.dll 和 [Mono.Cecil 0.10.4](https://github.com/jbevain/cecil/tree/0.10.4) 的 Mono.Cecil.dll。许可证见 [core/licenses](core/licenses/)。游戏运行仍需要安装对应平台完整的 BepInEx 5。
- SHA256SUMS.txt 用于核对上述输入。game.sha256 记录此次两端直接引用的游戏程序集校验值，路径前缀表示对应平台的 Managed 目录。Windows 使用其自带的 Steamworks 类型，macOS 另外引用 com.rlabrecque.steamworks.net.dll。
