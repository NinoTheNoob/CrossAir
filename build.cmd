@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:crossAir.ico /out:crossAir.exe crossAir.cs Theme.cs Advanced.cs Profiles.cs Design.cs Catalog.cs Shell.cs
