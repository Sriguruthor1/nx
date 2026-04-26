@echo off
REM Enterprise Test Suite Runner

echo ========================================
echo NX CAD Agent - Enterprise Test Suite
echo ========================================
echo.

REM Check if test executable exists
if not exist "bin\Release\NXCadAgent.exe" (
    if not exist "bin\Debug\NXCadAgent.exe" (
        echo ERROR: Build not found
        echo Please build the project first
        pause
        exit /b 1
    )
    set BUILD_PATH=bin\Debug
) else (
    set BUILD_PATH=bin\Release
)

echo Using build: %BUILD_PATH%
echo.

REM Run tests with default parameters (100 commands, 10% failure rate)
echo Running enterprise tests...
echo.

"%BUILD_PATH%\NXCadAgent.exe" test 100 0.1

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ========================================
    echo ✓ ENTERPRISE VALIDATION PASSED
    echo ========================================
) else (
    echo.
    echo ========================================
    echo ❌ ENTERPRISE VALIDATION FAILED
    echo ========================================
)

echo.
pause
