; Tacita NSIS Installer
; Build: makensis installer/tacita.nsi
; Build framework-dependent: makensis /DAPP_FD=1 installer/tacita.nsi

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "nsDialogs.nsh"
!include "FileFunc.nsh"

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

!define DOTNET_URL "https://dotnet.microsoft.com/download/dotnet/8.0"
; Runtime download page and flags (declared early: the install section uses them)
Var DotNetInstalled
Var InstallRuntime
Var RuntimeCheckbox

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
  Page custom ShowDotNetPage LeaveDotNetPage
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
!if ${NEED_DOTNET} == 1
Section "-DotNetRuntime"
    Call DetectDotNet
    ${If} $DotNetInstalled == 0
    ${AndIf} $InstallRuntime != 0
        DetailPrint "Downloading the .NET 8 Desktop Runtime from Microsoft..."
        ; The installer is checked for a valid Microsoft signature before it runs, and
        ; started elevated (one Windows permission prompt). 3010 = installed, reboot advised.
        nsExec::ExecToLog 'powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$$ErrorActionPreference=\"Stop\"; $$f=Join-Path $$env:TEMP \"tacita-dotnet8.exe\"; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; Invoke-WebRequest -UseBasicParsing \"https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe\" -OutFile $$f; $$s=Get-AuthenticodeSignature $$f; if($$s.Status -ne \"Valid\" -or $$s.SignerCertificate.Subject -notlike \"*Microsoft Corporation*\"){exit 2}; $$p=Start-Process $$f -ArgumentList \"/install\",\"/quiet\",\"/norestart\" -Verb RunAs -Wait -PassThru; Remove-Item $$f -ErrorAction SilentlyContinue; exit $$p.ExitCode"'
        Pop $0
        Call DetectDotNet
        ${If} $DotNetInstalled == 0
            MessageBox MB_ICONEXCLAMATION|MB_OK "The .NET 8 Desktop Runtime could not be installed automatically (code $0).$\r$\nTacita is installed, but will not start until you install it from:$\r$\n${DOTNET_URL}" /SD IDOK
        ${EndIf}
    ${EndIf}
SectionEnd
!endif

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

    ; Remove files. The folder is chosen by the user, so only one named Tacita is deleted as a whole.
    ${GetFileName} "$INSTDIR" $0
    ${If} $0 == "Tacita"
        RMDir /r "$INSTDIR"
    ${Else}
        Delete "$INSTDIR\Tacita*.*"
        Delete "$INSTDIR\uninstall.exe"
        RMDir "$INSTDIR"
    ${EndIf}

    ; Remove registry
    DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita"
    DeleteRegKey HKCU "Software\Tacita"
    DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "Tacita"
SectionEnd

; ============================================================================
; Functions
; ============================================================================
; ============================================================================
; .NET 8 Desktop Runtime (only for framework-dependent builds)
; ============================================================================


; Looks for shared\Microsoft.WindowsDesktop.App\8.* in the .NET install folder. The folder
; check is more reliable than the registry, whose values are named after the versions.
Function DetectDotNet
    StrCpy $DotNetInstalled 0
    SetRegView 64
    ReadRegStr $1 HKLM "SOFTWARE\dotnet\Setup\InstalledVersions\x64" "InstallLocation"
    SetRegView 32
    ${If} $1 == ""
        StrCpy $1 "$PROGRAMFILES64\dotnet\"
    ${EndIf}
    ${If} ${FileExists} "$1\shared\Microsoft.WindowsDesktop.App\8.*"
        StrCpy $DotNetInstalled 1
    ${EndIf}
FunctionEnd

; Page creator: skipped (Abort) when the runtime is already installed.
Function ShowDotNetPage
    Call DetectDotNet
    ${If} $DotNetInstalled == 1
        Abort
    ${EndIf}

    !insertmacro MUI_HEADER_TEXT "Missing Dependency" "Tacita needs the .NET 8 Desktop Runtime"

    nsDialogs::Create 1018
    Pop $0
    ${If} $0 == error
        Abort
    ${EndIf}

    ${NSD_CreateLabel} 0 0 100% 30u "Tacita needs the .NET 8 Desktop Runtime, which is not installed on this PC."
    Pop $0

    ${NSD_CreateCheckbox} 0 38u 100% 24u "Download and install it for me (about 55 MB from Microsoft, Windows asks once for permission)"
    Pop $RuntimeCheckbox
    ${NSD_Check} $RuntimeCheckbox

    ${NSD_CreateLabel} 0 70u 100% 20u "Or install it yourself from the official page, then run this setup again:"
    Pop $0
    ${NSD_CreateLink} 0 90u 100% 12u "${DOTNET_URL}"
    Pop $0
    ${NSD_OnClick} $0 OpenDotNetLink

    nsDialogs::Show
FunctionEnd

Function LeaveDotNetPage
    ${NSD_GetState} $RuntimeCheckbox $InstallRuntime
FunctionEnd

Function OpenDotNetLink
    ExecShell "open" "${DOTNET_URL}"
FunctionEnd

Function .onInit
    ; Silent installs (/S) skip the page, so they install the runtime when it is missing.
    StrCpy $InstallRuntime 1
FunctionEnd

Function un.onUninstallConfirm
    MessageBox MB_ICONQUESTION|MB_YESNO "Uninstall ${APP_NAME} ${APP_VERSION}?"
    ${If} $0 != IDYES
        Abort
    ${EndIf}
FunctionEnd