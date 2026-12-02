@echo off
setlocal EnableExtensions DisableDelayedExpansion
title DCS Chat Assistant - Build Installer
echo ==================================================
echo DCS Chat Assistant - Build Installer
echo ==================================================
set "STAGE=Open installer directory"
cd /d "%~dp0" || goto fail
set "PROJECT=..\DcsChatAssistant\DcsChatAssistant.csproj"
set "STAGE=Check project files"
if not exist "%PROJECT%" goto fail
if not exist "DCSChatAssistant.iss" goto fail
echo [1/5] Checking .NET SDK...
set "STAGE=Locate dotnet.exe (install the .NET 10 SDK if missing)"
where dotnet || goto fail
set "STAGE=Check .NET SDK version"
dotnet --version || goto fail
echo [2/5] Locating Inno Setup compiler...
set "STAGE=Locate ISCC.exe (install Inno Setup 7 or 6.4+ or set ISCC to its full path)"
if defined ISCC goto checkiscc
set "ISCC=%ProgramFiles%\Inno Setup 7\ISCC.exe"
if exist "%ISCC%" goto checkiscc
set "ISCC=%ProgramFiles(x86)%\Inno Setup 7\ISCC.exe"
if exist "%ISCC%" goto checkiscc
set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 7\ISCC.exe"
if exist "%ISCC%" goto checkiscc
set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if exist "%ISCC%" goto checkiscc
set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if exist "%ISCC%" goto checkiscc
set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if exist "%ISCC%" goto checkiscc
for /f "delims=" %%I in ('where ISCC.exe 2^>nul') do if exist "%%I" set "ISCC=%%I"
:checkiscc
if not exist "%ISCC%" goto fail
echo Compiler: "%ISCC%"
echo [3/5] Publishing Release / win-x64 / framework-dependent...
set "STAGE=Remove previous Publish directory"
if exist "Publish" rmdir /s /q "Publish"
if exist "Publish" goto fail
set "STAGE=dotnet publish (see errors above)"
dotnet publish "%PROJECT%" -c Release -r win-x64 --self-contained false -o "%CD%\Publish" -p:PublishSingleFile=false
if errorlevel 1 goto fail
echo [4/5] Checking published files...
set "STAGE=Missing Publish\DcsChatAssistant.exe"
if not exist "Publish\DcsChatAssistant.exe" goto fail
set "STAGE=Missing Publish\OpenAIModels.txt"
if not exist "Publish\OpenAIModels.txt" goto fail
set "STAGE=Missing Publish\TranslationLanguages.txt"
if not exist "Publish\TranslationLanguages.txt" goto fail
if not exist "Publish\Manuals\*.pdf" echo WARNING: No manual PDFs are included.
echo [5/5] Compiling installer...
set "STAGE=Inno Setup compilation (see errors above)"
"%ISCC%" "DCSChatAssistant.iss"
if errorlevel 1 goto fail
echo.
echo SUCCESS: Installer created in "%CD%\Output".
pause
exit /b 0
:fail
echo.
echo ERROR: %STAGE%
echo Installer build failed.
pause
exit /b 1
