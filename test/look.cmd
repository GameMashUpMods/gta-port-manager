@echo off
rem Builds and runs the test of the window. It stays beside the screen. look.cmd (copy of bin\demo) (folder for the pictures)
setlocal & cd /d "%~dp0.."
set NET=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319
"%NET%\csc.exe" /nologo /utf8output /warn:4 /warnaserror+ /main:LookTest /win32manifest:src\app.manifest /out:bin\Look.exe /lib:%NET%\WPF /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll src\*.cs test\Look.cs || exit /b 1
if not "%~1"=="" bin\Look.exe %*
