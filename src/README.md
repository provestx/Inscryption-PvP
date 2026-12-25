# 1.1 开发指南

玩家请下载 [1.1 双平台安装包](https://github.com/provestx/Inscryption-PvP/releases/tag/v1.1)。开发请使用 main 分支。原 v1.1 标签保留发布时的提交，开发材料在发布后补入。

## 从哪里改

| 文件 | 用途 |
| --- | --- |
| [Fix.cs.txt](Fix.cs.txt) | 双平台共用 C# 源码。远征伤害、篝火、衔尾蛇、空容器、Steam 过滤与重试。构建脚本直接编译此文件。 |
| [patch/Program.cs](patch/Program.cs) | Mono.Cecil 补丁程序。修改规则入口、牙齿、彩蛋、协议和版本，并连接 Fix11 的方法。 |
| [verify](verify/) 和 [test](test/) | 检查程序集引用、补丁位置、规则同步、发牌、彩蛋概率、房间码和联机回调。 |
| [reference](reference/) | 由 1.1 发布版还原的 13 个插件的参考代码。排查调用关系时使用，修改这里不会影响构建。 |
| [deps](deps/) | 必需的 MOD 和编译依赖、许可证及文件校验值。 |
| [build.sh](build.sh) 和 [package.py](package.py) | 同一份源码分别编译两个平台，自动检查后输出一个 ZIP。 |

## 重建发布包

在 macOS 下使用 Bash、shasum、Python 3 和 .NET SDK 10。验证环境使用 [SDK 10.0.100](https://dotnet.microsoft.com/download/dotnet/10.0)。[global.json](global.json) 允许使用后续稳定版 10.0 SDK。两个平台的游戏程序集均需自行从对应的 Inscryption 安装目录提供。仓库不含游戏本体。默认在 ~/Library/Application Support/Steam/steamapps/common/Inscryption 下查找两个平台，可用 GAME_DIR 更换根目录。两份游戏分开存放时，在仓库根目录执行以下命令，按实际路径修改前两行。

```bash
export MAC_MANAGED="/path/to/Inscryption.app/Contents/Resources/Data/Managed"
export WIN_MANAGED="/path/to/Inscryption_Data/Managed"
cd src
bash build.sh && python3 package.py
```

保留两个完整的 Managed 目录，验证器还会解析间接引用。可先运行 `bash check-deps.sh` 单独检查依赖。构建脚本校验 deps 中的 29 个输入和两个 Managed 目录中的 25 个游戏文件，分别生成两端的引用程序集、Fix11.dll 和修改后的插件，然后运行验证和测试。所有步骤成功后，仓库根目录出现 Inscryption-PvP-1.1-Windows-macOS.zip。包内包含 Windows 和 macOS 各 14 个插件、安装说明、更新长图、许可证和校验清单。

本次已在干净目录重建并按路径逐一比对，32 个文件的内容均与 v1.1 发布包一致。ZIP 时间戳可能改变整个压缩包的哈希，复核时应比较解压后的文件。发布用的安装说明和更新长图取自仓库根目录。

## 继续开发

- 补丁按固定输入的 IL 指令偏移写入。升级基线时先核对目标方法、指令与跳转位置，再更新依赖清单和测试。不要用已经打过补丁的 1.1 成品覆盖 deps/mod。
- 保持两端共用玩法代码，单独处理平台引用。调整协议时同步检查握手、版本显示、双端规则和兼容性测试。发布前更新打包文件名、安装说明和长图。
- 可选的 Mac 双开测试需要完整的本地 BepInEx 游戏环境、启动脚本和 libdoorstop.dylib。在 src 中用 bash qa/run.sh 3 检查第三章发牌，用 bash qa/run.sh 1 模拟远征连续两场。分别运行，使用临时游戏副本和本地 TCP 35846。用 bash qa/status.sh 查看日志摘要，需要 ripgrep。测试会模拟地图事件完成和部分战斗操作，不覆盖 Windows 实机和异地 Steam 联机。
- [poster](poster/) 包含长图模板与插画。需要重新渲染时，在该目录安装 playwright-core 1.66.1，使用本机 Chrome 运行 node render.cjs。常规打包直接使用现有图片。
