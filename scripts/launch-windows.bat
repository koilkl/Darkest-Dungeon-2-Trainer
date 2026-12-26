@echo off
rem 暗黑地牢2小助手 - Windows double-click launcher
rem Double-click this file to enable editor prefs (-allowEditorPrefs) and start the game.
rem Recommended location: the game root (next to "Darkest Dungeon II.exe").
rem Requires BepInEx 5 (winhttp.dll doorstop) and DD2Companion.dll to be installed.
setlocal

rem --- locate the game root (marked by "Darkest Dungeon II.exe") ---
set "GAME=%~dp0"
if not exist "%GAME%Darkest Dungeon II.exe" set "GAME=%ProgramFiles(x86)%\Steam\steamapps\common\Darkest Dungeon II"
if not exist "%GAME%\Darkest Dungeon II.exe" (
    echo [x] Game folder not found. Put this file in the game root,
    echo     or edit the GAME variable inside this script.
    pause
    exit /b 1
)

rem --- enable cheats: ensure editor_prefs.txt contains ENABLE_CHEATS-true ---
set "PREFS=%GAME%\Darkest Dungeon II_Data\StreamingAssets\editor_prefs.txt"
if exist "%PREFS%" (
    findstr /b /c:"ENABLE_CHEATS-true" "%PREFS%" >nul 2>&1
    if errorlevel 1 (
        echo.>>"%PREFS%"
        echo ENABLE_CHEATS-true>>"%PREFS%"
    )
)

echo Starting Darkest Dungeon II with cheats enabled ...
start "" "%GAME%\Darkest Dungeon II.exe" -allowEditorPrefs
endlocal
