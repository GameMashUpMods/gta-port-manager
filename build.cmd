@echo off
rem Builds PortManager.exe with the C# compiler that is part of Windows. Nothing needs to be installed or downloaded.
setlocal & cd /d "%~dp0"
set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set REF=/r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /lib:%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll
if not exist bin mkdir bin
"%CSC%" /nologo /utf8output /optimize+ /warn:4 /warnaserror+ /target:winexe /platform:anycpu /win32manifest:src\app.manifest /out:bin\PortManager.exe %REF% src\*.cs || exit /b 1
copy /y ports.json bin\ >nul && xcopy /y /d /i /q /s media bin\media >nul || exit /b 1
echo built bin\PortManager.exe
