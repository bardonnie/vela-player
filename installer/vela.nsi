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
!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "English"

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
