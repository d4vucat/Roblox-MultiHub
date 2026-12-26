@echo off
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /target:exe /main:RobloxMultiHub.Tools.SignTool /out:"%TEMP%\MultiHubSignTool.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  /r:System.Net.Http.dll /r:System.Security.dll /r:System.Management.dll /warn:0 /recurse:src\*.cs tools\SignTool.cs
