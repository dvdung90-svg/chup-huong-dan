@echo off
rem Bien dich lai ChupHuongDan.exe bang trinh bien dich co san trong Windows
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /utf8output /optimize+ /target:winexe /platform:anycpu /out:ChupHuongDan.exe /win32manifest:src\app.manifest /win32icon:src\app.ico src\*.cs
if errorlevel 1 (echo Bien dich that bai. & exit /b 1)
echo Da tao ChupHuongDan.exe
