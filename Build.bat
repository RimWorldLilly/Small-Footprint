@echo off
setlocal
set "MOD_ROOT=%~dp0"
set "GAME_ROOT=%MOD_ROOT%..\.."
set "PROJECT=%MOD_ROOT%Source\LillyGravshipSmallFootprint.csproj"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET SDK is required to build this mod.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

if not exist "%GAME_ROOT%\Assembly-CSharp.dll" (
    echo ERROR: RimWorld Assembly-CSharp.dll not found: "%GAME_ROOT%\Assembly-CSharp.dll"
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

if not exist "%GAME_ROOT%\UnityStubs.dll" (
    echo ERROR: RimWorld UnityStubs.dll not found: "%GAME_ROOT%\UnityStubs.dll"
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

dotnet build "%PROJECT%" --configuration Release --nologo
set "BUILD_EXIT_CODE=%ERRORLEVEL%"

if "%BUILD_EXIT_CODE%"=="0" (
    echo.
    echo Build succeeded: "%MOD_ROOT%Assemblies\Lilly.GravshipSmallFootprint.dll"
)

:finish
if not "%BUILD_EXIT_CODE%"=="0" echo Build failed with exit code %BUILD_EXIT_CODE%.
if /I not "%~1"=="/nopause" pause
exit /b %BUILD_EXIT_CODE%
