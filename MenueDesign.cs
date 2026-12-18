using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FpsViewer;

/// <summary>
/// Zeichnet das Tray-Menü im selben Stil wie das Einstellungsfenster: Farben nach hell/dunkel,
/// runde Ecken, abgerundete Markierung, Haken in der Akzentfarbe.
/// </summary>
public sealed class MenueDesign : ToolStripRenderer
{
	private readonly Color _flaeche = Design.ZeichenFarbe("Flaeche");

	private readonly Color _hover = Design.ZeichenFarbe("FlaecheHover");

	private readonly Color _rand = Design.ZeichenFarbe("Rand");

	private readonly Color _text = Design.ZeichenFarbe("Text");

	private readonly Color _akzent = Design.ZeichenFarbe("Akzent");

	private static readonly Font Schrift = new Font("Segoe UI", 9.75f);

	/// <summary>Stellt ein Menü auf dieses Design ein. Vor jedem Öffnen aufrufen, dann folgt es einem Wechsel hell/dunkel.</summary>
	public static void WendeAn(ContextMenuStrip menue)
	{
		MenueDesign design = new MenueDesign();
		menue.Renderer = design;
		menue.BackColor = design._flaeche;
		menue.ForeColor = design._text;
		menue.Font = Schrift;
		menue.ShowImageMargin = false;
		menue.ShowCheckMargin = true;
		menue.Padding = new Padding(5);
		menue.DropShadowEnabled = true;
		foreach (ToolStripItem eintrag in menue.Items)
		{
			if (eintrag is ToolStripMenuItem)
			{
				eintrag.Padding = new Padding(4, 6, 12, 6);
			}
		}
	}

	protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
	{
		e.Graphics.Clear(_flaeche);
	}

	protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
	{
		// Windows rundet die Fensterecken (Design.RundeEcken); der Rand folgt derselben Rundung
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		float radius = 8f * e.ToolStrip.DeviceDpi / 96f;
		using GraphicsPath pfad = Rund(new RectangleF(0.5f, 0.5f, e.ToolStrip.Width - 1f, e.ToolStrip.Height - 1f), radius);
		using Pen stift = new Pen(_rand);
		e.Graphics.DrawPath(stift, pfad);
	}

	protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
	{
		if (!e.Item.Selected || !e.Item.Enabled)
		{
			return;
		}
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		float radius = 6f * e.ToolStrip!.DeviceDpi / 96f;
		using GraphicsPath pfad = Rund(new RectangleF(1f, 0.5f, e.Item.Width - 2f, e.Item.Height - 1f), radius);
		using SolidBrush pinsel = new SolidBrush(_hover);
		e.Graphics.FillPath(pinsel, pfad);
	}

	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
	{
		e.TextColor = e.Item.Enabled ? _text : Design.ZeichenFarbe("Gedaempft");
		base.OnRenderItemText(e);
	}

	protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
	{
		// eigener Haken statt des Kästchens von Windows
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle r = e.ImageRectangle;
		float m = Math.Min(r.Width, r.Height);
		float x = r.Left + (r.Width - m) / 2f;
		float y = r.Top + (r.Height - m) / 2f;
		using Pen stift = new Pen(_akzent, Math.Max(1.6f, m / 9f))
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round,
			LineJoin = LineJoin.Round
		};
		e.Graphics.DrawLines(stift, new[]
		{
			new PointF(x + m * 0.20f, y + m * 0.52f),
			new PointF(x + m * 0.42f, y + m * 0.74f),
			new PointF(x + m * 0.82f, y + m * 0.28f)
		});
	}

	protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
	{
		int y = e.Item.Height / 2;
		using Pen stift = new Pen(_rand);
		e.Graphics.DrawLine(stift, 6, y, e.Item.Width - 6, y);
	}

	private static GraphicsPath Rund(RectangleF r, float radius)
	{
		float d = radius * 2f;
		GraphicsPath pfad = new GraphicsPath();
		pfad.AddArc(r.Left, r.Top, d, d, 180f, 90f);
		pfad.AddArc(r.Right - d, r.Top, d, d, 270f, 90f);
		pfad.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
		pfad.AddArc(r.Left, r.Bottom - d, d, d, 90f, 90f);
		pfad.CloseFigure();
		return pfad;
	}
}
