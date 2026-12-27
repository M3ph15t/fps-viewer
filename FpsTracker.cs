using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace FpsViewer;

public sealed class FpsTracker : IDisposable
{
	private sealed class PidStats
	{
		public readonly Queue<double> App = new Queue<double>();

		public readonly Queue<double> Kernel = new Queue<double>();

		public double LastKernel;
	}

	private sealed class ScreenSampler : IDisposable
	{
		private struct BITMAPINFOHEADER
		{
			public int biSize;

			public int biWidth;

			public int biHeight;

			public short biPlanes;

			public short biBitCount;

			public int biCompression;

			public int biSizeImage;

			public int biXPelsPerMeter;

			public int biYPelsPerMeter;

			public int biClrUsed;

			public int biClrImportant;
		}

		private struct BITMAPINFO
		{
			public BITMAPINFOHEADER bmiHeader;

			public uint c1;

			public uint c2;

			public uint c3;

			public uint c4;
		}

		private const int SIZE = 64;

		private const uint SRCCOPY = 13369376u;

		private readonly Thread _thread;

		private volatile bool _stop;

		private readonly Queue<long> _changes = new Queue<long>();

		public double Fps
		{
			get
			{
				long num = Stopwatch.GetTimestamp() - Stopwatch.Frequency;
				lock (_changes)
				{
					while (_changes.Count > 0 && _changes.Peek() < num)
					{
						_changes.Dequeue();
					}
					return _changes.Count;
				}
			}
		}

		[DllImport("user32.dll")]
		private static extern nint GetDC(nint hWnd);

		[DllImport("user32.dll")]
		private static extern int ReleaseDC(nint hWnd, nint hDC);

		[DllImport("gdi32.dll")]
		private static extern nint CreateCompatibleDC(nint hdc);

		[DllImport("gdi32.dll")]
		private static extern bool DeleteDC(nint hdc);

		[DllImport("gdi32.dll")]
		private static extern bool DeleteObject(nint o);

		[DllImport("gdi32.dll")]
		private static extern nint CreateDIBSection(nint hdc, ref BITMAPINFO pbmi, uint usage, out nint ppvBits, nint hSection, uint offset);

		[DllImport("gdi32.dll")]
		private static extern nint SelectObject(nint hdc, nint h);

		[DllImport("gdi32.dll")]
		private static extern bool BitBlt(nint hdc, int x, int y, int w, int h, nint hdcSrc, int xSrc, int ySrc, uint rop);

		[DllImport("user32.dll")]
		private static extern int GetSystemMetrics(int index);

		[DllImport("winmm.dll")]
		private static extern uint timeBeginPeriod(uint p);

		[DllImport("winmm.dll")]
		private static extern uint timeEndPeriod(uint p);

		public ScreenSampler()
		{
			_thread = new Thread(Loop)
			{
				IsBackground = true,
				Name = "FPS-Sampler"
			};
			_thread.Start();
		}

		private void Loop()
		{
			nint num = IntPtr.Zero;
			nint num2 = IntPtr.Zero;
			nint num3 = IntPtr.Zero;
			nint num4 = IntPtr.Zero;
			timeBeginPeriod(1u);
			try
			{
				num = GetDC(IntPtr.Zero);
				num2 = CreateCompatibleDC(num);
				BITMAPINFO pbmi = new BITMAPINFO
				{
					bmiHeader = 
					{
						biSize = Marshal.SizeOf<BITMAPINFOHEADER>(),
						biWidth = 64,
						biHeight = -64,
						biPlanes = 1,
						biBitCount = 32
					}
				};
				num3 = CreateDIBSection(num, ref pbmi, 0u, out var ppvBits, IntPtr.Zero, 0u);
				if (num3 == IntPtr.Zero)
				{
					return;
				}
				num4 = SelectObject(num2, num3);
				int xSrc = (GetSystemMetrics(0) - 64) / 2;
				int ySrc = (GetSystemMetrics(1) - 64) / 2;
				int num5 = 16384;
				byte[] array = new byte[num5];
				byte[] array2 = new byte[num5];
				bool flag = false;
				while (!_stop)
				{
					if (BitBlt(num2, 0, 0, 64, 64, num, xSrc, ySrc, 13369376u))
					{
						Marshal.Copy(ppvBits, array2, 0, num5);
						if (flag && !array2.AsSpan().SequenceEqual(array))
						{
							lock (_changes)
							{
								_changes.Enqueue(Stopwatch.GetTimestamp());
							}
						}
						byte[] array3 = array2;
						array2 = array;
						array = array3;
						flag = true;
					}
					Thread.Sleep(1);
				}
			}
			catch
			{
			}
			finally
			{
				timeEndPeriod(1u);
				if (num4 != IntPtr.Zero)
				{
					SelectObject(num2, num4);
				}
				if (num3 != IntPtr.Zero)
				{
					DeleteObject(num3);
				}
				if (num2 != IntPtr.Zero)
				{
					DeleteDC(num2);
				}
				if (num != IntPtr.Zero)
				{
					ReleaseDC(IntPtr.Zero, num);
				}
			}
		}

