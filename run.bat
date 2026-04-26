@echo off
echo ========================================
echo   NX CAD Agent - Production UI
echo ========================================
echo.

REM Check if NX is running
tasklist /FI "IMAGENAME eq ugraf.exe" 2>NUL | find /I /N "ugraf.exe">NUL
if "%ERRORLEVEL%"=="0" (
    echo [OK] NX is running
) else (
    echo [WARNING] NX is not running. Please start NX first.
    echo.
    pause
    exit /b 1
)

echo.
echo Starting NX CAD Agent...
echo.

REM Run the application
cd /d "%~dp0"
if exist "bin\Release\net48\NXCadAgent.exe" (
    start "" "bin\Release\net48\NXCadAgent.exe"
    echo Application started successfully!
) else if exist "bin\Debug\net48\NXCadAgent.exe" (
    start "" "bin\Debug\net48\NXCadAgent.exe"
    echo Application started successfully! (Debug version)
) else (
    echo [ERROR] Application not found. Please build the project first.
    echo.
    echo To build:
    echo   1. Open NX CAD Agent.sln in Visual Studio
    echo   2. Build ^> Build Solution (Ctrl+Shift+B)
    echo   3. Run this script again
    echo.
    pause
    exit /b 1
)

echo.
pause
