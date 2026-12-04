@echo off
chcp 936 >nul
cd /d "%~dp0"
echo ==========================================
echo    天龙启动器 v11.7  验证绕过 (解锁主窗口)
echo ==========================================
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tl-unlock.ps1" %*
echo.
pause