		public void Dispose()
		{
			_stop = true;
			_thread.Join(1000);
		}
	}

	private static readonly Guid DXGI = new Guid("ca11c036-0102-4a2d-a6ad-f03cfed5d3c9");

	private static readonly Guid D3D9 = new Guid("783aca0a-790e-4d7f-8451-aa850511c6b9");

	private static readonly Guid DXGKRNL = new Guid("802ec45a-1e99-4b83-9920-87c98277ba9d");

	private const int DXGI_PRESENT_START = 42;

	private const int DXGI_PRESENT_MPO_START = 55;

	private const int D3D9_PRESENT_START = 1;

	private const int DXGKRNL_PRESENT_HISTORY_START = 171;

	private const int DXGKRNL_PRESENT_HISTORY_DETAILED_START = 215;

	private const int DXGKRNL_PRESENT = 184;

	private const ulong DXGKRNL_KW_PRESENT = 134217728uL;

	private const string SESSION_NAME = "FpsViewer-PresentTrace";

	private const double WINDOW_MS = 1000.0;

	private const double KEEP_MS = 3000.0;

	private readonly object _lock = new object();

	private readonly Dictionary<int, PidStats> _stats = new Dictionary<int, PidStats>();

	private readonly Dictionary<int, string> _names = new Dictionary<int, string>();

	private readonly int _ownPid = Environment.ProcessId;

	private double _latestEventMs;

	private TraceEventSession? _session;

	private Thread? _etwThread;

	private Timer? _flushTimer;

	private ScreenSampler? _sampler;

	private bool _disposed;

	public double Fps { get; private set; }

