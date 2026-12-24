@echo off
rem Builds and runs the tests. They use a made-up GTA folder in the temp folder and never look at the real one.
setlocal & cd /d "%~dp0.."
set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist bin mkdir bin
"%CSC%" /nologo /utf8output /warn:4 /warnaserror+ /out:bin\Tests.exe /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll src\Ports.cs src\Shared.cs src\Manager.cs src\Finder.cs src\Updates.cs src\About.cs test\Tests.cs || exit /b 1
bin\Tests.exe %*
