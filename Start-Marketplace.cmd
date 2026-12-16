@echo off
setlocal
cd /d "%~dp0"
if not exist "Marketplace.API\bin\Debug\net10.0\Marketplace.API.exe" goto build
if exist "Marketplace.WPF\bin\Debug\net10.0-windows\Marketplace.WPF.exe" goto check
:build
if not exist "Marketplace.API\bin\Debug\net10.0\Marketplace.API.exe" (
    dotnet build Marketplace.API -c Debug || goto failed
)
dotnet build Marketplace.WPF -c Debug || goto failed
:check
call :ready && goto open
curl.exe --noproxy localhost --connect-timeout 1 --max-time 3 -kfs https://localhost:7043/api/categories >nul
if not errorlevel 1 (
    echo Close the previous Marketplace API window, then start this file again.
    goto failed
)
start "Marketplace API" cmd /k "dotnet run --no-build -c Debug --project Marketplace.API --launch-profile Marketplace.API"
for /l %%i in (1,1,45) do (
    timeout /t 1 /nobreak >nul
    call :ready && goto open
)
echo API failed to start. Check the Marketplace API window.
:failed
pause
exit /b 1
:ready
curl.exe --noproxy localhost --connect-timeout 1 --max-time 3 -kfs https://localhost:7043/api/ready/wongg-reviews >nul
exit /b %errorlevel%
:open
start "" "Marketplace.WPF\bin\Debug\net10.0-windows\Marketplace.WPF.exe"
exit /b 0



