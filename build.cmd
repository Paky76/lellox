@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Compilatore C# non trovato: %CSC%
    exit /b 1
)

set "SRC=%~dp0"
set "OUT=%~dp0bin"
set "REFS=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.ServiceProcess.dll /r:Microsoft.VisualBasic.dll /r:System.Management.dll"

if not exist "%OUT%" mkdir "%OUT%"

echo Compilazione GUI...
"%CSC%" /nologo /target:winexe /optimize+ /main:Lellox.MainForm /out:"%OUT%\UninstallerLellox.exe" %REFS% ^
  "%SRC%AssemblyInfo.cs" "%SRC%Models.cs" "%SRC%Theme.cs" "%SRC%FileTools.cs" "%SRC%RegistryTools.cs" "%SRC%SystemTools.cs" ^
  "%SRC%LeftoverScanner.cs" "%SRC%AppState.cs" "%SRC%MainForm.cs" "%SRC%PagesPrograms.cs" "%SRC%PagesSystem.cs" "%SRC%PagesTools.cs" ^
  "%SRC%LeftoverForm.cs" "%SRC%LeftoversPage.cs" "%SRC%PagesDocs.cs" "%SRC%Cli.cs"
if errorlevel 1 exit /b 1

echo Compilazione CLI...
"%CSC%" /nologo /target:exe /optimize+ /main:Lellox.CliProgram /out:"%OUT%\UninstallerLellox.Cli.exe" %REFS% ^
  "%SRC%AssemblyInfo.cs" "%SRC%Models.cs" "%SRC%Theme.cs" "%SRC%FileTools.cs" "%SRC%RegistryTools.cs" "%SRC%SystemTools.cs" ^
  "%SRC%LeftoverScanner.cs" "%SRC%AppState.cs" "%SRC%Cli.cs"
if errorlevel 1 exit /b 1

echo.
echo Build completato in "%OUT%"
endlocal
