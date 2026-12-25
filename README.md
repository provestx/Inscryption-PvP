# 邪恶冥刻 · 双人联机 MOD

适用于 Windows 和 macOS 的 Inscryption 双人对战与远征模式。此仓库提供发布包、使用说明和 1.2 开发源码。

**[下载 1.2 双平台 ZIP](https://github.com/provestx/Inscryption-PvP/releases/download/v1.2/Inscryption-PvP-1.2-Windows-macOS.zip)** · [发布记录](https://github.com/provestx/Inscryption-PvP/releases) · [详细安装说明](安装说明.txt)

## 安装

1. 双方都需要游戏本体和对应平台的 BepInEx 5。退出游戏，先将旧版 MOD 插件备份到游戏目录之外。
2. 解压 ZIP，选择 Windows 或 macOS 文件夹。将对应平台 `BepInEx/plugins` 下的 14 个 DLL 全部复制到游戏的 `BepInEx/plugins` 目录。
3. 双方使用 1.2 启动游戏，进入「VS → 在线联机」。房主点击右上角复制房间码。另一方在列表中选择「房间码」，查找并确认房间名后加入。请保留开头的 0，重新建房后需重新分享。

1.2 使用协议 13，无法与 1.0 或 1.1 混联。远征不支持断线续局。

## 开发与构建

[1.2 源码与构建指南](src/) · [双平台共用逻辑](src/Fix.cs.txt) · [程序集补丁](src/patch/Program.cs)

1.2 在 1.0 的 MOD 程序集上构建。仓库包含本版新增逻辑、补丁程序和测试，以及必要的 1.0 二进制依赖。上游插件的完整源码未包含在内。玩家请下载上方的双平台 ZIP。

## 版本说明

[文字版版本历程](CHANGELOG.md) · [运行与构建依赖](src/deps/README.md)

1.2 为远征增加「房间规则」，减少首战第一层的买毛皮事件，恢复衔尾蛇的联机死亡成长。双方请整套升级，不能只替换 `Fix11.dll`。

基于 1.0 更新。原项目版权归 snoz，许可见 [LICENSE](LICENSE)。此发布包不含游戏本体。

![1.1 与 1.2 更新对照](update-1.2.png)
