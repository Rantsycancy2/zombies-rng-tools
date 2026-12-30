@echo off
rem Builds "BO4 Dead of the Night Tool.exe" into the build folder, with the C# compiler that comes with Windows 10 and 11.
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework 4 compiler was not found.
  exit /b 1
)
if not exist "%~dp0build" mkdir "%~dp0build"
"%CSC%" /nologo /target:winexe /optimize+ "/out:%~dp0build\BO4 Dead of the Night Tool.exe" "/resource:%~dp0rolls.txt,rolls.txt" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "%~dp0Tool.cs" "%~dp0Program.cs"
if errorlevel 1 exit /b 1
echo Built "%~dp0build\BO4 Dead of the Night Tool.exe"
