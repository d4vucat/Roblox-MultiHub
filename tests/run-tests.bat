@echo off
rem Builds the app as a library plus the tests, and runs them. Needs nothing but Windows (.NET Framework 4 compiler).
setlocal
cd /d "%~dp0\.."
set CSC=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%windir%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Could not find the .NET Framework 4 compiler. Run Windows Update, it is part of Windows.
  exit /b 1
)
set REFS=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:System.Security.dll /r:System.Management.dll
if not exist tests\bin mkdir tests\bin
echo Compiling the app as a library...
"%CSC%" /nologo /target:library /out:tests\bin\RobloxMultiHubApp.dll /nowarn:0168,0219,0414,0649,0169,0067 %REFS% /recurse:src\*.cs
if errorlevel 1 ( echo BUILD FAILED & exit /b 1 )
echo Compiling the tests...
"%CSC%" /nologo /target:exe /out:tests\bin\RunTests.exe /r:tests\bin\RobloxMultiHubApp.dll %REFS% tests\*.cs
if errorlevel 1 ( echo BUILD FAILED & exit /b 1 )
echo Running the tests...
tests\bin\RunTests.exe
exit /b %ERRORLEVEL%
