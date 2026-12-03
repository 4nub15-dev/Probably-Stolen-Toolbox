@echo off

setlocal EnableExtensions DisableDelayedExpansion

set "KIT_ROOT=%~dp0"

set "INSTALL_SCRIPT=%KIT_ROOT%BUILD-AND-INSTALL.ps1"

if not exist "%INSTALL_SCRIPT%" (

    echo ERROR: BUILD-AND-INSTALL.ps1 is missing.

    pause

    exit /b 1

)

where powershell.exe >nul 2>nul

if errorlevel 1 (

    echo ERROR: Windows PowerShell could not be found.

    pause

    exit /b 1

)

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%INSTALL_SCRIPT%" %*

set "RESULT=%ERRORLEVEL%"

echo.

if "%RESULT%"=="0" (

    echo Script completed.

) else (

    echo Script finished with error %RESULT%.

)

pause

exit /b %RESULT%

