@echo off
setlocal
rem EyeGuardian - local build
rem   build.bat                -> dist\EyeGuardian\EyeGuardian.exe  (needs the .NET 8 Desktop Runtime)
rem   build.bat selfcontained  -> bigger exe that runs on any Windows 10/11 x64
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 8 SDK not found. Install it with:  winget install Microsoft.DotNet.SDK.8
  pause
  exit /b 1
)
set SC=false
if /i "%~1"=="selfcontained" set SC=true

echo [1/2] Running core logic tests...
dotnet run --project Tests\CoreTests.csproj -c Release
if errorlevel 1 (
  echo Core tests failed - not building.
  pause
  exit /b 1
)
echo.
echo [2/2] Building EyeGuardian ...
dotnet publish EyeGuardian\EyeGuardian.csproj -c Release -r win-x64 --self-contained %SC% -p:PublishSingleFile=true -o dist\EyeGuardian
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)
echo.
echo Done:  dist\EyeGuardian\EyeGuardian.exe
pause