	public bool UsesEtw => _sampler == null;

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint hWnd, out uint pid);

	public FpsTracker()
	{
		if (!TryStartEtw())
		{
			_sampler = new ScreenSampler();
		}
	}

	public void Update()
	{
		if (!_disposed)
		{
			Fps = ((_sampler != null) ? _sampler.Fps : ComputeForegroundFps());
		}
	}

	private bool TryStartEtw()
	{
		try
		{
			if (TraceEventSession.IsElevated() != true)
			{
				return false;
			}
			// Prüfläufe (--daten) brauchen einen eigenen Namen: Ein zweiter Start unter demselben beendet die Messung des laufenden Programms
			TraceEventSession session = new TraceEventSession(FpsSettings.TestOrdner == null ? SESSION_NAME : SESSION_NAME + "-Test")
			{
				StopOnDispose = true,
				BufferSizeMB = 16
			};
			TraceEventLevel providerLevel = TraceEventLevel.Informational;
			session.EnableProvider(DXGI, providerLevel, 2uL);
			session.EnableProvider(D3D9, providerLevel, 2uL);
			session.EnableProvider(DXGKRNL, providerLevel, 134217728uL);
			session.Source.AllEvents += OnEvent;
			_session = session;
			_etwThread = new Thread((ThreadStart)delegate
			{
				try
				{
					session.Source.Process();
				}
				catch
				{
				}
			})
			{
				IsBackground = true,
				Name = "FPS-ETW"
			};
			_etwThread.Start();
			_flushTimer = new Timer(delegate
			{
				try
				{
					session.Flush();
				}
				catch
				{
				}
			}, null, 100, 100);
			return true;
		}
		catch
		{
			try
			{
				_session?.Dispose();
			}
			catch
			{
			}
			_session = null;
			return false;
		}
	}

	private void OnEvent(TraceEvent e)
	{
		int iD = (int)e.ID;
		bool flag;
		if (e.ProviderGuid == DXGI)
		{
			if (iD != 42 && iD != 55)
			{
				return;
			}
			flag = true;
		}
		else if (e.ProviderGuid == D3D9)
		{
			if (iD != 1)
			{
				return;
			}
			flag = true;
		}
		else
		{
			if (!(e.ProviderGuid == DXGKRNL) || (iD != 171 && iD != 215 && iD != 184))
			{
				return;
			}
			flag = false;
		}
		int processID = e.ProcessID;
		double timeStampRelativeMSec = e.TimeStampRelativeMSec;
		lock (_lock)
		{
			if (timeStampRelativeMSec > _latestEventMs)
			{
				_latestEventMs = timeStampRelativeMSec;
			}
			if (processID <= 0 || processID == _ownPid)
			{
				return;
			}
			if (!_stats.TryGetValue(processID, out PidStats value))
			{
				value = (_stats[processID] = new PidStats());
			}
			Queue<double> queue = (flag ? value.App : value.Kernel);
			if (flag || !(value.LastKernel > 0.0) || !(timeStampRelativeMSec - value.LastKernel < 1.0))
			{
				if (!flag)
				{
					value.LastKernel = timeStampRelativeMSec;
				}
				queue.Enqueue(timeStampRelativeMSec);
			}
		}
	}

	private double ComputeForegroundFps()
	{
		nint foregroundWindow = GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero)
		{
			return 0.0;
		}
		GetWindowThreadProcessId(foregroundWindow, out var pid);
		int num = (int)pid;
		if (num == 0 || num == _ownPid)
		{
			return 0.0;
		}
		string text = NameOf(num);
		double totalMilliseconds;
		try
		{
			totalMilliseconds = (DateTime.Now - _session.Source.SessionStartTime).TotalMilliseconds;
		}
		catch
		{
			return 0.0;
		}
		lock (_lock)
		{
			double num2 = Math.Clamp(_latestEventMs, totalMilliseconds - 600.0, totalMilliseconds);
			double cutoff = num2 - 3000.0;
			double num3 = 0.0;
			List<int> list = null;
			foreach (var (num5, pidStats2) in _stats)
			{
				Prune(pidStats2.App, cutoff);
				Prune(pidStats2.Kernel, cutoff);
				if (pidStats2.App.Count == 0 && pidStats2.Kernel.Count == 0)
				{
					(list ?? (list = new List<int>())).Add(num5);
				}
				else if (num5 == num || (text.Length != 0 && !(NameOf(num5) != text)))
				{
					double num6 = ((pidStats2.App.Count > 0) ? Rate(pidStats2.App, num2) : Rate(pidStats2.Kernel, num2));
					if (num6 > num3)
					{
						num3 = num6;
					}
				}
			}
			if (list != null)
			{
				foreach (int item in list)
				{
					_stats.Remove(item);
					lock (_names)
					{
						_names.Remove(item);
					}
				}
			}
			return num3;
		}
	}

	private static void Prune(Queue<double> q, double cutoff)
	{
		while (q.Count > 0 && q.Peek() < cutoff)
		{
			q.Dequeue();
		}
	}

	private static double Rate(Queue<double> q, double refT)
	{
		double num = refT - 1000.0;
		double num2 = -1.0;
		double num3 = -1.0;
		int num4 = 0;
		foreach (double item in q)
		{
			if (!(item < num))
			{
				if (num2 < 0.0)
				{
					num2 = item;
				}
				num3 = item;
				num4++;
			}
		}
		if (num4 < 2 || refT - num3 > 500.0)
		{
			return 0.0;
		}
		double num5 = num3 - num2;
		if (!(num5 < 250.0))
		{
			return (double)(num4 - 1) * 1000.0 / num5;
		}
		return 0.0;
	}

	private string NameOf(int pid)
	{
		lock (_names)
		{
			if (_names.TryGetValue(pid, out string value))
			{
				return value;
			}
		}
		string text;
		try
		{
			using Process process = Process.GetProcessById(pid);
			text = process.ProcessName.ToLowerInvariant();
		}
		catch
		{
			text = string.Empty;
		}
		lock (_names)
		{
			_names[pid] = text;
			return text;
		}
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_disposed = true;
			_sampler?.Dispose();
			_flushTimer?.Dispose();
			try
			{
				_session?.Dispose();
			}
			catch
			{
			}
			_etwThread?.Join(2000);
		}
	}
}
