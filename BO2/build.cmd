@echo off
rem Builds "build\BO2 RNG Tool.exe" with the C# compiler that is part of Windows. Nothing to install.
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework 4 compiler wasn't found in %WINDIR%\Microsoft.NET.
  exit /b 1
)
if not exist build mkdir build
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /debug- /warn:4 /win32manifest:app.manifest ^
  /reference:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll ^
  "/out:build\BO2 RNG Tool.exe" Program.cs AssemblyInfo.cs Rolls\*.cs Maps\*.cs Search\*.cs Timer\*.cs Window\*.cs
if errorlevel 1 (
  echo The build failed.
  exit /b 1
)
echo Done: "%~dp0build\BO2 RNG Tool.exe"
