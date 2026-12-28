; Vela 安装程序 (NSIS 3)。由 scripts/build-windows.* 调用，需要传入：
;   VERSION  版本号    SRC  发布目录    OUT  输出文件    FILELIST  生成的卸载清单
Unicode true
!include MUI2.nsh
!include LogicLib.nsh
!include WinVer.nsh
!include x64.nsh
!include FileFunc.nsh

!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Vela"

Name "Vela"
OutFile "${OUT}"
; 仅为当前用户安装，不需要管理员权限
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\Vela"
InstallDirRegKey HKCU "${UNKEY}" "InstallLocation"
SetCompressor /SOLID lzma
SetCompressorDictSize 64
ManifestDPIAware true
BrandingText "Vela ${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "Vela Player"
VIAddVersionKey "FileDescription" "Vela Player Setup"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" ""

!define MUI_ICON "${ICON}"
!define MUI_UNICON "${ICON}"
!define MUI_ABORTWARNING
; /UPDATE：由 Vela 的自动更新启动，跳过各页面，只显示安装进度，完成后重新打开 Vela
Var Update
!define MUI_PAGE_CUSTOMFUNCTION_PRE SkipIfUpdate
!insertmacro MUI_PAGE_WELCOME
!define MUI_PAGE_CUSTOMFUNCTION_PRE SkipIfUpdate
!insertmacro MUI_PAGE_COMPONENTS
!define MUI_PAGE_CUSTOMFUNCTION_PRE SkipIfUpdate
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TEXT "$(FinishText)"
!define MUI_FINISHPAGE_RUN "$INSTDIR\Vela.exe"
!define MUI_FINISHPAGE_RUN_TEXT "$(RunText)"
; 借用“自述文件”复选框来打开默认应用设置
!define MUI_FINISHPAGE_SHOWREADME ""
!define MUI_FINISHPAGE_SHOWREADME_TEXT "$(DefaultText)"
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION SetDefault
!define MUI_PAGE_CUSTOMFUNCTION_PRE SkipIfUpdate
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
; 按系统语言自动选择；没有对应语言时用第一项
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "TradChinese"
!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "Japanese"
!insertmacro MUI_LANGUAGE "Korean"
!insertmacro MUI_LANGUAGE "SpanishInternational"
!insertmacro MUI_LANGUAGE "French"
!insertmacro MUI_LANGUAGE "German"
!insertmacro MUI_LANGUAGE "PortugueseBR"
!insertmacro MUI_LANGUAGE "Russian"

LangString FinishText ${LANG_SIMPCHINESE} "Vela 已安装。$\r$\n$\r$\n要让它成为默认播放器，请保持下面的选项勾选，然后在打开的 Windows“默认应用”页面点“设为默认值”，或为各格式选择 Vela。Windows 不允许程序代替你完成这一步。"
LangString FinishText ${LANG_ENGLISH} "Vela has been installed.$\r$\n$\r$\nTo make it your default player, keep the option below checked, then choose Set default on the Windows Default apps page, or pick Vela for each format. Windows does not let programs do this for you."
LangString RunText ${LANG_SIMPCHINESE} "运行 Vela"
LangString RunText ${LANG_ENGLISH} "Run Vela"
LangString DefaultText ${LANG_SIMPCHINESE} "将 Vela 设为默认播放器（打开系统设置）"
LangString DefaultText ${LANG_ENGLISH} "Make Vela the default player (opens Settings)"
LangString SecMain ${LANG_SIMPCHINESE} "Vela 播放器（必需）"
LangString SecMain ${LANG_ENGLISH} "Vela Player (required)"
LangString SecDesktop ${LANG_SIMPCHINESE} "桌面快捷方式"
LangString SecDesktop ${LANG_ENGLISH} "Desktop shortcut"
LangString NeedWin ${LANG_SIMPCHINESE} "Vela 需要 64 位的 Windows 10 (2004) 或更新版本。"
LangString NeedWin ${LANG_ENGLISH} "Vela needs 64-bit Windows 10 (2004) or later."
LangString Running ${LANG_SIMPCHINESE} "Vela 正在运行，请先关闭它，再点“重试”。"
LangString Running ${LANG_ENGLISH} "Vela is running. Close it, then choose Retry."
LangString DropData ${LANG_SIMPCHINESE} "是否同时删除设置和播放历史？$\r$\n$\r$\n$APPDATA\Vela"
LangString DropData ${LANG_ENGLISH} "Also delete your settings and playback history?$\r$\n$\r$\n$APPDATA\Vela"

