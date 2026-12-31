两个版本功能一样，选一个下载就行。适用于 Windows 10 / 11 x64。

- **内置运行时版（推荐）** 选 `self-contained.zip`，不用另装 .NET。
- **共享运行时版** 选 `shared-runtime.zip`，体积更小，需要 [微软 .NET 10 桌面运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)（.NET Desktop Runtime，Windows x64）。

先从托盘退出旧版，完整解压到新文件夹，再运行 `PixelBar.App.exe`。请保留原文件名，别只拷走 EXE。

这版把 A106 和 A160 的动画、自动校时设置分开了。A106 默认沿用原版文字显示，动画和自动校时按需开启。A160 继续用原来的设置。手头只有 A160，A106 还没实机测试。

另外修了静默启动和托盘恢复。网易云有播放进度但拿不到时间轴歌词时，会尝试读取桌面歌词。
