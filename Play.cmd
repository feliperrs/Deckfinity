@echo off
set "godot=C:\Godot\Godot_4.8_DotNet\Godot_v4.8-stable_mono_win64.exe"
if not exist "%godot%" (
    echo Godot was not found at "%godot%".
    pause
    exit /b 1
)
cd /d "%~dp0"
dotnet build Deckfinity.csproj --nologo
if errorlevel 1 (
    pause
    exit /b 1
)
start "" "%godot%" --path "%~dp0."
