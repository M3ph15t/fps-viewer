using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FpsViewer;

public sealed class OverlayForm : Form
{
	private struct POINT
	{
		public int X;

		public int Y;
	}

	private struct SIZE
	{
		public int CX;

		public int CY;
	}

	private struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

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

	private struct BLENDFUNCTION
	{
		public byte BlendOp;

		public byte BlendFlags;

		public byte SourceConstantAlpha;

		public byte AlphaFormat;
	}

	private const uint SWP_NOZORDER = 4u;

	private const uint SWP_NOACTIVATE = 16u;

	private const int GWL_EXSTYLE = -20;

	private const int WS_EX_TRANSPARENT = 32;

	private const int WS_EX_LAYERED = 524288;

	private const int WS_EX_TOOLWINDOW = 128;

	private const int WS_EX_NOACTIVATE = 134217728;

	private const int LWA_COLORKEY = 1;

	private const uint ULW_ALPHA = 2u;

	private const byte AC_SRC_OVER = 0;

	private const byte AC_SRC_ALPHA = 1;

	private static readonly Color[] KEY_CANDIDATES = new Color[6]
	{
		Color.FromArgb(255, 0, 255),
		Color.FromArgb(255, 0, 128),
		Color.FromArgb(128, 0, 255),
		Color.FromArgb(255, 128, 0),
		Color.FromArgb(0, 0, 255),
		Color.FromArgb(0, 255, 255)
	};

	private Font _font;

	private int _fontSize = 24;

	private OverlayCorner _corner = OverlayCorner.TopRight;

	private Screen? _screen;

	private nint _memDC = IntPtr.Zero;

	private nint _dib = IntPtr.Zero;

	private nint _dibBits = IntPtr.Zero;

	private nint _oldObj = IntPtr.Zero;

	private readonly Bitmap _bitmap;

	private Color _fg = Color.Lime;

	private Color _bg = Color.Black;

	private int _bgTransparency;

	private int _textTransparency;

	private int _fade = 255;

	private string _text = "–";

	private bool _pixelAlpha = true;

	private Color _key = KEY_CANDIDATES[0];

