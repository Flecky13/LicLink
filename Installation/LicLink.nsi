;--------------------------------
; LicLink installer for the local Release build output
;--------------------------------
!include "MUI2.nsh"

!define AppName "LicLink"
!define Publisher "Pedro Tepe"
!define SourcePath "..\LicLink.App\bin\Release\net8.0-windows"
!define MainExe "LicLink.App.exe"
!define MainExePath "${SourcePath}\${MainExe}"
!define AppIcon "..\Bilder\Toolicon.ico"
!define MUI_ICON "${AppIcon}"
!define MUI_UNICON "${AppIcon}"

;--------------------------------
; Dateiversion aus der gebauten EXE lesen
;--------------------------------
!getdllversion "${MainExePath}" expv_
!define AppVersion "${expv_1}.${expv_2}.${expv_3}.${expv_4}"
!define VersionShort "${expv_1}.${expv_2}"
!define OutFilename "${AppName}_Setup_V${AppVersion}.exe"

Name "${AppName} ${VersionShort}"
OutFile "${OutFilename}"
InstallDir "$PROGRAMFILES\${AppName}"
InstallDirRegKey HKLM "Software\${AppName}" "Install_Dir"
Icon "${AppIcon}"
UninstallIcon "${AppIcon}"
Caption "${AppName} Installer"
BrandingText "${Publisher}"
RequestExecutionLevel admin

;--------------------------------
; GUI-Seiten
;--------------------------------
!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_LANGUAGE "German"

;--------------------------------
; Hilfsfunktionen
;--------------------------------
Function un.IsProcessRunning
    nsExec::ExecToStack 'tasklist /FI "IMAGENAME eq ${MainExe}" /FO CSV /NH'
    Pop $1
    Pop $2

    StrCpy $3 $2 5
    StrCmp $3 "INFO:" 0 +4
        StrCpy $0 "0"
        Return

    StrCpy $0 "1"
FunctionEnd

;--------------------------------
; Installation
;--------------------------------
Section "Install"
    SetOutPath "$INSTDIR"
    File /r "${SourcePath}\*.*"
    File /oname=Toolicon.ico "${AppIcon}"

    CreateDirectory "$COMMONAPPDATA\LicLink"
    nsExec::ExecToLog 'icacls "$COMMONAPPDATA\LicLink" /grant *S-1-5-11:(OI)(CI)M /T /C'

    CreateDirectory "$SMPROGRAMS\${AppName}"
    CreateShortCut "$SMPROGRAMS\${AppName}\${AppName}.lnk" "$INSTDIR\${MainExe}" "" "$INSTDIR\Toolicon.ico" 0
    CreateShortCut "$DESKTOP\${AppName}.lnk" "$INSTDIR\${MainExe}" "" "$INSTDIR\Toolicon.ico" 0

    WriteUninstaller "$INSTDIR\Uninstall.exe"

    WriteRegStr HKLM "Software\${AppName}" "Install_Dir" "$INSTDIR"

    SetRegView 64
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}" "DisplayName" "${AppName}"
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}" "DisplayVersion" "${AppVersion}"
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}" "Publisher" "${Publisher}"
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}" "DisplayIcon" "$INSTDIR\Toolicon.ico"
    WriteRegDWORD HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}" "NoModify" 1
    WriteRegDWORD HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}" "NoRepair" 1
    SetRegView 32
SectionEnd

;--------------------------------
; Uninstaller
;--------------------------------
Section "Uninstall"
LoopCheckProcess:
    Call un.IsProcessRunning
    StrCmp $0 "1" 0 ContinueUninstall
        MessageBox MB_OK|MB_ICONEXCLAMATION "${AppName} laeuft noch. Bitte schliessen Sie das Programm und klicken Sie danach auf OK."
        Goto LoopCheckProcess

ContinueUninstall:
    Delete "$DESKTOP\${AppName}.lnk"
    Delete "$SMPROGRAMS\${AppName}\${AppName}.lnk"
    Delete "$SMSTARTUP\${AppName}.lnk"
    RMDir "$SMPROGRAMS\${AppName}"

    DeleteRegKey HKLM "Software\${AppName}"

    SetRegView 64
    DeleteRegKey HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppName}"
    SetRegView 32

    RMDir /r "$INSTDIR"
SectionEnd

;--------------------------------
; Events nach der Installation
;--------------------------------
Function .onInstSuccess
    MessageBox MB_YESNO|MB_ICONQUESTION "Moechten Sie ${AppName} jetzt starten?" IDNO +2
        Exec '"$INSTDIR\${MainExe}"'

FunctionEnd
