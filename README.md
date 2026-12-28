# Vela Player

**简体中文** · [繁體中文](docs/README.zh-Hant.md) · [English](docs/README.en.md) · [日本語](docs/README.ja.md) · [한국어](docs/README.ko.md) · [Español](docs/README.es.md) · [Français](docs/README.fr.md) · [Deutsch](docs/README.de.md) · [Português (Brasil)](docs/README.pt-BR.md) · [Русский](docs/README.ru.md)

参考 [IINA](https://github.com/iina/iina) 设计的 Windows 播放器：以 libmpv 为播放内核，界面用 C# / Avalonia 编写。未使用 IINA 的源代码。

## 安装

运行 `VelaSetup-<版本>.exe`。需要 64 位的 Windows 10 (2004) 或更新版本，无需安装 .NET，也不需要管理员权限。

- 默认装到 `%LOCALAPPDATA%\Programs\Vela`；设置和播放历史在 `%APPDATA%\Vela`，升级时会保留，卸载时可选择是否删除。
- **设为默认播放器**：安装程序会登记所有音视频格式。安装完成页保持勾选“将 Vela 设为默认播放器”，会打开系统的“默认应用”页面，在那里点“设为默认值”，或为各格式选择 Vela。Windows 不允许程序代替用户完成这一步。之后也可以从“设置 → 通用 → 默认播放器”进入。
- **视频图标显示预览帧**：安装后，资源管理器用“中等图标”及以上视图时，视频文件会显示画面而不是图标。由 Vela 自己解码，rmvb、flv 等也支持。如果没有变化，检查“文件夹选项 → 查看”里的“始终显示图标，从不显示缩略图”是否已取消勾选。
- **自动更新**：每天检查一次 GitHub 上的新版本，发现后提示，由你决定是否更新。安装程序下载后会核对 SHA-256，不一致就不安装。可在“设置 → 通用 → 更新”里关闭，也可从菜单“检查更新…”手动检查。
- 静默安装：`VelaSetup-<版本>.exe /S`，静默卸载：`Uninstall.exe /S`。
- 播放视频网站：把 [yt-dlp](https://github.com/yt-dlp/yt-dlp) 的 `yt-dlp.exe` 放到程序目录或 PATH 中。
- 需要正常安装的显卡驱动：libmpv 依赖驱动自带的 `vulkan-1.dll`，缺少时启动会给出提示。
- 程序没有代码签名，首次运行时 SmartScreen 可能会拦截提示。

## 功能

| 类别 | 内容 |
|---|---|
| 打开 | 文件、文件夹、网址、拖放、命令行、单窗口复用、设为默认播放器 |
| 播放 | 断点续播、历史记录、章节、A-B 循环、单个/列表循环、随机、逐帧、0.25–4 倍速、跳转到时间 |
| 界面 | 可拖动的悬浮控制条或底部控制条、自动隐藏、进度条缩略图、画中画、音乐模式、置顶、全屏 |
| 语言 | 简体中文、繁體中文、English、日本語、한국어、Español、Français、Deutsch、Português (Brasil)、Русский，默认跟随系统 |
| 视频 | 硬件解码、比例、裁剪、旋转、镜像、反交错、亮度/对比度/饱和度/伽马/色相、截图 |
| 音频 | 多音轨、外部音轨、输出设备、延迟、10 段均衡器与预设 |
| 字幕 | 内嵌/外挂、双字幕、延迟、位置、样式、编码、在线查找 (OpenSubtitles、assrt，需自备 API Key) |
| 高级 | 自定义快捷键、音视频滤镜、媒体信息、日志、mpv.conf 与 Lua/JS 脚本、系统媒体控制 (SMTC) |

与 IINA 相比没有做的：IINA 的 JavaScript 插件系统、浏览器扩展、Touch Bar / Force Touch、鼠标框选裁剪、HDR 直通输出。

## 常用快捷键

`空格` 播放/暂停 · `←/→` 5 秒 · `↑/↓` 音量 · `F`/双击 全屏 · `[`/`]` 速度 · `,`/`.` 逐帧 · `Ctrl+L` A-B 循环 · `Ctrl+S` 截图 · `Ctrl+P` 播放列表 · `Ctrl+E` 视频设置 · `Ctrl+Shift+P` 画中画 · `Ctrl+M` 音乐模式 · `Ctrl+,` 设置

全部可在“设置 → 快捷键”中修改。命令可以是 `@` 开头的播放器动作，也可以是任意 mpv 命令。

## 命令行

```
Vela.exe [文件或网址…] [--append] [--new-window] [--cmd=命令]
```

`--cmd` 会发给已打开的窗口，例如 `Vela.exe "--cmd=cycle pause"`。

## 构建

1. 安装 .NET SDK 10 、NSIS 3 和 mingw-w64（macOS 上是 `brew install makensis mingw-w64`）。
2. 从 [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake/releases) 下载 `mpv-dev-x86_64-*.7z`，把其中的 `libmpv-2.dll` 放到 `native/win-x64/`。
3. Windows 上运行 `scripts/build-windows.ps1`，macOS/Linux 上运行 `scripts/build-windows.sh`，生成 `dist/VelaSetup-<版本>.exe`。

测试需要 libmpv 和 ffmpeg：`dotnet test tests/Vela.Tests`。在 macOS 上开发调试：`brew install mpv ffmpeg`，再运行 `dotnet run --project src/Vela -f net10.0`。

## 代码结构

- `src/Vela/Mpv` libmpv 绑定
- `src/Vela/Core` 播放核心、设置、历史、缩略图、在线字幕（与界面无关）
- `src/Vela/Controls` 视频渲染与进度条控件
- `src/Vela/Views` 窗口与面板
- `shellext` 资源管理器缩略图扩展 (C++)
- `src/Vela/Lang` 各语言翻译，以英文原文为键；简体中文和英文写在代码的 `L.T("中文", "English")` 里。新增语言时加一个 JSON，并登记到 `Core/L.cs`
- `installer` 安装程序脚本 (NSIS)
- `src/Vela/Platform` 单实例、文件关联、防休眠、系统媒体控制
- `docs` 其他语言的 README

## 许可证

Vela 以 [GPL-3.0](LICENSE) 发布。随包附带的 `libmpv-2.dll` 来自 [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake)，是 GPL 构建，再分发时同样需遵守 GPL（包括提供源代码）。图标取自 Material Icons (Apache-2.0)。
