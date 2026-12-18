# FPS Viewer

Zeigt die Bilder pro Sekunde der Anwendung im Vordergrund als kleines Overlay in einer Bildschirmecke.
Die fertige Anwendung ist eine einzelne `FpsViewer.exe`; sie braucht Adminrechte (für die echte FPS-Messung
über Windows-Ereignisse) und sitzt nach dem Start im Infobereich neben der Uhr.

## Woher dieser Quelltext stammt

Der ursprüngliche Projektordner war verloren gegangen. Am 05.12.2026 wurde der Quelltext deshalb aus
der eigenen `FpsViewer.exe` (Stand 23.11.2026) mit ILSpy zurückübersetzt. Messung, Overlay und
Einstellungsdatei sind unverändert übernommen; Variablennamen in diesen Dateien stammen teils vom
Decompiler (`num`, `text2` …).

Neu seit dem 05.12.2026 (Version 1.1.0):

- **Einstellungsfenster** im selben Stil wie UAC-Frei (hell/dunkel nach der Windows-Einstellung für
  Apps): Farbauswahl mit Farbpunkten, Schieberegler, Schalter, Positionswahl über die vier Ecken,
  ausgeschlossene Prozesse als Liste mit „x“ zum Entfernen.
- **„Abbrechen“ stellt das Overlay zurück.** Vorher blieb die Vorschau bis zum nächsten Start stehen.
- **Tray-Menü** im selben Stil, mit Haken statt wechselnder Texte: „Overlay anzeigen“ und
  „Nur bei GPU-Apps anzeigen“.
- Die Einstellungen lassen sich nicht mehr doppelt öffnen; ein zweiter Klick holt das Fenster nach vorn.

Seit dem 06.12.2026 (Tempo des Einstellungsfensters):

- **Software-Darstellung** (`Design.LadeFenster` setzt `RenderOptions.ProcessRenderMode = SoftwareOnly`).
  Mit Grafikkarte übersetzt WPF beim Zeigen und Schließen Shader; der Shader-Compiler öffnet dabei jedes
  Mal die EXE, und bei der 68 MB großen Einzeldatei-EXE dauert jedes Öffnen rund zwei Sekunden. Das
  Fenster hing dadurch beim Schließen 15 bis 45 Sekunden, und ein neuer Klick auf „Einstellungen…“ holte
  so lange nur das unsichtbare alte Fenster nach vorn. Nicht wieder auf Grafikkarte umstellen.
- **Vorwärmen:** 1,5 Sekunden nach dem Programmstart wird das Fenster einmal unsichtbar aufgebaut
  (`SettingsWindow.Vorwaermen`, im Hauptfaden – in einem eigenen Faden bringt es nichts). Sonst dauert
  das erste Öffnen zwei bis vier Sekunden. Kostet etwa 40 MB Arbeitsspeicher; Overlay und Tray-Menü
  stehen dabei einmalig kurz.

Seit dem 06.12.2026 (nur noch Spiele):

- **„Nur bei Spielen anzeigen“** (vorher „Nur bei GPU-Apps anzeigen“): Das Overlay erscheint nur, wenn das
  Programm im Vordergrund die Grafikkarte anhaltend mit 3D-Arbeit belastet. Gemessen wird einmal je
  Sekunde über die Windows-Leistungszähler „GPU Engine“ (dieselben Werte wie im Task-Manager), nur für
  den Prozess des Vordergrundfensters. Vorher reichte es, dass ein Programm Bilder ausgab oder eine
  Grafik-Bibliothek geladen hatte – das trifft auf fast jedes Programm zu.
- **Regel** (`GpuAppProbe.cs`): ab 10 % 3D-Last in zwei Messungen hintereinander gilt das Programm als
  Spiel (`SCHWELLE_AN`). Es bleibt eines, solange es mindestens 2 % Last macht oder die letzte solche
  Messung höchstens 30 Sekunden her ist (`SCHWELLE_HALTEN`, `HALTEN_MS`) – so verschwindet das Overlay
  nicht in Menüs und Ladebildschirmen. Nach Alt+Tab zurück ins Spiel ist es sofort wieder da.
- **Folgen:** Nach dem Spielstart dauert es zwei bis drei Sekunden, bis das Overlay erscheint. Browser
  fallen heraus, weil sie ihre Grafik in einem eigenen Prozess ohne Fenster rechnen. Ein sehr
  genügsames Spiel unter 10 % Last wird nicht erkannt – dann `SCHWELLE_AN` senken. Sind die
  Leistungszähler nicht lesbar, erscheint das Overlay mit diesem Schalter gar nicht. Die Liste der
  ausgeschlossenen Prozesse gilt weiter.

## Dateien

| Datei | Zweck |
|---|---|
| `Program.cs`, `TrayApp.cs` | Start, Symbol im Infobereich, Menü, Zeitgeber für das Overlay |
| `OverlayForm.cs` | das Overlay selbst (durchsichtiges Fenster) |
| `FpsTracker.cs`, `GpuAppProbe.cs` | FPS-Messung und Erkennung, ob vorn ein Spiel läuft (3D-Last der Grafikkarte) |
| `FpsSettings.cs`, `StandardColors.cs`, `OverlayCorner.cs` | Einstellungen (`%AppData%\FpsViewer\settings.json`) und Farbliste |
| `SettingsWindow.cs` | Einstellungsfenster (WPF) |
| `Design.cs`, `MenueDesign.cs` | Farben und Stile für Fenster und Tray-Menü |
| `bauen.cmd` | baut `ausgabe\FpsViewer.exe` als eine einzige Datei mit eingebauter .NET-Laufzeit |

## Bauen und einsetzen

1. `bauen.cmd` ausführen (braucht das .NET SDK 8).
2. FPS Viewer über das Tray-Menü beenden.
3. `ausgabe\FpsViewer.exe` an den gewünschten Ort kopieren.

**Defender:** Ist die ASR-Regel „Ausführbare Dateien blockieren, außer sie sind
verbreitet, alt genug oder vertrauenswürdig“ aktiv, scheitert der Start jeder frisch gebauten EXE mit
„Zugriff verweigert“, bis man in der Windows-Benachrichtigung „Zulassen“ wählt oder eine ASR-Ausnahme
einträgt (z. B. mit dem Werkzeug Defender-Regeln).

## Lizenz

MIT, siehe [LICENSE](LICENSE). Verwendet [Microsoft.Diagnostics.Tracing.TraceEvent](https://www.nuget.org/packages/Microsoft.Diagnostics.Tracing.TraceEvent) (MIT).
