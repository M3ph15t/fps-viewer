# FPS Viewer

English | [Deutsch](README.de.md)

Shows the frames per second of the foreground application as a small overlay in a corner of the screen.
The finished program is a single `FpsViewer.exe`. It needs admin rights (to measure real FPS from Windows events)
and sits in the notification area next to the clock after it starts.

**Language:** German if the Windows display language is German, otherwise English. You can change it in the settings
under "Sprache / Language".

## Where this source code comes from

The original project folder was lost. On December 5, 2026, the source code was therefore decompiled with ILSpy from the
author's own `FpsViewer.exe` (as of November 23, 2026). Measurement, overlay and settings file were kept unchanged; some
variable names in these files come from the decompiler (`num`, `text2` …). Comments and most identifiers are German.

New since December 5, 2026 (version 1.1.0):

- **Settings window** in the same style as UAC-Frei (light/dark, following the Windows setting for apps): color
  selection with color dots, sliders, switches, position selection with four corners, excluded processes as a list
  with an "x" to remove them.
- **"Cancel" resets the overlay.** Before, the preview stayed until the next start.
- **Tray menu** in the same style, with check marks instead of changing texts.
- The settings can no longer be opened twice; a second click brings the window to the front.

Since December 6, 2026 (speed of the settings window):

- **Software rendering** (`Design.LadeFenster` sets `RenderOptions.ProcessRenderMode = SoftwareOnly`). With the graphics
  card, WPF compiles shaders when the window is shown and closed. The shader compiler opens the EXE each time, and
  with the 68 MB single-file EXE, each opening takes about two seconds. This made the window hang for 15 to 45 seconds
  on closing, and during that time another click on "Settings…" only brought the invisible old window to the front.
  Don't switch back to the graphics card.
- **Warm-up:** 1.5 seconds after the program starts, the window is built once invisibly (`SettingsWindow.Vorwaermen`, on
  the main thread; on a separate thread it has no effect). Otherwise the first opening takes two to four seconds. This
  costs about 40 MB of memory, and the overlay and tray menu pause briefly once.

Since December 6, 2026 (games only):

- **"Show only in games"** (previously "only for GPU apps"): the overlay only appears if the foreground program puts a
  sustained 3D load on the graphics card. This is measured once per second with the Windows performance counters
  "GPU Engine" (the same values as in Task Manager), only for the process of the foreground window. Before, it was
  enough for a program to output frames or to have loaded a graphics library, which is true for almost every program.
- **Rule** (`GpuAppProbe.cs`): a program counts as a game from 10% 3D load in two consecutive measurements
  (`SCHWELLE_AN`). It remains one as long as it causes at least 2% load or the last such measurement is no more than
  30 seconds old (`SCHWELLE_HALTEN`, `HALTEN_MS`), so the overlay doesn't disappear in menus and loading screens. After
  Alt+Tab back into the game, it is there again immediately.
- **Consequences:** After a game starts, it takes two to three seconds for the overlay to appear. Browsers are left out
  because they render their graphics in a separate process without a window. A very light game below 10% load is not
  detected; in that case, lower `SCHWELLE_AN`. If the performance counters can't be read, the overlay doesn't appear at
  all with this option. The list of excluded processes still applies.

Since December 27, 2026 (version 1.2.0):

- **English user interface**, selectable in the settings. Color names in the settings file remain German, and existing
  files keep working unchanged.

## Files

| File | Purpose |
|---|---|
| `Program.cs`, `TrayApp.cs` | start, notification area icon, menu, timer for the overlay |
| `OverlayForm.cs` | the overlay itself (transparent window) |
| `FpsTracker.cs`, `GpuAppProbe.cs` | FPS measurement and detection of a game in the foreground (3D load of the graphics card) |
| `FpsSettings.cs`, `StandardColors.cs`, `OverlayCorner.cs` | settings (`%AppData%\FpsViewer\settings.json`) and color list |
| `SettingsWindow.cs` | settings window (WPF) |
| `Sprachen.cs`, `Englisch.cs` | language switching and the English texts |
| `Design.cs`, `MenueDesign.cs` | colors and styles for windows and tray menu |
| `bauen.cmd` | builds `ausgabe\FpsViewer.exe` as a single file with the .NET runtime included |

## Build and install

1. Run `bauen.cmd` (requires the .NET SDK 8).
2. Exit FPS Viewer from the tray menu.
3. Copy `ausgabe\FpsViewer.exe` to where you want it.

**Defender:** If the ASR rule "Block executable files from running unless they meet a prevalence, age, or trusted list
criterion" is active, every freshly built EXE fails to start with "Access is denied" until you select "Allow" in the
Windows notification or add an ASR exclusion (for example with the tool Defender-Regeln).

## Testing

| Switch | Purpose |
|---|---|
| `--sprache auto\|de\|en` | language for this start, overrides the setting |
| `--daten <folder>` | separate settings folder, use it with all tests |
| `--bild <PNG>` | saves a picture of the settings window |
| `--sprachtest <source folder> <file>` | finds texts in the source code without an English translation |

## License

MIT, see [LICENSE](LICENSE). Uses [Microsoft.Diagnostics.Tracing.TraceEvent](https://www.nuget.org/packages/Microsoft.Diagnostics.Tracing.TraceEvent) (MIT).