LangString FinishText ${LANG_TRADCHINESE} "Vela 已安裝。$\r$\n$\r$\n若要設為預設播放器，請保持勾選下方選項，然後在開啟的 Windows「預設應用程式」頁面選擇「設為預設值」，或為各格式選擇 Vela。Windows 不允許程式代替你完成這一步。"
LangString RunText ${LANG_TRADCHINESE} "執行 Vela"
LangString DefaultText ${LANG_TRADCHINESE} "將 Vela 設為預設播放器（開啟系統設定）"
LangString SecMain ${LANG_TRADCHINESE} "Vela 播放器（必要）"
LangString SecDesktop ${LANG_TRADCHINESE} "桌面捷徑"
LangString NeedWin ${LANG_TRADCHINESE} "Vela 需要 64 位元的 Windows 10 (2004) 或更新版本。"
LangString Running ${LANG_TRADCHINESE} "Vela 正在執行。請先關閉，再選擇「重試」。"
LangString DropData ${LANG_TRADCHINESE} "是否一併刪除設定和播放記錄？$\r$\n$\r$\n$APPDATA\Vela"
LangString FinishText ${LANG_JAPANESE} "Vela をインストールしました。$\r$\n$\r$\n既定のプレーヤーにするには、下のオプションをオンのままにし、開いた Windows の「既定のアプリ」ページで「既定値に設定」を選ぶか、形式ごとに Vela を選択してください。この操作をプログラムが代行することは Windows では許可されていません。"
LangString RunText ${LANG_JAPANESE} "Vela を起動"
LangString DefaultText ${LANG_JAPANESE} "Vela を既定のプレーヤーにする（設定を開きます）"
LangString SecMain ${LANG_JAPANESE} "Vela プレーヤー（必須）"
LangString SecDesktop ${LANG_JAPANESE} "デスクトップのショートカット"
LangString NeedWin ${LANG_JAPANESE} "Vela には 64 ビット版の Windows 10 (2004) 以降が必要です。"
LangString Running ${LANG_JAPANESE} "Vela が実行中です。終了してから「再試行」を選んでください。"
LangString DropData ${LANG_JAPANESE} "設定と再生履歴も削除しますか？$\r$\n$\r$\n$APPDATA\Vela"
LangString FinishText ${LANG_KOREAN} "Vela가 설치되었습니다.$\r$\n$\r$\n기본 플레이어로 사용하려면 아래 옵션을 선택한 채로 두고, 열리는 Windows 기본 앱 페이지에서 '기본값으로 설정'을 선택하거나 형식별로 Vela를 선택하세요. Windows에서는 프로그램이 이 작업을 대신할 수 없습니다."
LangString RunText ${LANG_KOREAN} "Vela 실행"
LangString DefaultText ${LANG_KOREAN} "Vela를 기본 플레이어로 설정(설정 열기)"
LangString SecMain ${LANG_KOREAN} "Vela 플레이어(필수)"
LangString SecDesktop ${LANG_KOREAN} "바탕 화면 바로 가기"
LangString NeedWin ${LANG_KOREAN} "Vela에는 64비트 Windows 10 (2004) 이상이 필요합니다."
LangString Running ${LANG_KOREAN} "Vela가 실행 중입니다. 닫은 다음 '다시 시도'를 선택하세요."
LangString DropData ${LANG_KOREAN} "설정과 재생 기록도 삭제할까요?$\r$\n$\r$\n$APPDATA\Vela"
LangString FinishText ${LANG_SPANISHINTERNATIONAL} "Vela se ha instalado.$\r$\n$\r$\nPara que sea tu reproductor predeterminado, deja marcada la opción de abajo y elige Establecer como predeterminado en la página Aplicaciones predeterminadas de Windows, o selecciona Vela para cada formato. Windows no permite que un programa lo haga por ti."
LangString RunText ${LANG_SPANISHINTERNATIONAL} "Ejecutar Vela"
LangString DefaultText ${LANG_SPANISHINTERNATIONAL} "Usar Vela como reproductor predeterminado (abre Configuración)"
LangString SecMain ${LANG_SPANISHINTERNATIONAL} "Reproductor Vela (obligatorio)"
LangString SecDesktop ${LANG_SPANISHINTERNATIONAL} "Acceso directo en el escritorio"
LangString NeedWin ${LANG_SPANISHINTERNATIONAL} "Vela requiere Windows 10 (2004) de 64 bits o posterior."
LangString Running ${LANG_SPANISHINTERNATIONAL} "Vela se está ejecutando. Ciérralo y elige Reintentar."
LangString DropData ${LANG_SPANISHINTERNATIONAL} "¿Eliminar también los ajustes y el historial de reproducción?$\r$\n$\r$\n$APPDATA\Vela"
LangString FinishText ${LANG_FRENCH} "Vela est installé.$\r$\n$\r$\nPour en faire votre lecteur par défaut, laissez l'option ci-dessous cochée, puis choisissez Définir par défaut dans la page Applications par défaut de Windows, ou sélectionnez Vela pour chaque format. Windows ne permet pas à un programme de le faire à votre place."
LangString RunText ${LANG_FRENCH} "Lancer Vela"
LangString DefaultText ${LANG_FRENCH} "Faire de Vela le lecteur par défaut (ouvre les Paramètres)"
LangString SecMain ${LANG_FRENCH} "Lecteur Vela (obligatoire)"
LangString SecDesktop ${LANG_FRENCH} "Raccourci sur le bureau"
LangString NeedWin ${LANG_FRENCH} "Vela nécessite Windows 10 (2004) 64 bits ou une version ultérieure."
LangString Running ${LANG_FRENCH} "Vela est en cours d'exécution. Fermez-le, puis choisissez Réessayer."
LangString DropData ${LANG_FRENCH} "Supprimer aussi les paramètres et l'historique de lecture ?$\r$\n$\r$\n$APPDATA\Vela"
LangString FinishText ${LANG_GERMAN} "Vela wurde installiert.$\r$\n$\r$\nUm Vela als Standardplayer zu verwenden, lassen Sie die Option unten aktiviert und wählen Sie auf der Windows-Seite „Standard-Apps“ „Als Standard festlegen“ oder Vela für jedes Format. Windows erlaubt Programmen diesen Schritt nicht."
LangString RunText ${LANG_GERMAN} "Vela starten"
LangString DefaultText ${LANG_GERMAN} "Vela als Standardplayer verwenden (öffnet die Einstellungen)"
LangString SecMain ${LANG_GERMAN} "Vela Player (erforderlich)"
LangString SecDesktop ${LANG_GERMAN} "Desktopverknüpfung"
LangString NeedWin ${LANG_GERMAN} "Vela benötigt Windows 10 (2004) 64 Bit oder neuer."
LangString Running ${LANG_GERMAN} "Vela wird ausgeführt. Schließen Sie es und wählen Sie „Wiederholen“."
LangString DropData ${LANG_GERMAN} "Auch Einstellungen und Wiedergabeverlauf löschen?$\r$\n$\r$\n$APPDATA\Vela"
LangString FinishText ${LANG_PORTUGUESEBR} "O Vela foi instalado.$\r$\n$\r$\nPara torná-lo o player padrão, mantenha a opção abaixo marcada e escolha Definir padrão na página Aplicativos padrão do Windows, ou selecione o Vela para cada formato. O Windows não permite que um programa faça isso por você."
LangString RunText ${LANG_PORTUGUESEBR} "Executar o Vela"
LangString DefaultText ${LANG_PORTUGUESEBR} "Tornar o Vela o player padrão (abre as Configurações)"
LangString SecMain ${LANG_PORTUGUESEBR} "Vela Player (obrigatório)"
LangString SecDesktop ${LANG_PORTUGUESEBR} "Atalho na área de trabalho"
LangString NeedWin ${LANG_PORTUGUESEBR} "O Vela requer Windows 10 (2004) de 64 bits ou posterior."
LangString Running ${LANG_PORTUGUESEBR} "O Vela está em execução. Feche-o e escolha Repetir."
LangString DropData ${LANG_PORTUGUESEBR} "Excluir também as configurações e o histórico de reprodução?$\r$\n$\r$\n$APPDATA\Vela"
LangString FinishText ${LANG_RUSSIAN} "Vela установлена.$\r$\n$\r$\nЧтобы сделать её плеером по умолчанию, оставьте флажок ниже, затем на странице Windows «Приложения по умолчанию» нажмите «Установить по умолчанию» или выберите Vela для каждого формата. Windows не позволяет программам делать это за вас."
LangString RunText ${LANG_RUSSIAN} "Запустить Vela"
LangString DefaultText ${LANG_RUSSIAN} "Сделать Vela плеером по умолчанию (откроются Параметры)"
LangString SecMain ${LANG_RUSSIAN} "Плеер Vela (обязательно)"
LangString SecDesktop ${LANG_RUSSIAN} "Ярлык на рабочем столе"
LangString NeedWin ${LANG_RUSSIAN} "Для Vela требуется 64-разрядная Windows 10 (2004) или новее."
LangString Running ${LANG_RUSSIAN} "Vela запущена. Закройте её и нажмите «Повтор»."
LangString DropData ${LANG_RUSSIAN} "Удалить также настройки и историю просмотра?$\r$\n$\r$\n$APPDATA\Vela"

