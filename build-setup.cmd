@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:crossAir.ico /out:crossAir-v1.00-Setup.exe /resource:crossAir.exe,crossAir.exe /resource:MintPulse.gif,MintPulse.gif /resource:README.txt,README.txt Setup.cs
