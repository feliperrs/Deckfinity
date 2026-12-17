@echo off
set "godot=C:\Godot\Godot_4.8_DotNet\Godot_v4.8-stable_mono_win64.exe"
if not exist "%godot%" (
    echo Godot was not found at "%godot%".
    pause
    exit /b 1
)
start "" "%godot%" --path "%~dp0."