; 程序运行时 exe 不能以写方式打开
!macro WaitClosed un
Function ${un}WaitClosed
  StrCpy $1 0
  retry:
  ${IfNot} ${FileExists} "$INSTDIR\Vela.exe"
    Return
  ${EndIf}
  ClearErrors
  FileOpen $0 "$INSTDIR\Vela.exe" a
  ${If} ${Errors}
    ; 可能只是正在后台生成缩略图，稍等再试
    ${If} $1 < 20
      IntOp $1 $1 + 1
      Sleep 500
      Goto retry
    ${EndIf}
    StrCpy $1 0
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(Running)" /SD IDCANCEL IDRETRY retry
    SetErrorLevel 2
    Abort
  ${EndIf}
  FileClose $0
FunctionEnd
!macroend
; 缩略图扩展可能正被资源管理器加载，无法覆盖或删除，但可以改名移走
!macro FreeThumb un
Function ${un}FreeThumb
  Delete "$INSTDIR\VelaThumb-*.old"
  Delete "$TEMP\VelaThumb-*.old"
  ${If} ${FileExists} "$INSTDIR\VelaThumb.dll"
    ClearErrors
    Delete "$INSTDIR\VelaThumb.dll"
    ${If} ${Errors}
      System::Call 'kernel32::GetTickCount() i .r0'
      ClearErrors
      Rename "$INSTDIR\VelaThumb.dll" "$TEMP\VelaThumb-$0.old"
      ${If} ${Errors}
        Rename "$INSTDIR\VelaThumb.dll" "$INSTDIR\VelaThumb-$0.old"
      ${EndIf}
    ${EndIf}
  ${EndIf}
