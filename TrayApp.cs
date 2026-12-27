using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FpsViewer;

public sealed class TrayApp : ApplicationContext
{
	private struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	private const int TICK_MS = 100;

	private const int FADE_STEP = 51;

	private Screen? _currentScreen;

	private readonly NotifyIcon _tray;

	private ToolStripMenuItem _toggleItem = null!;

	private ToolStripMenuItem _autoItem = null!;

	private readonly FpsTracker _tracker = new FpsTracker();

	private readonly GpuAppProbe _probe;

	private readonly Timer _timer;

	private readonly OverlayForm _overlay;

	private readonly FpsSettings _settings = FpsSettings.Load();

	private bool _overlayVisible = true;

	private bool _settingsOpen;

	private SettingsWindow? _settingsWindow;

	private int _fade;

	private bool _shown;

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(nint hWnd, out RECT lpRect);

	public TrayApp()
	{
		_probe = new GpuAppProbe(_settings);
		_overlay = new OverlayForm();
		_overlay.ApplySettings(_settings.FpsColor, _settings.BgColor, _settings.ShowBackground ? _settings.BgTransparency : 100, _settings.TextTransparency, _settings.FontSize);
		_overlay.SetCorner(_settings.Corner);
		_tray = new NotifyIcon
		{
			Icon = LoadIcon(),
			Text = SymbolText(),
			Visible = true,
			ContextMenuStrip = BaueMenue()
		};
		_tray.DoubleClick += delegate
		{
			ToggleOverlay();
		};
		_overlay.SetFade(0);
		_timer = new Timer
		{
			Interval = 100
		};
		_timer.Tick += delegate
		{
			_tracker.Update();
			StepFade(_overlayVisible && WantOverlay());
			if (_fade > 0 && !_shown)
			{
				_shown = true;
				_overlay.Reposition();
				_overlay.Show();
				_overlay.BringToFront();
			}
			else if (_fade == 0 && _shown)
			{
				_shown = false;
				_overlay.Hide();
			}
			if (_shown)
			{
				UpdateOverlayPosition();
				_overlay.SetFps(_tracker.Fps);
			}
		};
		_timer.Start();
		// Das Einstellungsfenster kurz nach dem Start einmal vorbereiten, sonst braucht das erste Öffnen
		// mehrere Sekunden. Läuft im Hauptfaden (siehe SettingsWindow.Vorwaermen); Overlay und Tray-Menü
		// stehen dabei einmalig zwei bis vier Sekunden.
		Timer vorwaermen = new Timer
		{
			Interval = 1500
		};
		vorwaermen.Tick += delegate
		{
			vorwaermen.Stop();
			vorwaermen.Dispose();
			if (_settingsWindow == null)
			{
				SettingsWindow.Vorwaermen(_overlay);
			}
		};
		vorwaermen.Start();
	}

	private string SymbolText()
	{
		return _tracker.UsesEtw ? T("FPS Viewer (App-FPS)") : T("FPS Viewer (ohne Adminrechte: nur Bildänderungen)");
	}

	private ContextMenuStrip BaueMenue()
	{
		// Haken statt wechselnder Beschriftung: gesetzt = an
		_toggleItem = new ToolStripMenuItem(T("Overlay anzeigen"), null, delegate
		{
			ToggleOverlay();
		})
		{
			Checked = _overlayVisible
		};
		_autoItem = new ToolStripMenuItem(T("Nur bei Spielen anzeigen"), null, delegate
		{
			ToggleAutoDetect();
		})
		{
			Checked = _settings.AutoDetect
		};
		ToolStripMenuItem value = new ToolStripMenuItem(T("Einstellungen…"), null, delegate
		{
			OpenSettings();
		});
		ToolStripMenuItem value2 = new ToolStripMenuItem(T("Beenden"), null, delegate
		{
			Exit();
		});
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip
		{
			Items = 
			{
				(ToolStripItem)_toggleItem,
				(ToolStripItem)_autoItem,
				(ToolStripItem)value,
				(ToolStripItem)new ToolStripSeparator(),
				(ToolStripItem)value2
			}
		};
		// Aussehen wie das Einstellungsfenster; vor jedem Öffnen neu, damit ein Wechsel hell/dunkel ankommt
		MenueDesign.WendeAn(contextMenuStrip);
		contextMenuStrip.Opening += delegate
		{
			MenueDesign.WendeAn(contextMenuStrip);
		};
		contextMenuStrip.HandleCreated += delegate
		{
			Design.RundeEcken(contextMenuStrip.Handle);
		};
		return contextMenuStrip;
	}

