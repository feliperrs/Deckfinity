@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0Tools\BalanceAudit\Run-BalanceAudit.ps1" %*
set "auditExit=%ERRORLEVEL%"
echo.
if not "%auditExit%"=="0" echo Balance audit failed with exit code %auditExit%.
pause
exit /b %auditExit%
