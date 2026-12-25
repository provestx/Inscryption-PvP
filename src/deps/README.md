# 构建依赖

- mod/ 存放补丁直接读取的两个平台各 13 个 1.0 MOD 程序集，沿用[原 MIT 许可证](../../LICENSE)。这些是构建输入，不含旧安装包，不能单独作为 1.2 安装。
- core/ 存放本次实际编译所用的三个库，取自 [BepInEx 5.4.23.6](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6)。包括 BepInEx.dll、[HarmonyX 2.9.0](https://github.com/BepInEx/HarmonyX/tree/v2.9.0) 的 0Harmony.dll 和 [Mono.Cecil 0.10.4](https://github.com/jbevain/cecil/tree/0.10.4) 的 Mono.Cecil.dll。许可证见 [core/licenses](core/licenses/)。游戏运行仍需要安装对应平台完整的 BepInEx 5。
- SHA256SUMS.txt 用于核对上述输入。game.sha256 记录此次两端直接引用的游戏程序集校验值，路径前缀表示对应平台的 Managed 目录。Windows 使用其自带的 Steamworks 类型，macOS 另外引用 com.rlabrecque.steamworks.net.dll。

## 玩家运行环境

| 依赖 | 获取方式与用途 |
| --- | --- |
| Inscryption 游戏本体 | 保留游戏自带的 Managed 目录。Unity 图像转换、键盘鼠标输入、界面和文字模块均由游戏提供。 |
| 完整的 [BepInEx 5.4.23.6](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) | 这是编译时使用的版本。按平台安装完整加载器。HarmonyX 还引用 `MonoMod.RuntimeDetour.dll` 和 `MonoMod.Utils.dll`，请保留整套 `BepInEx/core`。仓库中的三个编译库不足以启动游戏。 |
| [1.2 插件包](https://github.com/provestx/Inscryption-PvP/releases/tag/v1.2) | 只复制所选平台的 14 个 DLL 到 `BepInEx/plugins`。多个插件声明必须加载 `InscryptionRunPvP.dll`。 |
| Steam 房间 | 双方启动 Steam 并登录。macOS 使用游戏内的 Steamworks.NET，Windows 使用游戏内置类型。无需跨平台复制 DLL。 |

玩家无需安装 .NET SDK、Python 或另找字体包。如果启动后没有 VS 入口，先查看 `BepInEx/LogOutput.log` 中首条加载错误。缺少 MonoMod 时重新安装完整加载器，缺少 Unity 模块时用 Steam 验证游戏文件。

## 开发者检查表

从[构建指南](../README.md)设置两端路径后，在 src 目录运行 `bash check-deps.sh`。该命令只读检查工具与下列文件，实际编译和程序集引用验证由 `bash build.sh` 完成。

| 清单 | 范围 | 来源 |
| --- | --- | --- |
| [SHA256SUMS.txt](SHA256SUMS.txt) | 26 个基线插件和 3 个编译库 | 仓库内的 mod 和 core |
| [game.sha256](game.sha256) | macOS 11 个、Windows 10 个直接编译引用 | 对应平台的 Managed |
| [runtime.sha256](runtime.sha256) | 两端各有 `UnityEngine.ImageConversionModule.dll` 和 `UnityEngine.InputLegacyModule.dll` | 1.2 插件直接引用的另外两个游戏模块 |

两个平台共用的编译引用为 `mscorlib`、`netstandard`、`System`、`System.Core`、`Assembly-CSharp`、`Sirenix.Serialization`、`UnityEngine`、`UnityEngine.CoreModule`、`UnityEngine.IMGUIModule` 和 `UnityEngine.TextRenderingModule`。请保留完整目录供验证器解析间接引用。

若文件存在但 SHA-256 不一致，先核对平台和游戏版本。哈希不同表示输入与 1.1 基线有差异，不能据此判断游戏一定不兼容。不要直接用新哈希覆盖基线。游戏程序集仅在本地使用。
