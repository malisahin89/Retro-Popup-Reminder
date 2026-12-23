@echo off
setlocal
title RetroPopup Uninstall

taskkill /IM RetroPopup.exe /F >nul 2>&1
ping -n 2 127.0.0.1 >nul

reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v RetroPopup /f >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run" /v RetroPopup /f >nul 2>&1

reg delete "HKCU\Software\RetroPopup" /f >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\RetroPopup" /f >nul 2>&1

if exist "%APPDATA%\RetroPopup" rmdir /s /q "%APPDATA%\RetroPopup"
if exist "%LOCALAPPDATA%\RetroPopup" rmdir /s /q "%LOCALAPPDATA%\RetroPopup"
if exist "%TEMP%\.net\RetroPopup" rmdir /s /q "%TEMP%\.net\RetroPopup"

echo.
echo Kaldirma tamamlandi. Simdi bu klasordeki RetroPopup.exe ve uninstall.bat dosyalarini silebilirsiniz.
echo.
pause
if exist "%~dp0RetroPopup.exe" explorer /select,"%~dp0RetroPopup.exe"
exit /b 0
