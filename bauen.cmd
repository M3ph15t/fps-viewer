@echo off
rem Baut den FPS Viewer als eine einzige EXE (mit eingebauter .NET-Laufzeit) nach ausgabe\FpsViewer.exe.
rem Braucht das .NET SDK 8. Eine installierte EXE wird hier NICHT ersetzt - das geschieht von Hand:
rem FPS Viewer beenden, dann ausgabe\FpsViewer.exe an ihren Ort kopieren.
rem Builds FPS Viewer as a single EXE (.NET runtime included) into ausgabe\FpsViewer.exe. Requires .NET SDK 8.
set FEHLT=Build failed.
set FERTIG=Done:
for /f %%L in ('powershell -NoProfile -Command "(Get-UICulture).TwoLetterISOLanguageName"') do if "%%L"=="de" (
    set FEHLT=Bauen fehlgeschlagen.
    set FERTIG=Fertig:
)
cd /d "%~dp0"
dotnet publish FpsViewer.csproj -c Release -p:Einzeldatei=true -o ausgabe --nologo
if errorlevel 1 (
    echo.
    echo %FEHLT%
    exit /b 1
)
echo.
echo %FERTIG% %~dp0ausgabe\FpsViewer.exe
