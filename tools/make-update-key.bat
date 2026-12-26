@echo off
rem One-time setup for signed updates. Creates your private key outside the repository and puts the
rem public half into src\UpdateKey.cs. Run it on your own PC, then commit src\UpdateKey.cs.
setlocal
cd /d "%~dp0.."
call "%~dp0compile-signtool.bat" || goto :fail
"%TEMP%\MultiHubSignTool.exe" keygen "%USERPROFILE%\.roblox-multihub\update-signing.key" "src\UpdateKey.cs" || goto :fail
pause
exit /b 0
:fail
echo Key setup did not finish.
pause
exit /b 1
