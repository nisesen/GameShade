@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Could not find the 64-bit .NET Framework C# compiler.
    exit /b 1
)
if not exist "dist\" mkdir "dist" || exit /b 1
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /warnaserror+ ^
    /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
    /win32manifest:src\GameShade.manifest /win32icon:src\GameShade.ico ^
    /out:dist\GameShade.exe src\Desktop.cs src\GameRules.cs src\GameShade.cs
if errorlevel 1 exit /b 1
echo Built dist\GameShade.exe
