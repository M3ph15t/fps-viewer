using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace FpsViewer;

/// <summary>
/// Erkennt, ob vorn ein Spiel läuft: Maßstab ist, wie stark der Prozess des Vordergrundfensters die
/// Grafikkarte mit 3D-Arbeit belastet (Windows-Leistungszähler „GPU Engine“, dieselben Werte wie im
/// Task-Manager). Programme, die nur Fenster zeichnen, liegen bei null bis wenigen Prozent; Browser
/// rechnen ihre Grafik in einem eigenen Prozess ohne Fenster und fallen deshalb von selbst heraus.
/// Bis zum 06.12.2026 genügte eine geladene Grafik-Bibliothek (d3d11, dxgi …) – die hat fast jedes Programm.
/// </summary>
internal sealed class GpuAppProbe : IDisposable
{
	private static readonly string[] SHELL_PROCESSES = new string[10] { "explorer", "textinputhost", "applicationframehost", "windowsterminal", "terminal", "dwm", "taskmgr", "start menu", "ctrl-alt-del", "fps_viewer" };

	private const int SCAN_INTERVAL_MS = 1000;

	/// <summary>Ab dieser 3D-Last (Prozent der Grafikkarte) gilt ein Programm als Spiel …</summary>
	public const double SCHWELLE_AN = 10.0;

	/// <summary>… wenn sie so viele Messungen hintereinander erreicht wird (eine je Sekunde).</summary>
	private const int MESSUNGEN_AN = 2;

	/// <summary>Ein erkanntes Spiel bleibt eines, solange es mindestens so viel Last macht …</summary>
	public const double SCHWELLE_HALTEN = 2.0;

	/// <summary>… oder die letzte solche Messung nicht länger her ist (Ladebildschirm, Pause, Menü).</summary>
	private const int HALTEN_MS = 30000;

	private readonly Timer _timer;

	private readonly FpsSettings _settings;

	private readonly GpuLast _last = new GpuLast();

	private volatile bool _gpuApp;

	// Zustand der Erkennung, nur im Zeitgeber-Faden benutzt
	private int _scanPid;

	private int _treffer;

	private bool _spiel;

	private int _zuletztLast;

	private int _laeuft;

	// Prozesse, die schon als Spiel erkannt wurden
	private readonly HashSet<int> _erkannt = new HashSet<int>();

	private int _fgPid;

	private bool _fgExcluded;

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint hWnd, out uint pid);

	public GpuAppProbe(FpsSettings settings)
	{
		_settings = settings;
		_timer = new Timer(Scan, null, SCAN_INTERVAL_MS, SCAN_INTERVAL_MS);
	}

	/// <summary>Läuft vorn ein Spiel (ein Programm mit anhaltender 3D-Last)?</summary>
	public bool IsGPUApp()
	{
		return _gpuApp;
	}

	public bool IsForegroundExcluded()
	{
		nint foregroundWindow = GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero)
		{
			return false;
		}
		GetWindowThreadProcessId(foregroundWindow, out var pid);
		int num = (int)pid;
		if (num == _fgPid)
		{
			return _fgExcluded;
		}
		string processName;
		try
		{
			using Process process = Process.GetProcessById(num);
			processName = process.ProcessName;
		}
		catch
		{
			return false;
		}
		_fgPid = num;
		_fgExcluded = IsShellProcess(processName);
		return _fgExcluded;
	}

	public void ResetForegroundCache()
	{
		_fgPid = 0;
	}

	public void Dispose()
	{
		_timer.Dispose();
	}

	private bool IsShellProcess(string processName)
	{
		if (string.IsNullOrEmpty(processName))
		{
			return true;
		}
		string text = processName.ToLowerInvariant();
		string[] sHELL_PROCESSES = SHELL_PROCESSES;
		foreach (string text2 in sHELL_PROCESSES)
		{
			if (text == text2)
			{
				return true;
			}
		}
		foreach (string excludedProcess in _settings.ExcludedProcesses)
		{
			if (!string.IsNullOrWhiteSpace(excludedProcess) && text == excludedProcess.Trim().ToLowerInvariant())
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Entscheidet aus einer Messung, ob das Programm (weiter) als Spiel gilt. Eigene Methode, damit sich
	/// die Regel ohne Grafikkarte prüfen lässt.
	/// </summary>
	internal static bool Bewerte(double last, int jetzt, ref int treffer, ref bool spiel, ref int zuletztLast)
	{
		treffer = ((last >= SCHWELLE_AN) ? (treffer + 1) : 0);
		if (treffer >= MESSUNGEN_AN)
		{
			spiel = true;
		}
		if (spiel)
		{
			if (last >= SCHWELLE_HALTEN)
			{
				zuletztLast = jetzt;
			}
			else if (jetzt - zuletztLast > HALTEN_MS)
			{
				spiel = false;
			}
		}
		return spiel;
	}

	private void Scan(object? state)
	{
		// Dauert eine Messung einmal länger als der Takt, die nächste auslassen statt sie zu stapeln
		if (Interlocked.Exchange(ref _laeuft, 1) == 1)
		{
			return;
		}
		try
		{
			nint foregroundWindow = GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero)
			{
				return;
			}
			GetWindowThreadProcessId(foregroundWindow, out var pid);
			int num = (int)pid;
			string text = string.Empty;
			try
			{
				using Process process = Process.GetProcessById(num);
				text = process.ProcessName;
			}
			catch
			{
				num = 0;
			}
			if (num == 0)
			{
				return;
			}
			if (num != _scanPid)
			{
				// anderes Programm vorn: von vorn anfangen
				_scanPid = num;
				_treffer = 0;
				_last.Vergiss();
				// Zurück in ein schon erkanntes Spiel (Alt+Tab): sofort wieder anzeigen
				_spiel = _erkannt.Contains(num);
				_zuletztLast = Environment.TickCount;
			}
			if (IsShellProcess(text) || num == Environment.ProcessId)
			{
				_gpuApp = false;
				return;
			}
			double last = _last.Miss(num);
			if (last < 0.0)
			{
				// noch kein Vergleichswert (erste Messung) oder Zähler nicht lesbar: Stand behalten
				_gpuApp = _spiel;
				return;
			}
			_gpuApp = Bewerte(last, Environment.TickCount, ref _treffer, ref _spiel, ref _zuletztLast);
			if (_spiel)
			{
				if (_erkannt.Count > 64)
				{
					_erkannt.Clear();
				}
				_erkannt.Add(num);
			}
			else
			{
				_erkannt.Remove(num);
			}
		}
		catch
		{
		}
		finally
		{
			Interlocked.Exchange(ref _laeuft, 0);
		}
	}
}

