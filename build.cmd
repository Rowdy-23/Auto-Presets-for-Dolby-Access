@echo off
rem Copyright (C) 2026 Volodymyr Kikena
rem SPDX-License-Identifier: GPL-3.0-only
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" (
    echo Requires .NET Framework 4.x on 64-bit Windows.
    exit /b 1
)
if not exist dist mkdir dist
"%FX%\csc.exe" /nologo /target:winexe /r:System.Runtime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:"%FX%\System.Runtime.WindowsRuntime.dll" /r:"%WINDIR%\System32\WinMetadata\Windows.Media.winmd" /r:"%WINDIR%\System32\WinMetadata\Windows.Foundation.winmd" /optimize+ /codepage:65001 /resource:src\App.ico,Logo.ico /win32icon:src\App.ico /out:dist\AtmosAutoSwitch.exe /r:"%FX%\WPF\WindowsBase.dll" /r:"%FX%\WPF\UIAutomationClient.dll" /r:"%FX%\WPF\UIAutomationTypes.dll" /r:System.Windows.Forms.dll,System.Drawing.dll,System.Core.dll,System.Xml.dll,System.Web.Extensions.dll,System.IO.Compression.dll /resource:src\games.json,games.json src\GameGuide.cs src\SteamLibrary.cs src\Fx.cs src\Background.cs src\Updates.cs src\Tray.cs src\Spatial.cs src\Titles.cs src\Theme.cs src\Language.cs src\Access.cs src\Pilot.cs src\AssemblyInfo.cs
if errorlevel 1 exit /b 1
copy /y LICENSE dist\LICENSE >nul || exit /b 1
copy /y NOTICE.txt dist\NOTICE.txt >nul || exit /b 1
echo Built dist\AtmosAutoSwitch.exe
