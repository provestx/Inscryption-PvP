"""Run on a POSIX build host with unzip, after package.py."""
from hashlib import sha256
from pathlib import Path
from subprocess import run
from tempfile import TemporaryDirectory
from zipfile import ZipFile
import shutil

root = Path(__file__).resolve().parents[2]
for platform in ("Windows-x64", "macOS"):
    archive = root / f"Inscryption-PvP-1.2-Full-{platform}.zip"
    with TemporaryDirectory(prefix="联机 测试 ") as temp:
        base = Path(temp)
        game = base / "Steam 游戏/Inscryption"
        game.mkdir(parents=True)
        with ZipFile(archive) as z:
            lines = z.read("SHA256SUMS.txt").decode().splitlines()
            assert len(lines) == len(z.namelist()) - 1
            for line in lines:
                digest, name = line.split("  ", 1)
                assert sha256(z.read(name)).hexdigest() == digest
            assert not any("Managed/" in n or n.endswith(".exe") for n in z.namelist())
        run(["unzip", "-q", archive, "-d", base], check=True)
        patch = base / "补丁"
        original = game / ("Inscryption.exe" if platform == "Windows-x64" else
                           "Inscryption.app/Contents/Resources/Data/Managed/Assembly-CSharp.dll")
        original.parent.mkdir(parents=True, exist_ok=True)
        original.write_bytes(b"original")
        shutil.copytree(patch, game, dirs_exist_ok=True)
        plugins = game / "BepInEx/plugins"
        assert len(list(plugins.glob("*.dll"))) == 14
        assert (game / "BepInEx/core/BepInEx.Preloader.dll").is_file()
        for lib in ("InscryptionRunPvP", "RunTable", "Trail", "Fix11"):
            data = (plugins / (lib + ".dll")).read_bytes()
            assert (b"com.rlabrecque.steamworks.net" in data) == (platform == "macOS")
        if platform == "Windows-x64":
            dll = (game / "winhttp.dll").read_bytes()
            offset = int.from_bytes(dll[60:64], "little")
            assert dll[offset:offset+6] == b"PE\0\0\x64\x86"
            config = (game / "doorstop_config.ini").read_text()
            assert "enabled = true" in config
            assert r"target_assembly=BepInEx\core\BepInEx.Preloader.dll" in config
        else:
            assert run([patch / "启动联机.command"], capture_output=True).returncode != 0
            loader = game / "run_bepinex.sh"
            run(["sh", "-n", loader], check=True)
            loader.write_text('test "$SteamAppId:$SteamGameId" = 1092790:1092790 && test "$1" = "$PWD/Inscryption.app" && test -d "$1" && test "$2" = "arg with spaces"\n')
            run([game / "启动联机.command", "arg with spaces"], cwd=base, check=True)
        for src in patch.iterdir():
            path = game / src.name
            if path.is_dir():
                shutil.rmtree(path)
            else:
                path.unlink()
        assert original.read_bytes() == b"original"
        assert [p for p in game.rglob("*") if p.is_file()] == [original]
        print(platform, "PASS")