/// <summary>3D-Last eines Prozesses auf der Grafikkarte, aus den Leistungszählern „GPU Engine“.</summary>
internal sealed class GpuLast
{
	private PerformanceCounterCategory? _kategorie;

	private bool _kaputt;

	private Dictionary<string, CounterSample> _vorher = new Dictionary<string, CounterSample>();

	/// <summary>Vergleichswerte verwerfen (anderer Prozess).</summary>
	public void Vergiss()
	{
		_vorher.Clear();
	}

	/// <summary>
	/// Prozent der Grafikkarte, die der Prozess seit dem vorigen Aufruf mit 3D-Arbeit belegt hat.
	/// −1, wenn es noch keinen Vergleichswert gibt oder die Zähler nicht lesbar sind.
	/// </summary>
	public double Miss(int pid)
	{
		if (_kaputt)
		{
			return -1.0;
		}
		try
		{
			_kategorie ??= new PerformanceCounterCategory("GPU Engine");
			InstanceDataCollection? werte = _kategorie.ReadCategory()["Utilization Percentage"];
			Dictionary<string, CounterSample> jetzt = new Dictionary<string, CounterSample>();
			if (werte == null)
			{
				_vorher = jetzt;
				return -1.0;
			}
			// Zählername: pid_1234_luid_0x…_phys_0_eng_0_engtype_3D – je Grafikkarte und Kanal einer
			string anfang = "pid_" + pid + "_";
			bool verglichen = false;
			double summe = 0.0;
			foreach (InstanceData wert in werte.Values)
			{
				string name = wert.InstanceName;
				if (!name.StartsWith(anfang, StringComparison.OrdinalIgnoreCase) || !name.EndsWith("engtype_3D", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				jetzt[name] = wert.Sample;
				if (_vorher.TryGetValue(name, out var alt))
				{
					verglichen = true;
					float anteil = CounterSample.Calculate(alt, wert.Sample);
					if (anteil > 0f && !float.IsNaN(anteil) && !float.IsInfinity(anteil))
					{
						summe += anteil;
					}
				}
			}
			bool hatteVorher = _vorher.Count > 0;
			_vorher = jetzt;
			if (verglichen)
			{
				return summe;
			}
			// Der Prozess hat (noch) keine 3D-Zähler: beim zweiten Blick ist das eine echte Null
			return (hatteVorher || jetzt.Count == 0) ? 0.0 : (-1.0);
		}
		catch (Exception e) when (e is InvalidOperationException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
		{
			// Zähler fehlen oder sind gesperrt: nicht jede Sekunde neu versuchen
			_kaputt = true;
			return -1.0;
		}
	}
}
