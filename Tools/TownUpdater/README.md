# 小团镇更新器

## 玩家使用

**从 v1.9.0 升级**　先保存并退出游戏，另行备份存档。请下载本次发布的 `TownUpdater.exe`，改名为 `小团镇更新器.exe` 并替换旧游戏目录里的同名程序。启动新版更新器，选择包含 `呆呆萌萌团团镇.exe` 的目录，点击「检查更新」，确认目标为 v2.0.0 后安装。旧版更新器无法安装国际版 Unity 的运行库。旧游戏文件保存在「旧版备份」，存档沿用原路径。

完整解压 Windows 游戏包，打开游戏目录内的「小团镇更新器.exe」。已有旧版的玩家也可单独下载更新器，选择包含「呆呆萌萌团团镇.exe」的目录。更新前请保存并退出游戏。

点击「检查更新」后，更新器从 [GitHub Releases](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/latest) 获取最新正式版。确认后下载 Win64 压缩包，核对文件大小与 GitHub 发布的 SHA-256。若本地没有版本标记，请先确认线上版本确实较新。v1.8.0 没有版本标记，首次更新时会显示“当前版本未知”。v1.9.0 起，更新器读取 town-version.txt，跳过同版和低版本。

只替换主程序、游戏数据目录、MonoBleedingEdge、引擎 DLL、崩溃报告程序和版本标记。旧文件保留在「旧版备份」的时间戳目录下。更新器自身和用户存档不参与替换。遇到文件占用等普通替换失败，程序尝试自动回滚。断电时如需手动恢复，请关闭游戏，将备份内的文件和目录移回原位置，恢复前另存当前文件。不要在替换时强制结束更新器。

## 源码同步

在下拉菜单选择「开发版 · 源码更新」，安装 Git for Windows 后选择一个空目录即可首次下载。再次同步时请选择包含 .git 的工程根目录，关闭 Unity 编辑器。更新器检查 origin 与 main 分支，要求工作区干净，只接受快进更新。替换前保留 backup/town- 开头的本地分支。

工程源码与玩家包独立更新。修改源码后需要使用 Unity 2022.3.62f3 重新构建 Windows 游戏。无需让玩家安装引擎。

## 维护和分发

- 运行 Tools/TownUpdater/Build.ps1 生成 Builds/TownUpdater/小团镇更新器.exe。使用 Windows 自带的 .NET Framework 编译器。
- 加上 -Test 会在临时目录验证 v1.8.0 发行包，需先把原始压缩包放入 Builds。Verify.exe --online 可检查最新发行信息。
- 使用 Unity 2022.3.62f3 执行 `TuanTuanTown.Editor.S10BuildPipeline.BuildWindowsRelease`，生成 `Builds/Daidaimengmeng_Win64`。
- 运行 Tools/TownUpdater/Package.ps1 生成本地测试包。正式发布时，先对齐游戏版本号，再传入 -Version vX.Y.Z。脚本生成 DaidaimengmengTuanTuanTown-vX.Y.Z-Win64.zip，包内根目录为 Daidaimengmeng_Win64。
- 以相同标签在官方 GitHub 仓库发布正式 Release 并附上该压缩包，确保资产有 SHA-256 摘要。仅推送代码不会改变玩家版。打包脚本不会自动上传。

## 验证旧版升级

在 Windows PowerShell 5.1 中运行以下命令。测试会在临时目录解压原始 v1.9.0 包，直接调用更新器 exe 中的检查和安装方法，比对新版、旧版备份的逐文件 SHA-256（备份不包含更新器自身），并再次检查更新。保留测试目录以便手动启动。发布前可以追加 `-Offline` 使用本地新版包，默认联网测试要求最新正式版本为 v2.0.0。

```powershell
.\Tools\TownUpdater\TestUpgrade.ps1 -Updater .\Builds\TownUpdater\小团镇更新器.exe -OldZip .\Builds\DaidaimengmengTuanTuanTown-v1.9.0-Win64.zip -NewZip .\Builds\DaidaimengmengTuanTuanTown-v2.0.0-Win64.zip
```
