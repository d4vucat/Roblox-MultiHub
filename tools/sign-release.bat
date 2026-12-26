@echo off
rem Builds the exe from YOUR checkout, signs it with your key and puts it on the release for this VERSION.
rem What gets signed is what you built yourself, never a file downloaded from GitHub.
setlocal
cd /d "%~dp0.."
set /p VER=<VERSION
call "%~dp0compile-signtool.bat" || goto :fail
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /debug- /out:dist\RobloxMultiHub.exe /win32icon:app.ico /win32manifest:app.manifest ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  /r:System.Net.Http.dll /r:System.Security.dll /r:System.Management.dll /warn:1 /nowarn:0168,0219,0414,0649,0169,0067 /recurse:src\*.cs || goto :fail
"%TEMP%\MultiHubSignTool.exe" sign "%USERPROFILE%\.roblox-multihub\update-signing.key" "dist\RobloxMultiHub.exe" || goto :fail
where gh >nul 2>nul
if errorlevel 1 (
  echo.
  echo Upload these three files from the dist folder to the v%VER% release, replacing the ones there:
  echo   RobloxMultiHub.exe   RobloxMultiHub.exe.sha256   RobloxMultiHub.exe.sig
) else (
  gh release upload v%VER% dist\RobloxMultiHub.exe dist\RobloxMultiHub.exe.sha256 dist\RobloxMultiHub.exe.sig --clobber || goto :fail
  echo Uploaded to v%VER%.
)
pause
exit /b 0
:fail
echo Signing did not finish.
pause
exit /b 1
