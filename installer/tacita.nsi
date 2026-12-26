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

; Without this every page calls the product "Name".
Name "${APP_NAME}"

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
; Setup closes a running Tacita, so offer to start it again.
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_WELCOME
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH

!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "German"

; ${U+....} keeps this file ASCII, so makensis reads it the same with every locale.
LangString RT_TITLE ${LANG_ENGLISH} "Missing Dependency"
LangString RT_TITLE ${LANG_GERMAN} "Fehlende Komponente"
LangString RT_NEEDED ${LANG_ENGLISH} "Tacita needs the .NET 8 Desktop Runtime"
LangString RT_NEEDED ${LANG_GERMAN} "Tacita braucht die .NET 8 Desktop Runtime"
LangString RT_MISSING ${LANG_ENGLISH} "Tacita needs the .NET 8 Desktop Runtime, which is not installed on this PC."
LangString RT_MISSING ${LANG_GERMAN} "Tacita braucht die .NET 8 Desktop Runtime. Sie ist auf diesem PC nicht installiert."
LangString RT_INSTALL ${LANG_ENGLISH} "Download and install it for me (about 55 MB from Microsoft, Windows asks once for permission)"
LangString RT_INSTALL ${LANG_GERMAN} "F${U+00FC}r mich herunterladen und installieren (etwa 55 MB von Microsoft, Windows fragt einmal um Erlaubnis)"
LangString RT_MANUAL ${LANG_ENGLISH} "Or install it yourself from the official page, then run this setup again:"
LangString RT_MANUAL ${LANG_GERMAN} "Oder selbst von der offiziellen Seite installieren und dieses Setup erneut starten:"
LangString RT_LOADING ${LANG_ENGLISH} "Downloading the .NET 8 Desktop Runtime from Microsoft..."
LangString RT_LOADING ${LANG_GERMAN} "Die .NET 8 Desktop Runtime wird von Microsoft heruntergeladen..."
LangString RT_FAILED ${LANG_ENGLISH} "The .NET 8 Desktop Runtime could not be installed automatically (code $0).$\r$\nTacita is installed, but will not start until you install it from:"
LangString RT_FAILED ${LANG_GERMAN} "Die .NET 8 Desktop Runtime konnte nicht automatisch installiert werden (Code $0).$\r$\nTacita wird installiert, startet aber erst, wenn du sie von hier installierst:"

LangString RUN_CLOSE ${LANG_ENGLISH} "Tacita is running and will be closed to continue."
LangString RUN_CLOSE ${LANG_GERMAN} "Tacita l${U+00E4}uft und wird beendet, damit es weitergehen kann."
LangString RUN_STUCK ${LANG_ENGLISH} "Tacita could not be closed. Exit it from its tray icon, then click Retry."
LangString RUN_STUCK ${LANG_GERMAN} "Tacita lie${U+00DF} sich nicht beenden. Beende es ${U+00FC}ber das Symbol im Infobereich und klicke auf Wiederholen."

; A running program's exe cannot be opened for writing: that is the test for "still running".
; Tacita is ended hard, so a muted microphone stays muted during an update. Uninstalling opens
; it first, because nothing would be left to do that afterwards.
!macro CLOSE_APP_FUNCTION UN
Function ${UN}CloseRunningApp
    IfFileExists "$INSTDIR\${APP_EXE}" 0 done
    ClearErrors
    FileOpen $0 "$INSTDIR\${APP_EXE}" a
    IfErrors 0 closed
    MessageBox MB_ICONINFORMATION|MB_OKCANCEL "$(RUN_CLOSE)" /SD IDOK IDOK close
    Abort
close:
!if "${UN}" == "un."
    ExecWait '"$INSTDIR\${APP_EXE}" --unmute'
    Sleep 500
!endif
    nsExec::Exec '"$SYSDIR\taskkill.exe" /F /IM ${APP_EXE}'
    Pop $0
    StrCpy $1 0
wait:
    Sleep 250
    ClearErrors
    FileOpen $0 "$INSTDIR\${APP_EXE}" a
    IfErrors 0 closed
    IntOp $1 $1 + 1
    IntCmp $1 20 0 wait
    MessageBox MB_ICONEXCLAMATION|MB_RETRYCANCEL "$(RUN_STUCK)" /SD IDCANCEL IDRETRY close
    Abort
closed:
    FileClose $0
done:
FunctionEnd
!macroend
!insertmacro CLOSE_APP_FUNCTION ""
!insertmacro CLOSE_APP_FUNCTION "un."

; ============================================================================
; Sections
; ============================================================================
!if ${NEED_DOTNET} == 1
Section "-DotNetRuntime"
    Call DetectDotNet
    ${If} $DotNetInstalled == 0
    ${AndIf} $InstallRuntime != 0
        DetailPrint "$(RT_LOADING)"
        ; The installer is checked for a valid Microsoft signature before it runs, and
        ; started elevated (one Windows permission prompt). 3010 = installed, reboot advised.
        nsExec::ExecToLog 'powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$$ErrorActionPreference=\"Stop\"; $$f=Join-Path $$env:TEMP \"tacita-dotnet8.exe\"; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; Invoke-WebRequest -UseBasicParsing \"https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe\" -OutFile $$f; $$s=Get-AuthenticodeSignature $$f; if($$s.Status -ne \"Valid\" -or $$s.SignerCertificate.Subject -notlike \"*Microsoft Corporation*\"){exit 2}; $$p=Start-Process $$f -ArgumentList \"/install\",\"/quiet\",\"/norestart\" -Verb RunAs -Wait -PassThru; Remove-Item $$f -ErrorAction SilentlyContinue; exit $$p.ExitCode"'
        Pop $0
        Call DetectDotNet
        ${If} $DotNetInstalled == 0
            MessageBox MB_ICONEXCLAMATION|MB_OK "$(RT_FAILED)$\r$\n${DOTNET_URL}" /SD IDOK
        ${EndIf}
    ${EndIf}
SectionEnd
!endif

Section "Main" SecMain
    Call CloseRunningApp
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
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "UninstallString" '"$INSTDIR\uninstall.exe"'
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tacita" "QuietUninstallString" '"$INSTDIR\uninstall.exe" /S'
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
    Call un.CloseRunningApp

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

    !insertmacro MUI_HEADER_TEXT "$(RT_TITLE)" "$(RT_NEEDED)"

    nsDialogs::Create 1018
    Pop $0
    ${If} $0 == error
        Abort
    ${EndIf}

    ${NSD_CreateLabel} 0 0 100% 30u "$(RT_MISSING)"
    Pop $0

    ${NSD_CreateCheckbox} 0 38u 100% 24u "$(RT_INSTALL)"
    Pop $RuntimeCheckbox
    ${NSD_Check} $RuntimeCheckbox

    ${NSD_CreateLabel} 0 70u 100% 20u "$(RT_MANUAL)"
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
