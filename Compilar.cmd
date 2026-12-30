@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 2
if not exist dist mkdir dist
set "DATA=/resource:assets\Limits.bin,Limits /resource:assets\Strategy.csv,Strategy /resource:assets\Livre.bin,Livre /resource:assets\Fases.bin,Fases /resource:assets\Efeitos.bin,Efeitos"
"%CSC%" /nologo /target:winexe /optimize+ %DATA% /win32icon:assets\ViraFlecha.ico /out:dist\ViraFlecha.exe src\*.cs
if errorlevel 1 exit /b 1
if /I not "%~1"=="test" exit /b 0
"%CSC%" /nologo /optimize+ /main:CampaignTest %DATA% /out:dist\CampaignTest.exe src\*.cs tests\CampaignTest.cs
if errorlevel 1 exit /b 1
dist\CampaignTest.exe
if errorlevel 1 exit /b 1
"%CSC%" /nologo /optimize+ /main:ProgressTest %DATA% /out:dist\ProgressTest.exe src\*.cs tests\ProgressTest.cs
if errorlevel 1 exit /b 1
dist\ProgressTest.exe
exit /b %errorlevel%
