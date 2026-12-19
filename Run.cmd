@echo off
setlocal
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%compiler%" (
    echo Microsoft .NET Framework 4.x compiler was not found.
    exit /b 1
)
if not exist "%~dp0_local" mkdir "%~dp0_local"
"%compiler%" /nologo /target:exe /optimize+ /codepage:65001 /r:System.Web.Extensions.dll /r:System.Xml.Linq.dll /out:"%~dp0_local\RuPatch.exe" "%~dp0src\Patch.cs" "%~dp0src\Tables.cs" "%~dp0src\Font.cs"
if errorlevel 1 exit /b 1
"%~dp0_local\RuPatch.exe" %*
exit /b %errorlevel%
