# 邪恶冥刻 · 双人联机 MOD

适用于 Windows 和 macOS 的 Inscryption 双人对战与远征模式。此仓库提供发布包、使用说明和 1.1 开发源码。

**[下载 1.1 双平台 ZIP](https://github.com/provestx/Inscryption-PvP/releases/download/v1.1/Inscryption-PvP-1.1-Windows-macOS.zip)** · [发布记录](https://github.com/provestx/Inscryption-PvP/releases) · [详细安装说明](安装说明.txt)

## 安装

1. 双方都需要游戏本体和对应平台的 BepInEx 5。退出游戏，先将旧版 MOD 插件备份到游戏目录之外。
2. 解压 ZIP，选择 Windows 或 macOS 文件夹。将对应平台 `BepInEx/plugins` 下的 14 个 DLL 全部复制到游戏的 `BepInEx/plugins` 目录。
3. 双方使用 1.1 启动游戏，进入「VS → 在线联机」。房主创建房间后可复制房间码给对方。

1.1 使用协议 12，无法与 1.0 混联。远征不支持断线续局。

## 开发与构建

[1.1 源码与构建指南](src/) · [双平台共用逻辑](src/Fix.cs.txt) · [程序集补丁](src/patch/Program.cs)

1.1 在 1.0 的 MOD 程序集上构建。仓库包含本版新增逻辑、补丁程序和测试，以及必要的 1.0 二进制依赖。上游插件的完整源码未包含在内。玩家请下载上方的双平台 ZIP。

## 版本说明

[文字版版本历程](CHANGELOG.md) · [运行与构建依赖](src/deps/README.md)

1.1 新增 Steam 房间码，远征获胜伤害可逐场递增或由房主固定。双方请整套升级，不能只添加 `Fix11.dll`。

基于 1.0 更新。原项目版权归 snoz，许可见 [LICENSE](LICENSE)。此发布包不含游戏本体。

![1.0 与 1.1 更新对照](update-1.1.png)
