@echo off
REM Build Inno Setup Installer for NX CAD Agent

echo ========================================
echo NX CAD Agent - Installer Builder
echo ========================================
echo.

REM Check if Inno Setup is installed
set INNO_PATH="C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if not exist %INNO_PATH% (
    echo ERROR: Inno Setup not found at %INNO_PATH%
    echo.
    echo Please install Inno Setup 6 from:
    echo https://jrsoftware.org/isinfo.php
    echo.
    pause
    exit /b 1
)

REM Check if Release build exists
if not exist "bin\Release\NXCadAgent.exe" (
    echo ERROR: Release build not found
    echo.
    echo Please build the project in Release mode first:
    echo   dotnet build -c Release
    echo.
    pause
    exit /b 1
)

echo Building installer...
echo.

REM Compile the installer
%INNO_PATH% "installer.iss"

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ========================================
    echo SUCCESS: Installer created!
    echo ========================================
    echo.
    echo Output: installer_output\NXCadAgent_Setup.exe
    echo.
    echo You can now distribute this installer to users.
    echo.
) else (
    echo.
    echo ========================================
    echo ERROR: Installer build failed
    echo ========================================
    echo.
)

pause
