"""Build standalone Steam patches from locally built 1.2 plugins."""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
import argparse

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BASE = "https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/"
INPUTS = {
    "win_x64.zip": (BASE + "BepInEx_win_x64_5.4.23.6.zip",
                    "6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755"),
    "macos_universal.zip": (BASE + "BepInEx_macos_universal_5.4.23.6.zip",
                            "2e711e21f6570da964fce4654b1976500dbe043f61778bce0008500078564638"),
    "doorstop-source.zip": ("https://codeload.github.com/NeighTools/UnityDoorstop/zip/refs/tags/v4.6.0",
                            "95a3d62f5cb2fc792f1dfc61e6b09f78e685e0966401e6f9e6fa58540249e0ea"),
}
PLATFORMS = {
    "Windows": ("win_x64.zip", "Windows-x64", dict(
        location="找到 Inscryption.exe 所在目录。不要进入 Inscryption_Data。",
        launch="从 Steam 正常启动游戏。",
        help="请确认 winhttp.dll 和 doorstop_config.ini 与 Inscryption.exe 在同一层。",
        remove="winhttp.dll、doorstop_config.ini")),
    "macOS": ("macos_universal.zip", "macOS", dict(
        location="找到 Inscryption.app 所在目录。不要进入应用包内部。",
        launch="保持 Steam 已登录，每次双击游戏目录中的「启动联机.command」。直接从 Steam 启动仍是原版。",
        help="请用 macOS 自带的归档实用工具解压。若系统拦截脚本，请先核实来源和校验值，不要关闭系统安全保护。",
        remove="启动联机.command、run_bepinex.sh、libdoorstop.dylib")),
}


def fetch(cache, name):
    url, expected = INPUTS[name]
    file = cache / name
    if file.is_file():
        data = file.read_bytes()
    else:
        with urlopen(url, timeout=60) as response:
            data = response.read()
    if sha256(data).hexdigest() != expected:
        raise ValueError(f"校验失败 {name}")
    if not file.exists():
        file.write_bytes(data)
    return data


def build(platform, cache, dest):
    archive, label, instructions = PLATFORMS[platform]
    files = {}
    names = {p.name for p in (ROOT / "src/deps/mod" / platform / "BepInEx/plugins").glob("*.dll")}
    names.add("Fix11.dll")
    if len(names) != 14:
        raise ValueError("插件清单不完整")
    for name in names:
        path = "BepInEx/plugins/" + name
        files["补丁/" + path] = (ROOT / "src/out" / platform / path).read_bytes()
    files["许可/LICENSE"] = (ROOT / "LICENSE").read_bytes()
    guide = (ROOT / "安装说明.txt").read_bytes().decode()
    files["联机玩法.txt"] = guide[guide.index("1.2 房间和对战"):].encode()
    with ZipFile(BytesIO(fetch(cache, archive))) as loader:
        for name in loader.namelist():
            if name in ("changelog.txt", ".doorstop_version"):
                files["许可/BepInEx-" + name.lstrip(".")] = loader.read(name)
            elif not name.endswith("/"):
                files["补丁/" + name] = loader.read(name)
    for lib in ("BepInEx.dll", "0Harmony.dll", "Mono.Cecil.dll"):
        if files["补丁/BepInEx/core/" + lib] != (ROOT / "src/deps/core" / lib).read_bytes():
            raise ValueError("运行库和构建版本不一致 " + lib)
    if platform == "macOS":
        files["补丁/启动联机.command"] = (HERE / "启动联机.command").read_bytes()
    for license_file in [*(ROOT / "src/deps/core/licenses").glob("*.txt"),
                         HERE / "MonoMod.txt", HERE / "BepInEx.Harmony.txt"]:
        files["许可/" + license_file.name] = license_file.read_bytes()
    source = fetch(cache, "doorstop-source.zip")
    files["许可/UnityDoorstop-4.6.0-source.zip"] = source
    with ZipFile(BytesIO(source)) as z:
        files["许可/UnityDoorstop-LGPL-2.1.txt"] = z.read("UnityDoorstop-4.6.0/LICENSE")
    # Preserve the original plugin distribution URL as provenance only.
    origin = "https://github.com/provestx/Inscryption-PvP/releases/download/v1.2/Inscryption-PvP-1.2-Windows-macOS.zip"
    files["许可/来源.txt"] = ("UnityDoorstop 4.6.0 (LGPL-2.1) 源码随附。\n" +
                             "\n".join((origin, INPUTS[archive][0], INPUTS["doorstop-source.zip"][0]))).encode()
    guide = (HERE / "安装.txt").read_text(encoding="utf8").format(platform=label, **instructions)
    files["先读我.txt"] = guide.replace("\n", "\r\n").encode("utf-8-sig")
    files["SHA256SUMS.txt"] = "".join(f"{sha256(files[k]).hexdigest()}  {k}\n" for k in sorted(files)).encode()
    target = dest / f"Inscryption-PvP-1.2-Full-{label}.zip"
    with ZipFile(target, "w") as z:
        for k in sorted(files):
            info = ZipInfo(k)
            info.create_system = 3
            info.external_attr = (0o100755 if k.endswith((".sh", ".command", ".dylib")) else 0o100644) << 16
            z.writestr(info, files[k], compress_type=ZIP_DEFLATED)
    with ZipFile(target) as z:
        if any(z.read(k) != data for k, data in files.items()):
            raise ValueError("压缩包内容错误")
    print(sha256(target.read_bytes()).hexdigest(), target)


if __name__ == "__main__":
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--cache", type=Path, default=ROOT / "src/out/downloads")
    args.add_argument("--dest", type=Path, default=ROOT)
    options = args.parse_args()
    for directory in (options.cache, options.dest):
        directory.mkdir(parents=True, exist_ok=True)
    for platform in PLATFORMS:
        build(platform, options.cache, options.dest)
