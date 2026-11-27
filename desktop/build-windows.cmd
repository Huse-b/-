@echo off
setlocal EnableExtensions DisableDelayedExpansion
rem Build with the Windows .NET Framework compiler. No NuGet or SDK is needed.
for %%I in ("%~dp0..") do set "PROJECT_ROOT=%%~fI"
set "SOURCE_DIR=%~dp0"
set "OUTPUT_DIR=%PROJECT_ROOT%\dist\WhaleGirl"
set "CSC="
if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not defined CSC (
    echo ERROR: The .NET Framework 4.x C# compiler was not found.
    echo Enable or repair .NET Framework 4.x, then run this script again.
    exit /b 1
)
if not exist "%SOURCE_DIR%deepseek-chan.ico" (
    echo ERROR: desktop\deepseek-chan.ico is missing.
    exit /b 1
)
for %%S in (deepseek-chan whale-girl) do (
    if not exist "%PROJECT_ROOT%\skins\%%S\skin.json" (
        echo ERROR: skins\%%S\skin.json is missing.
        exit /b 1
    )
)
if not exist "%OUTPUT_DIR%" mkdir "%OUTPUT_DIR%"
if errorlevel 1 (
    echo ERROR: Cannot create the output directory.
    exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /utf8output /codepage:65001 ^
    /out:"%OUTPUT_DIR%\WhaleGirl.exe" ^
    /win32icon:"%SOURCE_DIR%deepseek-chan.ico" /win32manifest:"%SOURCE_DIR%app.manifest" ^
    /reference:System.dll /reference:System.Core.dll ^
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll ^
    "%SOURCE_DIR%NativeMethods.cs" "%SOURCE_DIR%Settings.cs" "%SOURCE_DIR%Skin.cs" ^
    "%SOURCE_DIR%KeyboardHook.cs" "%SOURCE_DIR%LayeredSurface.cs" ^
    "%SOURCE_DIR%PetForm.cs" "%SOURCE_DIR%PetAnimation.cs" "%SOURCE_DIR%TrayMenu.cs" ^
    "%SOURCE_DIR%SoundFeedback.cs" "%SOURCE_DIR%Program.cs"
if errorlevel 1 (
    echo ERROR: Compilation failed.
    exit /b 1
)
for /d %%S in ("%PROJECT_ROOT%\skins\*") do (
    xcopy "%%~fS\*" "%OUTPUT_DIR%\skins\%%~nxS\" /E /I /Y /Q >nul
    if errorlevel 1 (
        echo ERROR: Could not copy %%~nxS skin assets.
        exit /b 1
    )
)
echo Built: "%OUTPUT_DIR%\WhaleGirl.exe"
echo Keep the skins folder beside the EXE. No administrator rights are needed.
exit /b 0