	private void UpdateOverlayPosition()
	{
		nint foregroundWindow = GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero || !GetWindowRect(foregroundWindow, out var lpRect))
		{
			return;
		}
		Screen screen = null;
		int num = -1;
		Screen[] allScreens = Screen.AllScreens;
		foreach (Screen screen2 in allScreens)
		{
			int num2 = Math.Max(lpRect.Left, screen2.Bounds.Left);
			int num3 = Math.Max(lpRect.Top, screen2.Bounds.Top);
			int num4 = Math.Min(lpRect.Right, screen2.Bounds.Right);
			int num5 = Math.Min(lpRect.Bottom, screen2.Bounds.Bottom);
			int num6 = Math.Max(0, num4 - num2) * Math.Max(0, num5 - num3);
			if (num6 > num)
			{
				num = num6;
				screen = screen2;
			}
		}
		if (screen == null)
		{
			screen = Screen.PrimaryScreen;
		}
		if (screen != _currentScreen)
		{
			_currentScreen = screen;
			_overlay.MoveToScreen(screen);
		}
	}

	private bool WantOverlay()
	{
		if (_settingsOpen)
		{
			return true;
		}
		if (!_settings.AutoDetect)
		{
			return true;
		}
		if (_probe.IsForegroundExcluded())
		{
			return false;
		}
		// Nur Spiele: Bilder gibt fast jedes Programm aus, deshalb zählt hier allein die 3D-Last (GpuAppProbe)
		return _probe.IsGPUApp();
	}

	private void StepFade(bool want)
	{
		int num = (want ? 255 : 0);
		if (_fade != num)
		{
			_fade = ((_fade < num) ? Math.Min(num, _fade + 51) : Math.Max(num, _fade - 51));
			_overlay.SetFade(_fade);
		}
	}

	private void ToggleAutoDetect()
	{
		_settings.AutoDetect = !_settings.AutoDetect;
		_settings.Save();
		_autoItem.Checked = _settings.AutoDetect;
	}

	private void OpenSettings()
	{
		// Das Tray-Menü bleibt bedienbar, während das Fenster offen ist: dann nur nach vorn holen
		if (_settingsWindow != null)
		{
			_settingsWindow.Aktiviere();
			return;
		}
		bool englisch = Sprachen.Englisch;
		_settingsOpen = true;
		try
		{
			_settingsWindow = new SettingsWindow(_settings, _overlay);
			_settingsWindow.ShowDialog();
		}
		finally
		{
			_settingsWindow = null;
			_settingsOpen = false;
			_probe.ResetForegroundCache();
			_autoItem.Checked = _settings.AutoDetect;
			if (englisch != Sprachen.Englisch)
			{
				// Das alte Menü nicht verwerfen: Dieser Aufruf kommt aus dem Klick auf seinen Eintrag
				_tray.ContextMenuStrip = BaueMenue();
				_tray.Text = SymbolText();
			}
		}
	}

	private void ToggleOverlay()
	{
		_overlayVisible = !_overlayVisible;
		_toggleItem.Checked = _overlayVisible;
	}

	private void Exit()
	{
		_timer.Stop();
		_tracker.Dispose();
		_probe.Dispose();
		_overlay.Close();
		_tray.Visible = false;
		Application.Exit();
	}

	private static Icon LoadIcon()
	{
		using Stream stream = typeof(TrayApp).Assembly.GetManifestResourceStream("FpsViewer.ico");
		return (stream != null) ? new Icon(stream, SystemInformation.SmallIconSize) : CreateIcon();
	}

	private static Icon CreateIcon()
	{
		using Bitmap bitmap = new Bitmap(32, 32);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.Clear(Color.Transparent);
			using SolidBrush brush = new SolidBrush(Color.FromArgb(200, 12, 12, 16));
			graphics.FillRectangle(brush, 0, 0, 32, 32);
			using Pen pen = new Pen(Color.FromArgb(0, 230, 118));
			graphics.DrawRectangle(pen, 0, 0, 31, 31);
			using Font font = new Font("Consolas", 9f, FontStyle.Bold);
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb(0, 230, 118));
			StringFormat format = new StringFormat
			{
				Alignment = StringAlignment.Center,
				LineAlignment = StringAlignment.Center
			};
			graphics.DrawString("FPS", font, brush2, new RectangleF(0f, 0f, 32f, 32f), format);
		}
		return Icon.FromHandle(bitmap.GetHicon());
	}
}
