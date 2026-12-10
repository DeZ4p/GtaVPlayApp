; ═══════════════════════════════════════════════════════════════
; File        : setup.nsi
; Description : Professional NSIS installer for GTA V Play App v1.1.0 —
;               per-user install, Start Menu + Desktop shortcuts, Add/Remove Programs
;               (HKCU Uninstall key) and a full uninstaller that can also wipe settings.
; Build       : makensis -DAPP_ICON=<abs path to app.ico> -DPUBLISH_DIR=<abs publish dir>
;                         -DOUTFILE=<abs output path> setup.nsi
; ───────────────────────────────────────────────────────────────
; Author      : DeZ4p
; Telegram    : https://t.me/DeZ4p
; GitHub      : https://github.com/DeZ4p
; Email       : babak.inj3ct0r@gmail.com
; ═══════════════════════════════════════════════════════════════
!include "MUI2.nsh"
!include "FileFunc.nsh"

!ifndef APP_ICON
  !error "APP_ICON define missing (absolute path to app.ico)"
!endif
!ifndef PUBLISH_DIR
  !error "PUBLISH_DIR define missing (absolute path to the self-contained publish folder)"
!endif
!ifndef OUTFILE
  !error "OUTFILE define missing (absolute path for the setup .exe)"
!endif

Unicode true
SetCompressor /SOLID lzma

!define APP_NAME      "GTA V Play App"
!define APP_VERSION   "1.0.0"
!define APP_PUBLISHER "DeZ4p"
!define APP_URL       "https://github.com/DeZ4p"
!define APP_EXE       "GtaVPlayApp.exe"
!define REG_APP_KEY   "Software\GtaVPlayApp"
!define REG_UNINST   "Software\Microsoft\Windows\CurrentVersion\Uninstall\GtaVPlayApp"

Name "${APP_NAME} ${APP_VERSION}"
OutFile "${OUTFILE}"
BrandingText "${APP_NAME} v${APP_VERSION} - ${APP_PUBLISHER}"

; Per-user install: no UAC prompt; the app itself elevates its manifest when launched.
InstallDir "$LOCALAPPDATA\Programs\${APP_NAME}"
InstallDirRegKey HKCU "${REG_APP_KEY}" "InstallDir"
RequestExecutionLevel user

!define MUI_ICON   "${APP_ICON}"
!define MUI_UNICON "${APP_ICON}"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Run ${APP_NAME} now"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"

; ───────────────────────── Install ─────────────────────────

Section "GTA V Play App (required)" SecMain
  SectionIn RO

  SetOutPath "$INSTDIR"
  File /r "${PUBLISH_DIR}/*.*"

  ; Uninstaller (also exposed in the Start Menu)
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  ; Start Menu shortcuts
  CreateDirectory "$SMPROGRAMS\${APP_NAME}"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\Uninstall ${APP_NAME}.lnk" "$INSTDIR\Uninstall.exe"

  ; Add / Remove Programs entry (HKCU — per-user, no admin needed)
  WriteRegStr HKCU "${REG_UNINST}" "DisplayName"          "${APP_NAME}"
  WriteRegStr HKCU "${REG_UNINST}" "DisplayVersion"       "${APP_VERSION}"
  WriteRegStr HKCU "${REG_UNINST}" "Publisher"            "${APP_PUBLISHER}"
  WriteRegStr HKCU "${REG_UNINST}" "URLInfoAbout"         "${APP_URL}"
  WriteRegStr HKCU "${REG_UNINST}" "DisplayIcon"          "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${REG_UNINST}" "UninstallString"      '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${REG_UNINST}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegStr HKCU "${REG_UNINST}" "InstallLocation"      "$INSTDIR"
  WriteRegStr HKCU "${REG_UNINST}" "NoModify"             "1"
  WriteRegStr HKCU "${REG_UNINST}" "NoRepair"             "1"

  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${REG_UNINST}" "EstimatedSize" $0

  WriteRegStr HKCU "${REG_APP_KEY}" "InstallDir" "$INSTDIR"
SectionEnd

Section "Desktop shortcut" SecDesktop
  CreateShortcut "$DESKTOP\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SecMain}    "Core application files, Start Menu shortcuts and the Add/Remove Programs entry."
  !insertmacro MUI_DESCRIPTION_TEXT ${SecDesktop} "Create a shortcut on the desktop."
!insertmacro MUI_FUNCTION_DESCRIPTION_END

; ───────────────────────── Uninstall ─────────────────────────

Function un.onInit
  ; Refuse to uninstall while the app is running (window title lookup).
  FindWindow $0 "" "${APP_NAME}"
  StrCmp $0 0 continueInstall
  MessageBox MB_OK|MB_ICONEXCLAMATION "${APP_NAME} is running. Close it first, then try again."
  Abort
continueInstall:
FunctionEnd

Section "Uninstall"
  ; Core files (the install folder belongs to us alone — remove it wholesale)
  RMDir /r "$INSTDIR"

  ; Shortcuts
  Delete "$DESKTOP\${APP_NAME}.lnk"
  RMDir /r "$SMPROGRAMS\${APP_NAME}"

  ; Add / Remove Programs entry + app registry data
  DeleteRegKey HKCU "${REG_UNINST}"
  DeleteRegKey HKCU "${REG_APP_KEY}"

  ; Optional: wipe user settings (%LOCALAPPDATA%\GtaVPlayApp — language, path, history)
  MessageBox MB_YESNO|MB_ICONQUESTION \
    "Also delete your settings and session history?$\r$\n(%LOCALAPPDATA%\GtaVPlayApp)" \
    IDYES deleteSettings IDNO keepSettings
deleteSettings:
  RMDir /r "$LOCALAPPDATA\GtaVPlayApp"
keepSettings:
SectionEnd
