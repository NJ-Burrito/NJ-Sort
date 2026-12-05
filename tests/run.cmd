@echo off
setlocal
cd /d "%~dp0.."
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "OUT=%TEMP%\NJ-Sort-test-build-%RANDOM%-%RANDOM%"
mkdir "%OUT%" || exit /b 1
set "NJSORT_HOME=%OUT%\data"
"%FW%\csc.exe" /nologo /target:exe /main:SortTests ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.VisualBasic.dll /r:System.Xaml.dll ^
  /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" ^
  /out:"%OUT%\SortTests.exe" /recurse:src\*.cs tests\SortTests.cs
if errorlevel 1 (set "RESULT=1") else (
  "%OUT%\SortTests.exe"
  if errorlevel 1 (set "RESULT=1") else (set "RESULT=0")
)
del "%OUT%\SortTests.exe" 2>nul
if exist "%NJSORT_HOME%" rmdir /s /q "%NJSORT_HOME%"
rmdir "%OUT%"
exit /b %RESULT%
