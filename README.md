# MuMu 去广告工具

适用于 Windows 上的 MuMu 模拟器。可以从资源管理器双击运行，也可以通过 CMD 执行。普通 Windows 账户即可运行。

## 下载和运行

从 [GitHub Releases](https://github.com/aik4o/mumu-noads/releases/latest) 下载 `MuMu-NoAds.exe`。完全退出 MuMu（包括多开器、托盘和所有模拟器实例），再双击运行。EXE 内置脚本，可单独使用。

也可以在 EXE 所在目录打开 CMD 执行以下命令。

| 命令 | 用途 |
| --- | --- |
| `MuMu-NoAds.exe apply` | 备份并处理 Windows 广告缓存 |
| `MuMu-NoAds.exe status` | 查看缓存和原始备份状态，MuMu 运行时也可使用 |
| `MuMu-NoAds.exe restore` | 退出 MuMu 后，恢复本工具创建的原始备份 |
| `MuMu-NoAds.exe help` | 查看命令帮助 |

使用源码版时，把 `MuMu-NoAds.cmd` 和 `MuMu-NoAds.ps1` 留在同一个目录，双击 `.cmd` 或用它执行相同的命令。

## 处理范围

- **开屏广告**。清空 `imageManager.json` 里的广告列表，并把索引设为只读。已清空且只读的索引会直接跳过。[开屏广告处理记录](https://www.bilibili.com/opus/830791956620640309)
- **Windows 横幅和消息中心**。将已有的 `ProgramAds` 和 `msgCenter` 缓存改名备份。MuMu 联网后可能重新下载这些缓存，可再次运行 `apply`。原始备份保存在原路径旁，名称以 `.mumu-noads.bak` 结尾。[MuMu 广告缓存实测](https://github.com/Show-o4210/emu-ad-cleaner/blob/main/MuMu模拟器-去广告指南.md)
- **安卓桌面推广**。在目标实例里安装第三方桌面，保持实例运行，再执行 `MuMu-NoAds.exe desktop -VmIndex 0` 打开默认桌面选择页面。实例编号以 MuMu 多开器为准。运行同一条命令并选回原桌面即可恢复。

已在 MuMu 国际版 6.8.3.0 上验证状态查询和安卓桌面识别，并在隔离目录验证了备份、重复执行和恢复。真实安装重启后的广告显示效果仍待验证。

## 构建 EXE

在仓库目录运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build-Exe.ps1`。构建产物位于 `dist\MuMu-NoAds.exe`。
