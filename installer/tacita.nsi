; Tacita NSIS Installer
; Build: makensis installer/tacita.nsi
; Build framework-dependent: makensis /DAPP_FD=1 installer/tacita.nsi

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "nsDialogs.nsh"

; ============================================================================
; Configuration
; ============================================================================
!define APP_NAME "Tacita"
; build-release.sh passes the real version with -DAPP_VERSION=...
!ifndef APP_VERSION
  !define APP_VERSION "0.0.0-dev"
!endif
!define APP_PUBLISHER "JamDevLab"
!define APP_WEBSITE "https://github.com/JamDevLab/tacita"
!define APP_EXE "Tacita.exe"

!ifndef APP_FD
  !define APP_FD 0
!endif

!if ${APP_FD} == 1
  !define OUTPUT_SUFFIX "-fd"
  !define NEED_DOTNET 1
!else
  !define OUTPUT_SUFFIX "-sc"
  !define NEED_DOTNET 0
!endif

; Output
OutFile "../dist/Tacita-Setup-${APP_VERSION}${OUTPUT_SUFFIX}.exe"
InstallDir "$LOCALAPPDATA\Tacita"
InstallDirRegKey HKCU "Software\Tacita" ""

; Request admin for per-machine install, but default to per-user
RequestExecutionLevel user

; ============================================================================
; Pages
; ============================================================================
!define MUI_ICON "${NSISDIR}\Contrib\Graphics\Icons\modern-install.ico"
!define MUI_UNICON "${NSISDIR}\Contrib\Graphics\Icons\modern-uninstall.ico"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "../LICENSE"
!insertmacro MUI_PAGE_DIRECTORY
!if ${NEED_DOTNET} == 1
  Page custom CheckDotNetRuntime ShowDotNetPage
!endif
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_WELCOME
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH

!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "German"

; ============================================================================
; Sections
; ============================================================================
Section "Main" SecMain
    SetOutPath $INSTDIR
    File /r "../publish\*"

    ; Create shortcuts
    CreateDirectory "$SMPROGRAMS\Tacita"
    CreateShortcut "$SMPROGRAMS\Tacita\Tacita.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0
    CreateShortcut "$DESKTOP\Tacita.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0

    ; Register uninstaller
    WriteUninstaller "$INSTDIR\uninstall.exe"

    ; Registry for uninstall
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "DisplayName" "${APP_NAME}"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "DisplayVersion" "${APP_VERSION}"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "Publisher" "${APP_PUBLISHER}"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "URLInfoAbout" "${APP_WEBSITE}"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "UninstallString" "$INSTDIR\uninstall.exe"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "QuietUninstallString" "$INSTDIR\uninstall.exe /S"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "DisplayIcon" "$INSTDIR\${APP_EXE}"
    WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "NoModify" 1
    WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "NoRepair" 1

    ; App registry
    WriteRegStr HKCU "Software\Tacita" "" $INSTDIR
SectionEnd

Section "Start Menu" SecStartMenu
    ; Already created in main section
SectionEnd

Section "Desktop Shortcut" SecDesktop
    ; Already created in main section
SectionEnd

; ============================================================================
; Uninstaller
; ============================================================================
Section "Uninstall"
    ; Remove shortcuts
    Delete "$SMPROGRAMS\Tacita\Tacita.lnk"
    Delete "$DESKTOP\Tacita.lnk"
    RMDir "$SMPROGRAMS\Tacita"

    ; Remove files
    Delete "$INSTDIR\*.*"
    RMDir /r "$INSTDIR"

    ; Remove registry
    DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita"
    DeleteRegKey HKCU "Software\Tacita"
SectionEnd

; ============================================================================
; Functions
; ============================================================================
; ============================================================================
; .NET 8 Desktop Runtime check (only for framework-dependent builds)
; ============================================================================
Var DotNetInstalled
Var DotNetDownloadLink

Function CheckDotNetRuntime
!if ${NEED_DOTNET} == 1
    ; Check for .NET 8 Desktop Runtime
    ReadRegStr $0 HKLM "SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App" "Version"
    ${If} $0 == ""
        ReadRegStr $0 HKLM "SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App" "Version"
    ${EndIf}
    ${If} $0 == ""
        StrCpy $0 "0"
    ${EndIf}
    ${If} $0 >= "8.0.0"
        StrCpy $DotNetInstalled 1
    ${Else}
        StrCpy $DotNetInstalled 0
    ${EndIf}

    ; If .NET is not installed, show the custom page
    ${If} $DotNetInstalled == 0
        ; Show custom page - will be handled by MUI_PAGE_CUSTOM
    ${Else}
        ; .NET is installed, skip the custom page
        Abort
    ${EndIf}
!else
    ; Self-contained build - no .NET check needed
    Abort
!endif
FunctionEnd

Function ShowDotNetPage
    !insertmacro MUI_HEADER_TEXT "Missing Dependency" "Tacita requires .NET 8 Desktop Runtime"

    ; Create a link control to the .NET download page
    nsDialogs::Create 1018
    Pop $0

    ${If} $0 == error
        Abort
    ${EndIf}

    ${NSD_CreateLabel} 10 10 100% 20u "Tacita requires the .NET 8 Desktop Runtime to run."
    Pop $0

    ${NSD_CreateLabel} 10 35 100% 20u "It is not currently installed on this system."
    Pop $0

    ${NSD_CreateLabel} 10 60 100% 20u "Please install it from the official Microsoft website:"
    Pop $0

    ; Create clickable link
    ${NSD_CreateLink} 10 85 100% 20u "https://dotnet.microsoft.com/download/dotnet/8.0"
    Pop $DotNetDownloadLink
    ${NSD_OnClick} $DotNetDownloadLink OpenDotNetLink

    ${NSD_CreateLabel} 10 115 100% 40u "After installing .NET 8 Desktop Runtime, click Next to continue the installation."
    Pop $0

    nsDialogs::Show
FunctionEnd

Function OpenDotNetLink
    ExecShell "open" "https://dotnet.microsoft.com/download/dotnet/8.0"
FunctionEnd

Function .onInit
!if ${NEED_DOTNET} == 1
    ; Check for .NET 8 Desktop Runtime
    ReadRegStr $0 HKLM "SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App" "Version"
    ${If} $0 == ""
        ReadRegStr $0 HKLM "SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App" "Version"
    ${EndIf}
    ${If} $0 == ""
        StrCpy $0 "0"
    ${EndIf}
    ${If} $0 < "8.0.0"
        StrCpy $DotNetInstalled 0
    ${Else}
        StrCpy $DotNetInstalled 1
    ${EndIf}
!endif
FunctionEnd

Function un.onUninstallConfirm
    MessageBox MB_ICONQUESTION|MB_YESNO "Uninstall ${APP_NAME} ${APP_VERSION}?"
    ${If} $0 != IDYES
        Abort
    ${EndIf}
FunctionEnd