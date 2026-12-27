using System;
using System.IO;
using System.Windows.Forms;

namespace FpsViewer;

internal static class Program
{
	/// <summary>
	/// Schalter zum Prüfen: --sprache auto|de|en, --daten &lt;Ordner&gt; (eigene Einstellungen), --bild &lt;PNG&gt; (Einstellungsfenster abbilden),
	/// --sprachtest &lt;Quellordner&gt; &lt;Datei&gt; (Texte ohne Übersetzung suchen).
	/// </summary>
	[STAThread]
	private static int Main(string[] args)
	{
		string? Wert(string schalter, int nr = 1)
		{
			int i = Array.IndexOf(args, schalter);
			return i >= 0 && i + nr < args.Length ? args[i + nr] : null;
		}
		if (Wert("--daten") is string ordner)
		{
			FpsSettings.TestOrdner = Path.GetFullPath(ordner);
		}
		if (Wert("--sprache") is string sprache)
		{
			Sprachen.Erzwungen = sprache;
			Sprachen.Waehle(sprache);
		}
		if (Wert("--sprachtest") is string quelle && Wert("--sprachtest", 2) is string bericht)
		{
			return Sprachen.Pruefe(quelle, bericht);
		}
		ApplicationConfiguration.Initialize();
		if (Wert("--bild") is string bild)
		{
			SettingsWindow.BildeAb(bild);
			return 0;
		}
		Application.Run(new TrayApp());
		return 0;
	}
}
