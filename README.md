# 邪恶冥刻 · 双人联机 MOD

适用于 Steam 正版《邪恶冥刻》的双人对战与远征模式。双方各自下载对应平台的 1.2 完整补丁，内含 BepInEx 5.4.23.6 和 14 个插件，无需另装加载器。

**[下载 Windows x64 完整补丁](https://github.com/provestx/Inscryption-PvP/releases/download/v1.2/Inscryption-PvP-1.2-Full-Windows-x64.zip)** · **[下载 macOS 完整补丁](https://github.com/provestx/Inscryption-PvP/releases/download/v1.2/Inscryption-PvP-1.2-Full-macOS.zip)** · [发布记录](https://github.com/provestx/Inscryption-PvP/releases) · [详细安装说明](安装说明.txt)

## 安装

1. 登录 Steam，正常运行一次游戏并退出。右键库里的 Inscryption → 管理 → 浏览本地文件。
2. 将解压后「补丁」里的全部内容复制到与 `Inscryption.exe` 或 `Inscryption.app` 同级的目录。若有旧模组或同名文件，先备份并移出，避免覆盖。
3. Windows 从 Steam 启动。macOS 保持 Steam 登录，双击游戏目录中的「启动联机.command」。
4. 双方进入「VS → 在线联机」，创建房间并分享房间码。详情和卸载步骤见压缩包中的「先读我.txt」。

1.2 使用协议 13，无法与 1.0 或 1.1 混联。远征不支持断线续局。

## 开发与构建

[1.2 源码与构建指南](src/) · [完整补丁打包](src/full/) · [双平台共用逻辑](src/Fix.cs.txt) · [程序集补丁](src/patch/Program.cs)

1.2 在 1.0 的 MOD 程序集上构建。仓库包含本版新增逻辑、补丁程序和测试，以及必要的 1.0 二进制依赖。上游插件的完整源码未包含在内。

## 版本说明

[文字版版本历程](CHANGELOG.md) · [运行与构建依赖](src/deps/README.md)

1.2 为远征增加「房间规则」，减少首战第一层的买毛皮事件，恢复衔尾蛇的联机死亡成长。双方请整套升级，不能只替换 `Fix11.dll`。

基于 1.0 更新。原项目版权归 snoz，许可见 [LICENSE](LICENSE)。此发布包不含游戏本体。

![1.1 与 1.2 更新对照](update-1.2.png)
