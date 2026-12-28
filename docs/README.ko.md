# Vela Player

[简体中文](../README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [日本語](README.ja.md) · **한국어** · [Español](README.es.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

[IINA](https://github.com/iina/iina)를 참고해 설계한 Windows용 미디어 플레이어입니다. 재생은 libmpv가 맡고, 인터페이스는 C# / Avalonia로 작성했습니다. IINA의 소스 코드는 사용하지 않았습니다.

## 설치

`VelaSetup-<버전>.exe`를 실행하세요. 64비트 Windows 10 (2004) 이상이 필요합니다. .NET 설치나 관리자 권한은 필요 없습니다.

- 기본 설치 위치는 `%LOCALAPPDATA%\Programs\Vela`입니다. 설정과 재생 기록은 `%APPDATA%\Vela`에 있으며 업그레이드해도 유지되고, 제거할 때 삭제 여부를 선택할 수 있습니다.
- **기본 플레이어**: 설치 프로그램이 모든 오디오/비디오 형식을 등록합니다. 마지막 페이지에서 "Vela를 기본 플레이어로 설정(설정 열기)"을 선택한 채로 두면 Windows 기본 앱 페이지가 열립니다. 거기서 "기본값으로 설정"을 선택하거나 형식별로 Vela를 선택하세요. Windows에서는 프로그램이 이 작업을 대신할 수 없습니다. 나중에 설정 → 일반 → 기본 플레이어에서도 열 수 있습니다.
- **비디오 미리 보기**: 설치 후 파일 탐색기의 "보통 아이콘" 이상 보기에서 비디오 파일에 아이콘 대신 화면이 표시됩니다. Vela가 직접 디코딩하므로 rmvb, flv 등도 지원합니다. 변화가 없으면 "폴더 옵션 → 보기"의 "아이콘은 항상 표시하고 미리 보기는 표시하지 않음"이 해제되어 있는지 확인하세요.
- **자동 업데이트**: 하루에 한 번 GitHub에서 새 버전을 확인하고, 설치 여부는 직접 결정합니다. 내려받은 설치 파일은 SHA-256으로 검증하며 일치하지 않으면 실행하지 않습니다. 설정 → 일반 → 업데이트에서 끌 수 있고, 메뉴의 "업데이트 확인…"으로 직접 확인할 수도 있습니다.
- 자동 설치: `VelaSetup-<버전>.exe /S`, 자동 제거: `Uninstall.exe /S`.
- 동영상 사이트를 재생하려면 [yt-dlp](https://github.com/yt-dlp/yt-dlp)의 `yt-dlp.exe`를 프로그램 폴더나 PATH에 넣으세요.
- 그래픽 드라이버가 필요합니다. libmpv는 드라이버에 포함된 `vulkan-1.dll`을 사용하며, 없으면 시작할 때 알려 줍니다.
- 코드 서명이 없어 처음 실행할 때 SmartScreen 경고가 나타날 수 있습니다.

## 기능

| 분류 | 내용 |
|---|---|
| 열기 | 파일, 폴더, URL, 끌어서 놓기, 명령줄, 단일 창, 기본 플레이어 |
| 재생 | 이어서 재생, 재생 기록, 챕터, A-B 반복, 파일/목록 반복, 셔플, 프레임 단위 이동, 0.25–4배속, 시간으로 이동 |
| 인터페이스 | 옮길 수 있는 플로팅 또는 하단 컨트롤러, 자동 숨김, 탐색 막대 미리 보기, 화면 속 화면, 음악 모드, 항상 위에 표시, 전체 화면 |
| 언어 | 简体中文, 繁體中文, English, 日本語, 한국어, Español, Français, Deutsch, Português (Brasil), Русский, 기본값은 시스템 설정을 따름 |
| 비디오 | 하드웨어 디코딩, 화면 비율, 자르기, 회전, 뒤집기, 디인터레이스, 밝기/대비/채도/감마/색조, 스크린샷 |
| 오디오 | 여러 트랙, 외부 트랙, 출력 장치, 지연, 10밴드 이퀄라이저와 프리셋 |
| 자막 | 내장/외부, 이중 자막, 지연, 위치, 스타일, 인코딩, 온라인 검색(OpenSubtitles, assrt, API 키 직접 준비) |
| 고급 | 사용자 지정 단축키, 오디오/비디오 필터, 미디어 정보, 로그, mpv.conf와 Lua/JS 스크립트, 시스템 미디어 컨트롤 (SMTC) |

IINA와 비교해 없는 기능: JavaScript 플러그인, 브라우저 확장 프로그램, Touch Bar / Force Touch, 마우스로 영역을 선택하는 자르기, HDR 패스스루.

## 주요 단축키

`Space` 재생/일시 정지 · `←/→` 5초 · `↑/↓` 음량 · `F`/더블 클릭 전체 화면 · `[`/`]` 속도 · `,`/`.` 프레임 단위 이동 · `Ctrl+L` A-B 반복 · `Ctrl+S` 스크린샷 · `Ctrl+P` 재생 목록 · `Ctrl+E` 비디오 설정 · `Ctrl+Shift+P` 화면 속 화면 · `Ctrl+M` 음악 모드 · `Ctrl+,` 설정

모두 설정 → 단축키에서 바꿀 수 있습니다. 명령은 `@`로 시작하는 플레이어 동작이나 모든 mpv 명령을 쓸 수 있습니다.

## 명령줄

```
Vela.exe [파일 또는 URL…] [--append] [--new-window] [--cmd=명령]
```

`--cmd`는 이미 열려 있는 창으로 전달됩니다. 예: `Vela.exe "--cmd=cycle pause"`

## 빌드 및 개발

[영어 설명](README.en.md#building)을 참고하세요.

## 라이선스

Vela는 [GPL-3.0](../LICENSE)으로 배포됩니다. 포함된 `libmpv-2.dll`은 [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake)의 GPL 빌드이며, 재배포할 때도 소스 코드 제공을 포함해 GPL을 따라야 합니다. 아이콘은 Material Icons (Apache-2.0)입니다.
