@echo off
setlocal
chcp 65001 >nul
title NEON-WALLPAPER - Build Tool
cd /d "%~dp0"

echo.
echo  ============================================
echo        NEON-WALLPAPER - BUILD TOOL
echo  ============================================
echo.

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] .NET SDK not found.
    echo.
    echo Install the .NET 8 SDK for Windows from:
    echo https://dotnet.microsoft.com/download/dotnet/8.0
    echo Then reopen this file.
    echo.
    pause
    exit /b 1
)

echo Select an action:
echo.
echo   [1] Build application (Debug)
echo   [2] Build application (Release)
echo   [3] Publish standalone Windows x64 folder
echo   [4] Run application
echo   [5] Clean build files
echo   [0] Exit
echo.
set /p choice="Your choice: "

if "%choice%"=="1" goto debug
if "%choice%"=="2" goto release
if "%choice%"=="3" goto publish
if "%choice%"=="4" goto run
if "%choice%"=="5" goto clean
if "%choice%"=="0" exit /b 0

echo.
echo Invalid choice.
pause
exit /b 1

:debug
echo.
echo Restoring NuGet packages...
dotnet restore "NEON-WALLPAPER.csproj"
if errorlevel 1 goto failed
echo.
echo Building Debug...
dotnet build "NEON-WALLPAPER.csproj" -c Debug --no-restore
if errorlevel 1 goto failed
echo.
echo [SUCCESS] Debug build completed.
echo Output: bin\Debug\net8.0-windows\
goto done

:release
echo.
echo Restoring NuGet packages...
dotnet restore "NEON-WALLPAPER.csproj"
if errorlevel 1 goto failed
echo.
echo Building Release...
dotnet build "NEON-WALLPAPER.csproj" -c Release --no-restore
if errorlevel 1 goto failed
echo.
echo [SUCCESS] Release build completed.
echo Output: bin\Release\net8.0-windows\
goto done

:publish
echo.
echo Publishing self-contained Windows x64 application...
dotnet publish "NEON-WALLPAPER.csproj" -c Release -r win-x64 --self-contained true
if errorlevel 1 goto failed
echo.
echo [SUCCESS] Publish completed.
echo Output: bin\Release\net8.0-windows\win-x64\publish\
echo You can copy that publish folder to another Windows x64 PC.
echo The .NET runtime is included; Windows system components are not.
goto done

:run
echo.
echo Starting application...
dotnet run --project "NEON-WALLPAPER.csproj"
if errorlevel 1 goto failed
goto done

:clean
echo.
echo Removing bin and obj folders...
if exist "bin" rmdir /s /q "bin"
if exist "obj" rmdir /s /q "obj"
echo [SUCCESS] Build folders removed.
goto done

:failed
echo.
echo [ERROR] The operation failed.
echo Read the error messages above. Check that the .NET 8 SDK is installed
echo and that NuGet package restore can access the internet.
set "RESULT=1"
goto finish

:done
set "RESULT=0"
:finish
echo.
pause
exit /b %RESULT%
