# Vela Player

[English](../README.md) · [简体中文](README.zh.md) · **繁體中文** · [日本語](README.ja.md) · [한국어](README.ko.md) · [Español](README.es.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

參考 [IINA](https://github.com/iina/iina) 設計的 Windows 播放器：以 libmpv 為播放核心，介面以 C# / Avalonia 撰寫。未使用 IINA 的原始碼。

## 安裝

執行 `VelaSetup-<版本>.exe`。需要 64 位元的 Windows 10 (2004) 或更新版本，無須安裝 .NET，也不需要系統管理員權限。

- 預設安裝到 `%LOCALAPPDATA%\Programs\Vela`；設定和播放記錄位於 `%APPDATA%\Vela`，升級時會保留，解除安裝時可選擇是否刪除。
- **設為預設播放器**：安裝程式會登錄所有影音格式。在安裝完成頁保持勾選「將 Vela 設為預設播放器（開啟系統設定）」，會開啟系統的「預設應用程式」頁面，在那裡選擇「設為預設值」，或為各格式選擇 Vela。Windows 不允許程式代替你完成這一步。之後也可以從「設定 → 一般 → 預設播放器」進入。
- **影片縮圖**：安裝後，檔案總管使用「中圖示」以上的檢視時，影片檔會顯示畫面而不是圖示。由 Vela 自行解碼，rmvb、flv 等也支援。如果沒有變化，請確認「資料夾選項 → 檢視」中的「一律顯示圖示，不顯示縮圖」已取消勾選。
- **自動更新**：每天檢查一次 GitHub 上的新版本，發現後通知你，由你決定是否更新。安裝程式下載後會核對 SHA-256，不一致就不安裝。可在「設定 → 一般 → 更新」關閉，也可從選單「檢查更新…」手動檢查。
- 靜默安裝：`VelaSetup-<版本>.exe /S`，靜默解除安裝：`Uninstall.exe /S`。
- 播放影片網站：將 [yt-dlp](https://github.com/yt-dlp/yt-dlp) 的 `yt-dlp.exe` 放到程式資料夾或 PATH 中。
- 需要正常安裝的顯示卡驅動程式：libmpv 依賴驅動程式附帶的 `vulkan-1.dll`，缺少時啟動會提示。
- 程式沒有程式碼簽章，首次執行時 SmartScreen 可能會顯示警告。

## 功能

| 類別 | 內容 |
|---|---|
| 開啟 | 檔案、資料夾、網址、拖放、命令列、單一視窗、設為預設播放器 |
| 播放 | 接續播放、播放記錄、章節、A-B 循環、單一/清單循環、隨機、逐格、0.25–4 倍速、跳至時間 |
| 介面 | 可拖曳的浮動控制列或底部控制列、自動隱藏、進度列縮圖、子母畫面、音樂模式、置頂、全螢幕 |
| 語言 | 简体中文、繁體中文、English、日本語、한국어、Español、Français、Deutsch、Português (Brasil)、Русский，預設跟隨系統 |
| 影片 | 硬體解碼、比例、裁切、旋轉、鏡像、去交錯、亮度/對比/飽和度/伽瑪/色相、截圖 |
| 音訊 | 多音軌、外部音軌、輸出裝置、延遲、10 段等化器與預設組合 |
| 字幕 | 內嵌/外掛、雙字幕、延遲、位置、樣式、編碼、線上搜尋（OpenSubtitles、assrt，需自備 API Key） |
| 進階 | 自訂快速鍵、影音濾鏡、媒體資訊、記錄檔、mpv.conf 與 Lua/JS 指令碼、系統媒體控制 (SMTC) |

與 IINA 相比沒有的功能：JavaScript 外掛系統、瀏覽器擴充功能、Touch Bar / Force Touch、滑鼠框選裁切、HDR 直通輸出。

## 常用快速鍵

`空白鍵` 播放/暫停 · `←/→` 5 秒 · `↑/↓` 音量 · `F`/按兩下 全螢幕 · `[`/`]` 速度 · `,`/`.` 逐格 · `Ctrl+L` A-B 循環 · `Ctrl+S` 截圖 · `Ctrl+P` 播放清單 · `Ctrl+E` 影片設定 · `Ctrl+Shift+P` 子母畫面 · `Ctrl+M` 音樂模式 · `Ctrl+,` 設定

全部可在「設定 → 快速鍵」中修改。指令可以是以 `@` 開頭的播放器動作，也可以是任何 mpv 指令。

## 命令列

```
Vela.exe [檔案或網址…] [--append] [--new-window] [--cmd=指令]
```

`--cmd` 會傳送給已開啟的視窗，例如 `Vela.exe "--cmd=cycle pause"`。

## 建置與開發

請參閱[英文版說明](../README.md#building)。

## 授權條款

Vela 以 [GPL-3.0](../LICENSE) 發布。隨附的 `libmpv-2.dll` 來自 [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake)，為 GPL 組建版本，再散布時同樣須遵守 GPL（包括提供原始碼）。圖示取自 Material Icons (Apache-2.0)。
