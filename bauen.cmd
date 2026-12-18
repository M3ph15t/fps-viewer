@echo off
rem Baut den FPS Viewer als eine einzige EXE (mit eingebauter .NET-Laufzeit) nach ausgabe\FpsViewer.exe.
rem Braucht das .NET SDK 8. Eine installierte EXE wird hier NICHT ersetzt - das geschieht von Hand:
rem FPS Viewer beenden, dann ausgabe\FpsViewer.exe an ihren Ort kopieren.
cd /d "%~dp0"
dotnet publish FpsViewer.csproj -c Release -p:Einzeldatei=true -o ausgabe --nologo
if errorlevel 1 (
    echo.
    echo Bauen fehlgeschlagen.
    exit /b 1
)
echo.
echo Fertig: %~dp0ausgabe\FpsViewer.exe
