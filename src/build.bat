@echo off
rem Builds the patcher with the C# compiler included in Windows.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /win32manifest:app.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:CnC-Ultrawide-Patcher.exe Patcher.cs
pause
