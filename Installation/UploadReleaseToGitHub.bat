@echo off
setlocal EnableExtensions EnableDelayedExpansion

set "SCRIPT_DIR=%~dp0"
set "ROOT_DIR=%SCRIPT_DIR%.."
set "CHANGELOG_PATH=%ROOT_DIR%\CHANGELOG.md"

set "TAG=%~1"
set "TITLE=%~2"
set "NOTES_FILE=%TEMP%\LicLink_release_notes_%RANDOM%%RANDOM%.md"

where gh >nul 2>&1
if errorlevel 1 (
    echo Fehler: GitHub CLI gh wurde nicht gefunden.
    echo Installation: https://cli.github.com/
    exit /b 1
)

gh auth status >nul 2>&1
if errorlevel 1 (
    echo Fehler: gh ist nicht angemeldet. Bitte zuerst gh auth login ausfuehren.
    exit /b 1
)

set "LATEST_SETUP="
for /f "delims=" %%F in ('dir /b /a:-d /o:-d "%SCRIPT_DIR%LicLink_Setup_V*.exe" 2^>nul') do (
    set "LATEST_SETUP=%%F"
    goto :setup_found
)

:setup_found
if not defined LATEST_SETUP (
    echo Fehler: Keine Setup-Datei mit Muster LicLink_Setup_V*.exe im Ordner Installation gefunden.
    echo Fuehre zuerst BuildRelease.bat aus.
    exit /b 1
)

set "ASSET_PATH=%SCRIPT_DIR%%LATEST_SETUP%"

if "%TAG%"=="" (
    set "VERSION=!LATEST_SETUP:LicLink_Setup_V=!"
    set "VERSION=!VERSION:.exe=!"
    set "TAG=v!VERSION!"
)

if "%TITLE%"=="" set "TITLE=LicLink !TAG!"

set "RELEASE_VERSION=!TAG!"
if /I "!RELEASE_VERSION:~0,1!"=="v" set "RELEASE_VERSION=!RELEASE_VERSION:~1!"

if not exist "!CHANGELOG_PATH!" (
    echo Fehler: CHANGELOG.md nicht gefunden unter "!CHANGELOG_PATH!".
    exit /b 1
)

set "CHANGELOG_PATH=!CHANGELOG_PATH!"
set "NOTES_FILE=!NOTES_FILE!"
set "RELEASE_VERSION=!RELEASE_VERSION!"

powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference='Stop'; $changelogPath=$env:CHANGELOG_PATH; $notesFile=$env:NOTES_FILE; $version=$env:RELEASE_VERSION; $content=Get-Content -LiteralPath $changelogPath; $candidates=@($version); if($version -match '^\d+\.\d+\.\d+\.\d+$'){ $parts=$version.Split('.'); $candidates += ($parts[0] + '.' + $parts[1] + '.' + $parts[2]); } $notes=$null; foreach($candidate in $candidates){ $start=-1; for($i=0; $i -lt $content.Count; $i++){ if($content[$i] -match ('^##\s*\[' + [regex]::Escape($candidate) + '\]\s*$')){ $start=$i; break; } } if($start -ge 0){ $end=$content.Count; for($j=$start+1; $j -lt $content.Count; $j++){ if($content[$j] -match '^##\s*\['){ $end=$j; break; } } if($end -gt $start+1){ $section=$content[($start+1)..($end-1)] -join [Environment]::NewLine; $notes=('## Changelog ' + $candidate + [Environment]::NewLine + [Environment]::NewLine + $section.Trim()); break; } } } if([string]::IsNullOrWhiteSpace($notes)){ $notes='Keine passenden Changelog-Eintraege fuer Version ' + $version + ' gefunden.'; } Set-Content -LiteralPath $notesFile -Value $notes -Encoding UTF8"
if errorlevel 1 (
    echo Fehler: Release-Notes konnten nicht aus CHANGELOG.md erzeugt werden.
    exit /b 1
)

echo Verwende Tag: !TAG!
echo Verwende Asset: "%ASSET_PATH%"
echo Verwende Release-Notes: "!NOTES_FILE!"

pushd "%ROOT_DIR%"
gh release view "!TAG!" >nul 2>&1
if errorlevel 1 (
    echo Release !TAG! existiert noch nicht. Erstelle neue Release...
    gh release create "!TAG!" "%ASSET_PATH%" --title "!TITLE!" --notes-file "!NOTES_FILE!"
    if errorlevel 1 (
        popd
        del /q "!NOTES_FILE!" >nul 2>&1
        echo Fehler: Release konnte nicht erstellt werden.
        exit /b 1
    )
) else (
    echo Release !TAG! existiert bereits. Lade Asset hoch...
    gh release upload "!TAG!" "%ASSET_PATH%" --clobber
    if errorlevel 1 (
        popd
        del /q "!NOTES_FILE!" >nul 2>&1
        echo Fehler: Asset-Upload fehlgeschlagen.
        exit /b 1
    )

    echo Aktualisiere Release-Information mit Changelog...
    gh release edit "!TAG!" --title "!TITLE!" --notes-file "!NOTES_FILE!"
    if errorlevel 1 (
        popd
        del /q "!NOTES_FILE!" >nul 2>&1
        echo Fehler: Release-Information konnte nicht aktualisiert werden.
        exit /b 1
    )
)
popd

del /q "!NOTES_FILE!" >nul 2>&1

echo Erfolg: GitHub Release aktualisiert.
exit /b 0