FunctionEnd
!macroend
!insertmacro FreeThumb ""
!insertmacro FreeThumb "un."
!insertmacro WaitClosed ""
!insertmacro WaitClosed "un."

Function SetDefault
  Exec '"$INSTDIR\Vela.exe" --set-default'
FunctionEnd

Section "$(SecMain)"
  SectionIn RO
  Call WaitClosed
  Call FreeThumb
  SetOutPath "$INSTDIR"
  File /r "${SRC}\*.*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Vela.lnk" "$INSTDIR\Vela.exe"

  ; 在“设置 > 应用”中登记
  WriteRegStr HKCU "${UNKEY}" "DisplayName" "Vela"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\Vela.exe"
  WriteRegStr HKCU "${UNKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNKEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  IntFmt $0 "0x%08X" $0
  WriteRegDWORD HKCU "${UNKEY}" "EstimatedSize" "$0"

  ; 登记音视频格式，使 Vela 出现在“默认应用”和“打开方式”里
  ; 更新时，如果用户已在设置里取消了文件关联，就保持取消
  ReadRegStr $1 HKCU "Software\RegisteredApplications" "Vela"
  ${If} $Update != 1
  ${OrIf} $1 != ""
    ExecWait '"$INSTDIR\Vela.exe" --register' $0
    DetailPrint "File types: $0"
  ${EndIf}
SectionEnd

Section "$(SecDesktop)" IdDesktop
  CreateShortcut "$DESKTOP\Vela.lnk" "$INSTDIR\Vela.exe"
SectionEnd

Function .onInit
  ${IfNot} ${RunningX64}
  ${OrIfNot} ${AtLeastWin10}
  ${OrIfNot} ${AtLeastBuild} 19041
    MessageBox MB_OK|MB_ICONSTOP "$(NeedWin)" /SD IDOK
    Abort
  ${EndIf}
  StrCpy $Update 0
  ${GetParameters} $0
  ClearErrors
  ${GetOptions} $0 "/UPDATE" $1
  ${IfNot} ${Errors}
    StrCpy $Update 1
    ; 用户删掉的桌面快捷方式不要在更新时又加回来
    ${IfNot} ${FileExists} "$DESKTOP\Vela.lnk"
      SectionSetFlags ${IdDesktop} 0
    ${EndIf}
  ${EndIf}
FunctionEnd

Function SkipIfUpdate
  ${If} $Update == 1
    Abort
  ${EndIf}
FunctionEnd

Function .onInstSuccess
  ${If} $Update == 1
    Exec '"$INSTDIR\Vela.exe"'
  ${EndIf}
FunctionEnd

Section "Uninstall"
  Call un.WaitClosed
  ExecWait '"$INSTDIR\Vela.exe" --unregister'
  Call un.FreeThumb
  Delete "$SMPROGRAMS\Vela.lnk"
  Delete "$DESKTOP\Vela.lnk"
  ; 只删除本程序装过的文件，不递归清空目录
  !include "${FILELIST}"
  Delete "$INSTDIR\Uninstall.exe"
  SetOutPath "$TEMP"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${UNKEY}"
  MessageBox MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2 "$(DropData)" /SD IDNO IDNO keep
  RMDir /r "$APPDATA\Vela"
  keep:
SectionEnd