	private int _keyBgr = -1;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 134742176;
			return createParams;
		}
	}

	[DllImport("user32.dll")]
	private static extern int GetWindowLong(nint hWnd, int index);

	[DllImport("user32.dll")]
	private static extern int SetWindowLong(nint hWnd, int index, int value);

	[DllImport("user32.dll")]
	private static extern bool SetLayeredWindowAttributes(nint hWnd, int cKey, int alpha, int flags);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(nint hWnd, nint after, int x, int y, int cx, int cy, uint flags);

	[DllImport("user32.dll")]
	private static extern bool UpdateLayeredWindow(nint hWnd, nint hdcDst, ref POINT pptDst, ref SIZE psize, nint hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);

	[DllImport("user32.dll")]
	private static extern nint GetDC(nint hWnd);

	[DllImport("user32.dll")]
	private static extern int ReleaseDC(nint hWnd, nint hDC);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(nint hWnd, ref RECT pRect);

	[DllImport("gdi32.dll")]
	private static extern int GetPixel(nint hdc, int x, int y);

	[DllImport("gdi32.dll")]
	private static extern nint CreateCompatibleDC(nint hdc);

	[DllImport("gdi32.dll")]
	private static extern nint CreateDIBSection(nint hdc, ref BITMAPINFO bi, uint usage, out nint bits, nint sec, uint off);

	[DllImport("gdi32.dll")]
	private static extern nint SelectObject(nint hdc, nint o);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(nint o);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteDC(nint hdc);

	public OverlayForm()
	{
		base.FormBorderStyle = FormBorderStyle.None;
		base.StartPosition = FormStartPosition.Manual;
		base.TopMost = true;
		base.ShowInTaskbar = false;
		Text = "FpsViewerOverlay";
		DoubleBuffered = true;
		base.Size = new Size(220, 70);
		_font = new Font("Consolas", 24f, FontStyle.Bold);
		_bitmap = new Bitmap(base.Width, base.Height, PixelFormat.Format32bppArgb);
		CreateDib();
		base.Location = GetDefaultLocation();
	}

	private void CreateDib()
	{
		nint dC = GetDC(IntPtr.Zero);
		_memDC = CreateCompatibleDC(dC);
		ReleaseDC(IntPtr.Zero, dC);
		BITMAPINFO bi = new BITMAPINFO
		{
			bmiHeader = new BITMAPINFOHEADER
			{
				biSize = Marshal.SizeOf<BITMAPINFOHEADER>(),
				biWidth = base.Width,
				biHeight = -base.Height,
				biPlanes = 1,
				biBitCount = 32,
				biCompression = 0
			}
		};
		_dib = CreateDIBSection(_memDC, ref bi, 0u, out _dibBits, IntPtr.Zero, 0u);
		if (_dib != IntPtr.Zero)
		{
			_oldObj = SelectObject(_memDC, _dib);
		}
	}

	private Point GetDefaultLocation()
	{
		return GetDefaultLocationOn(_screen ?? Screen.PrimaryScreen);
	}

	private Point GetDefaultLocationOn(Screen? screen)
	{
		Rectangle bounds = (screen ?? Screen.AllScreens[0]).Bounds;
		return _corner switch
		{
			OverlayCorner.TopLeft => new Point(bounds.Left + 12, bounds.Top + 8), 
			OverlayCorner.TopRight => new Point(bounds.Right - base.Width - 12, bounds.Top + 8), 
			OverlayCorner.BottomLeft => new Point(bounds.Left + 12, bounds.Bottom - base.Height - 8), 
			OverlayCorner.BottomRight => new Point(bounds.Right - base.Width - 12, bounds.Bottom - base.Height - 8), 
			_ => new Point(bounds.Right - base.Width - 12, bounds.Top + 8), 
		};
	}

	public void Reposition()
	{
		base.Location = GetDefaultLocation();
		Redraw();
	}

	public void MoveToScreen(Screen? screen)
	{
		_screen = screen;
		base.Location = GetDefaultLocationOn(screen);
		Redraw();
	}

	public void SetCorner(OverlayCorner corner)
	{
		if (_corner != corner)
		{
			_corner = corner;
			base.Location = GetDefaultLocation();
			Redraw();
		}
	}

	public void ApplySettings(Color fg, Color bg, int bgTransparency, int textTransparency, int fontSize)
	{
		_fg = fg;
		_bg = bg;
		_bgTransparency = Math.Clamp(bgTransparency, 0, 100);
		_textTransparency = Math.Clamp(textTransparency, 0, 100);
		SetFontSize(fontSize);
		Redraw();
	}

	private void SetFontSize(int size)
	{
		size = Math.Clamp(size, 12, 36);
		if (size != _fontSize)
		{
			_fontSize = size;
			Font font = new Font("Consolas", size, FontStyle.Bold);
			Font font2 = _font;
			_font = font;
			font2?.Dispose();
		}
	}

	public void SetFps(double fps)
	{
		if (base.IsDisposed)
		{
			return;
		}
		string text = ((fps > 0.0) ? $"{fps:0} FPS" : "–");
		if (!base.InvokeRequired)
		{
			SetFpsCore(text);
			return;
		}
		try
		{
			Invoke(delegate
			{
				SetFpsCore(text);
			});
		}
		catch
		{
		}
	}

	private void SetFpsCore(string text)
	{
		if (!(_text == text))
		{
			_text = text;
			Redraw();
		}
	}

	public void SetFade(int value)
	{
		if (base.IsDisposed)
		{
			return;
		}
		value = Math.Clamp(value, 0, 255);
		if (!base.InvokeRequired)
		{
			SetFadeCore(value);
			return;
		}
		try
		{
			Invoke(delegate
			{
				SetFadeCore(value);
			});
		}
		catch
		{
		}
	}

	private void SetFadeCore(int value)
	{
		if (_fade != value)
		{
			_fade = value;
			Redraw();
		}
	}

	private int AlphaFor(int transparency)
	{
		return (int)Math.Round(255.0 * (double)(100 - transparency) / 100.0 * (double)_fade / 255.0);
	}

	private int EffBgTransparency()
	{
		return Math.Min(100, _bgTransparency + (255 - _fade) * 100 / 255);
	}

	private int EffTextTransparency()
	{
		return Math.Min(100, _textTransparency + (255 - _fade) * 100 / 255);
	}

	private void Redraw()
	{
		if (base.IsDisposed || !base.IsHandleCreated)
		{
			return;
		}
		if (_pixelAlpha)
		{
			EnsureWindowPosition();
			DrawBitmap();
			if (!PushLayeredBitmap())
			{
				_pixelAlpha = false;
				FallbackRedraw();
			}
		}
		else
		{
			FallbackRedraw();
		}
	}

	private static void ApplySmoothing(Graphics g)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		g.PixelOffsetMode = PixelOffsetMode.HighQuality;
	}

	private void DrawBitmap()
	{
		using Graphics graphics = Graphics.FromImage(_bitmap);
		graphics.Clear(Color.Transparent);
		ApplySmoothing(graphics);
		int num = AlphaFor(_bgTransparency);
		if (num > 0)
		{
			using SolidBrush brush = new SolidBrush(Color.FromArgb(num, _bg));
			graphics.FillRectangle(brush, 0, 0, base.Width, base.Height);
		}
		int num2 = AlphaFor(_textTransparency);
		if (num2 <= 0)
		{
			return;
		}
		using SolidBrush brush2 = new SolidBrush(Color.FromArgb(num2, _fg));
		using StringFormat format = new StringFormat
		{
			Alignment = StringAlignment.Far,
			LineAlignment = StringAlignment.Center
		};
		graphics.DrawString(_text, _font, brush2, new RectangleF(0f, 0f, base.Width - 12, base.Height), format);
	}

	private void EnsureWindowPosition()
	{
		Point defaultLocation = GetDefaultLocation();
		if (defaultLocation != base.Location)
		{
			SetWindowPos(base.Handle, IntPtr.Zero, defaultLocation.X, defaultLocation.Y, base.Width, base.Height, 20u);
			base.Location = defaultLocation;
		}
	}

	private bool PushLayeredBitmap()
	{
		if (_memDC == IntPtr.Zero || _dib == IntPtr.Zero || _dibBits == IntPtr.Zero)
		{
			return false;
		}
		CopyBitmapToDib();
		POINT pptDst = new POINT
		{
			X = base.Location.X,
			Y = base.Location.Y
		};
		SIZE psize = new SIZE
		{
			CX = base.Width,
			CY = base.Height
		};
		POINT pptSrc = new POINT
		{
			X = 0,
			Y = 0
		};
		BLENDFUNCTION pblend = new BLENDFUNCTION
		{
			BlendOp = 0,
			BlendFlags = 0,
			SourceConstantAlpha = byte.MaxValue,
			AlphaFormat = 1
		};
		return UpdateLayeredWindow(base.Handle, IntPtr.Zero, ref pptDst, ref psize, _memDC, ref pptSrc, 0u, ref pblend, 2u);
	}

	private unsafe void CopyBitmapToDib()
	{
		Rectangle rect = new Rectangle(0, 0, base.Width, base.Height);
		BitmapData bitmapData = _bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
		try
		{
			long num = (long)Math.Abs(bitmapData.Stride) * (long)base.Height;
			NativeMemory.Copy((void*)bitmapData.Scan0, (void*)_dibBits, (nuint)num);
		}
		finally
		{
			_bitmap.UnlockBits(bitmapData);
		}
	}

	private void FallbackRedraw()
	{
		UpdateKey();
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		if (_pixelAlpha)
		{
			return;
		}
		Graphics graphics = e.Graphics;
		ApplySmoothing(graphics);
		graphics.Clear(_key);
		int num = EffBgTransparency();
		int num2 = EffTextTransparency();
		if (num < 100)
		{
			Color back = SampleBackdrop();
			using SolidBrush brush = new SolidBrush(Blend(_bg, back, num));
			graphics.FillRectangle(brush, 0, 0, base.Width, base.Height);
		}
		if (num2 >= 100)
		{
			return;
		}
		Color back2 = SampleBackdrop();
		using SolidBrush brush2 = new SolidBrush(Blend(_fg, back2, num2));
		using StringFormat format = new StringFormat
		{
			Alignment = StringAlignment.Far,
			LineAlignment = StringAlignment.Center
		};
		graphics.DrawString(_text, _font, brush2, new RectangleF(0f, 0f, base.Width - 12, base.Height), format);
	}

	private void UpdateKey()
	{
		Color color = SampleBackdrop();
		int transparency = EffBgTransparency();
		int transparency2 = EffTextTransparency();
		Color b = Blend(_bg, color, transparency);
		Color b2 = Blend(_fg, color, transparency2);
		_ = 100;
		Color key = KEY_CANDIDATES[0];
		int num = -1;
		Color[] kEY_CANDIDATES = KEY_CANDIDATES;
		foreach (Color color2 in kEY_CANDIDATES)
		{
			int num2 = Math.Min(Dist(color2, color), Math.Min(Dist(color2, b), Dist(color2, b2)));
			if (num2 > num)
			{
				num = num2;
				key = color2;
			}
		}
		int num3 = (key.R << 16) | (key.G << 8) | key.B;
		if (num3 != _keyBgr && SetLayeredWindowAttributes(base.Handle, num3, 255, 1))
		{
			_key = key;
			_keyBgr = num3;
		}
	}

	private static int Dist(Color a, Color b)
	{
		return Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
	}

	private static Color Blend(Color c, Color back, int transparency)
	{
		double num = (double)(100 - Math.Clamp(transparency, 0, 100)) / 100.0;
		return Color.FromArgb((byte)Math.Round((double)(int)back.R + (double)(c.R - back.R) * num), (byte)Math.Round((double)(int)back.G + (double)(c.G - back.G) * num), (byte)Math.Round((double)(int)back.B + (double)(c.B - back.B) * num));
	}

	private Color SampleBackdrop()
	{
		nint dC = GetDC(IntPtr.Zero);
		if (dC == IntPtr.Zero)
		{
			return Color.Black;
		}
		try
		{
			RECT pRect = default(RECT);
			if (!GetWindowRect(base.Handle, ref pRect) || pRect.Right <= pRect.Left)
			{
				return Color.Black;
			}
			int num = pRect.Left - 6;
			if (num < 0)
			{
				num = pRect.Right + 6;
			}
			long num2 = 0L;
			long num3 = 0L;
			long num4 = 0L;
			long num5 = 0L;
			for (int i = 1; i <= 5; i++)
			{
				int y = pRect.Top + (pRect.Bottom - pRect.Top) * i / 6;
				int pixel = GetPixel(dC, num, y);
				if (pixel >= 0)
				{
					num4 += pixel & 0xFF;
					num3 += (pixel >> 8) & 0xFF;
					num2 += (pixel >> 16) & 0xFF;
					num5++;
				}
			}
			if (num5 == 0L)
			{
				return Color.Black;
			}
			return Color.FromArgb((byte)(num2 / num5), (byte)(num3 / num5), (byte)(num4 / num5));
		}
		finally
		{
			ReleaseDC(IntPtr.Zero, dC);
		}
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		_font.Dispose();
		_bitmap.Dispose();
		if (_oldObj != IntPtr.Zero)
		{
			SelectObject(_memDC, _oldObj);
		}
		if (_dib != IntPtr.Zero)
		{
			DeleteObject(_dib);
		}
		if (_memDC != IntPtr.Zero)
		{
			DeleteDC(_memDC);
		}
		base.OnFormClosed(e);
	}
}
