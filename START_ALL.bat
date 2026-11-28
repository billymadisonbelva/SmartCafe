@echo off
title Smart Cafe Ecosystem Launcher
echo Memulai Smart Cafe Ecosystem...

start "SmartCafe API (Port 5150)" /D "C:\Users\A M D\SmartCafe\Desktop\SmartCafe.Api\bin\Debug\net8.0" "C:\Users\A M D\SmartCafe\Desktop\SmartCafe.Api\bin\Debug\net8.0\SmartCafe.Api.exe"
timeout /t 2 /nobreak >nul

start "SmartCafe Desktop POS" /D "C:\Users\A M D\SmartCafe\Desktop\SmartCafe.Desktop\bin\Debug\net8.0-windows" "C:\Users\A M D\SmartCafe\Desktop\SmartCafe.Desktop\bin\Debug\net8.0-windows\SmartCafe.Desktop.exe"

start "SmartCafe Mobile Web (Port 8080)" cmd /c "python -m http.server 8080 --directory ""C:\Users\A M D\SmartCafe\Mobile\build\web"""
timeout /t 2 /nobreak >nul

start "" "http://localhost:8080"
echo Semua aplikasi sudah dijalankan!
