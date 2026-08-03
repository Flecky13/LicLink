@echo off
setlocal EnableExtensions EnableDelayedExpansion

set "SCRIPT_DIR=%~dp0"
set "ROOT_DIR=%SCRIPT_DIR%.."
set "PROJECT_FILE=%ROOT_DIR%\LicLink.App\LicLink.App.csproj"
set "NSI_FILE=%SCRIPT_DIR%LicLink.nsi"
set "MAKENSIS_EXE="

echo [LicLink] Release build gestartet.

where dotnet >nul 2>&1
if errorlevel 1 (
    echo Fehler: dotnet wurde nicht gefunden.
    exit /b 1
)

where makensis >nul 2>&1
if not errorlevel 1 (
    set "MAKENSIS_EXE=makensis"
) else (
    if defined NSIS_HOME if exist "%NSIS_HOME%\makensis.exe" set "MAKENSIS_EXE=%NSIS_HOME%\makensis.exe"
    if not defined MAKENSIS_EXE if exist "%ProgramFiles%\NSIS\makensis.exe" set "MAKENSIS_EXE=%ProgramFiles%\NSIS\makensis.exe"
    if not defined MAKENSIS_EXE if exist "%ProgramFiles(x86)%\NSIS\makensis.exe" set "MAKENSIS_EXE=%ProgramFiles(x86)%\NSIS\makensis.exe"
)

if not defined MAKENSIS_EXE (
    echo Fehler: makensis wurde nicht gefunden.
    echo Loesung 1: NSIS installieren und makensis in PATH aufnehmen.
    echo Loesung 2: NSIS nach "%ProgramFiles%\NSIS" oder "%ProgramFiles(x86)%\NSIS" installieren.
    echo Loesung 3: Umgebungsvariable NSIS_HOME auf den NSIS-Ordner setzen.
    exit /b 1
)

if not exist "%PROJECT_FILE%" (
    echo Fehler: Projektdatei nicht gefunden: "%PROJECT_FILE%"
    exit /b 1
)

if not exist "%NSI_FILE%" (
    echo Fehler: NSIS-Skript nicht gefunden: "%NSI_FILE%"
    exit /b 1
)

echo [1/4] Restore...
dotnet restore "%PROJECT_FILE%"
if errorlevel 1 goto :error

echo [2/4] Publish Release...
dotnet publish "%PROJECT_FILE%" -c Release -f net8.0-windows --no-restore
if errorlevel 1 goto :error

echo [3/4] Installer bauen...
pushd "%SCRIPT_DIR%"
"%MAKENSIS_EXE%" "LicLink.nsi"
if errorlevel 1 (
    popd
    goto :error
)
popd

echo [4/4] Fertig.

set "LATEST_SETUP="
for /f "delims=" %%F in ('dir /b /a:-d /o:-d "%SCRIPT_DIR%LicLink_Setup_V*.exe" 2^>nul') do (
    set "LATEST_SETUP=%%F"
    goto :found
)

:found
if defined LATEST_SETUP (
    echo Setup-Datei: "%SCRIPT_DIR%%LATEST_SETUP%"
) else (
    echo Hinweis: Keine Setup-Datei mit Muster LicLink_Setup_V*.exe gefunden.
)

exit /b 0

:error
echo Fehler: Release-Build oder Installer-Erzeugung fehlgeschlagen.
exit /b 1
