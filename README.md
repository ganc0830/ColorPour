# 色彩倒瓶 · ColorPour

独立 Windows 离线颜色排序游戏，C# / .NET 8 WPF，无需账户或网络服务。

## 玩法

先选择来源瓶，再选择空瓶或顶层同色的目标瓶。连续同色一起倒出，容量上限为四层。
把每种颜色集中为完整的一瓶即可过关。

- 30 个固定关卡、3–6 色，每关均有已验证解法。
- 从当前局面计算提示；最多保留 100 步撤销。
- A–F 字母辅助辨色，个人最佳步数包括使用提示的对局。
- 当前局面、步数、提示次数、撤销历史与个人记录自动保存，支持备份恢复。
- 数字键 1–8 选瓶，Esc 取消选择，Ctrl+Z 撤销。

全部关卡可选；换关或重开会替换当前对局并保留完成记录。
求解器有时间、状态数和深度上限；提示不保证最优，未找到提示不代表无解。

## 下载与运行

从 [Releases](https://github.com/ganc0830/ColorPour/releases) 下载 Windows x64 ZIP，解压运行 `ColorPour.exe`。
需要 [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)，不是自包含单文件。
发布包使用发布者证书签名，本机验证有效，其他电脑的证书信任及安全提示可能不同。

存档默认 `%LOCALAPPDATA%/ColorPour/data`，可通过进程环境变量 `COLORPOUR_DATA` 指定其他目录。
本版不自动迁移开发版存档，发布包不包含个人游戏数据。

## 构建与自检

Windows 与 .NET 8 SDK：

```powershell
dotnet publish src/ColorPour.csproj -c Release -r win-x64 --self-contained false -o publish
$report = Join-Path $PWD 'self-tests.txt'
$process = Start-Process ./publish/ColorPour.exe -ArgumentList @('--self-test', ('"' + $report + '"')) -Wait -PassThru
if ($process.ExitCode -ne 0) { throw 'Self-tests failed' }
Get-Content $report
```

不需要私人证书，源码构建默认未签名。自检数据位于系统临时目录 ColorPour-tests 子目录。
关卡文件作为资源嵌入 DLL，无需另行下载。

## 1.0.1

改用可移植的数据与测试路径，重复启动提示改为应用内 WPF 窗口。
104 项引擎检查包含 30 关的固定解法与求解器、100 次随机对局、保存及备份恢复。
本机 GUI 实测启动、倒水步数更新、Ctrl+Z 撤销和自定义重复启动提示。
未覆盖全新 Windows、触屏和全部 DPI；无需联网、无广告或内购。

源码、关卡与 GC 图标为本项目自有内容。仓库未附加开源许可证，公开可见不等于授予额外再许可权。
