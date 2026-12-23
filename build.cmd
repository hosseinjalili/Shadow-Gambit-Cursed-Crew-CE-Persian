@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "bin" mkdir "bin"
>bin\resources.rsp echo /resource:data\manifest.txt,manifest.txt
for %%F in (data\*.delta) do >>bin\resources.rsp echo /resource:%%F,%%~nxF
"%CSC%" /nologo /target:winexe /codepage:65001 /optimize+ /platform:anycpu /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /out:bin\ShadowGambit-FA.exe @bin\resources.rsp Patch.cs Installer.cs
exit /b %errorlevel%
