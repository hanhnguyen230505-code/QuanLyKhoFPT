@echo off
chcp 65001 >nul
title Quan Ly Kho FPT - Local Server
cd /d "%~dp0"

set "EXE_PATH=bin\Release\net8.0\QuanLyKhoFPT.exe"

if not exist "%EXE_PATH%" (
    echo Dang build ban Release lan dau...
    dotnet build -c Release --no-restore
    if errorlevel 1 (
        echo Build that bai! Nhan phim bat ky de thoat.
        pause >nul
        exit /b 1
    )
)

echo ==================================================
echo   KHOI DONG QUAN LY KHO FPT
echo   Dia chi: http://localhost:5162
echo   Tai khoan mac dinh: admin / 123456
echo   De tat server: Nhan Ctrl+C hoac dong cua so nay.
echo ==================================================
echo.

start "" /b cmd /c "timeout /t 2 /nobreak >nul && start http://localhost:5162"
"%EXE_PATH%" --urls http://localhost:5162
