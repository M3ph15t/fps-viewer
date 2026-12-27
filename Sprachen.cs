global using static FpsViewer.Sprachen;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace FpsViewer;

/// <summary>
/// Oberfläche auf Deutsch oder Englisch. Die deutschen Texte stehen im Quelltext und sind zugleich der Schlüssel,
/// die englischen stehen in Englisch.cs. Fehlt dort einer, erscheint der deutsche; --sprachtest findet solche Lücken.
/// </summary>
public static class Sprachen
{
	private static readonly CultureInfo WindowsSprache = CultureInfo.CurrentUICulture, WindowsFormat = CultureInfo.CurrentCulture;
	private static CultureInfo _format = WindowsFormat;

	/// <summary>Gespeicherte Werte der Einstellung; Reihenfolge wie Namen.</summary>
	public static readonly string[] Werte = { "auto", "de", "en" };
	public static string[] Namen => new[] { T("Automatisch"), "Deutsch", "English" };
	public static bool Englisch { get; private set; }
	/// <summary>Startschalter --sprache: geht der gespeicherten Einstellung vor, bis die Sprache im Fenster gewählt wird.</summary>
	public static string? Erzwungen { get; set; }

	static Sprachen() => Waehle("auto");

	/// <summary>Automatisch: Deutsch bei deutscher Windows-Anzeigesprache, sonst Englisch; Zahlen und Datum wie in Windows eingestellt.</summary>
	public static void Waehle(string? wert)
	{
		wert = (Erzwungen ?? wert)?.ToLowerInvariant();
		bool fest = wert is "de" or "en";
		Englisch = fest ? wert == "en" : WindowsSprache.TwoLetterISOLanguageName != "de";
		CultureInfo Passend(CultureInfo c) => !fest || c.TwoLetterISOLanguageName == wert ? c : CultureInfo.GetCultureInfo(Englisch ? "en-US" : "de-DE");
		_format = Passend(WindowsFormat);
		CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = Passend(WindowsSprache);
	}

	/// <summary>Text in der gewählten Sprache; der deutsche Text muss als Literal dastehen, damit --sprachtest ihn findet.</summary>
	public static string T(string deutsch, params object?[] werte) => werte.Length == 0 ? TName(deutsch) : string.Format(_format, TName(deutsch), werte);

	/// <summary>Kennzeichnet einen deutschen Text, der erst später mit TName übersetzt wird, etwa in einer Liste.</summary>
	public static string N(string deutsch) => deutsch;
	public static string TName(string deutsch) => Englisch && Texte.Englisch.TryGetValue(deutsch, out string? e) ? e : deutsch;

	/// <summary>Zahlen mit Einheit ohne übersetzbaren Text.</summary>
	public static string F(FormattableString s) => s.ToString(_format);

	private static readonly Regex XamlText = new(@"(?<![\w.])(Text|Content|Title|ToolTip|AutomationProperties\.Name)=""([^""{&][^""]*)""");

	/// <summary>Übersetzt die sichtbaren Attribute eines Fensters.</summary>
	public static string Xaml(string xaml) => !Englisch ? xaml : XamlText.Replace(xaml, m => $"{m.Groups[1].Value}=\"{System.Security.SecurityElement.Escape(TName(m.Groups[2].Value))}\"");

	/// <summary>Prüft den Quelltext gegen die Tabelle: fehlende, überzählige und nicht übersetzbare Texte. Ergebnis = Zahl der Fehler.</summary>
	public static int Pruefe(string ordner, string bericht)
	{
		List<string> f = new(); HashSet<string> benutzt = new() { "Automatisch" };
		static string Klar(string s) => s.Replace("\\n", "\n").Replace("\\\"", "\"").Replace("\\\\", "\\");
		Regex aufruf = new(@"(?<![\w.])(T|N)\(""((?:[^""\\]|\\.)*)"""), literal = new(@"""((?:[^""\\]|\\.)*)""");
		Regex deutsch = new(@"[äöüÄÖÜß„“]|\b(der|die|das|den|nicht|und|oder|kein|keine|auf|von|mit|wird|wieder|nach|noch|bis)\b");
		foreach (string datei in Directory.GetFiles(ordner, "*.cs"))
		{
			string name = Path.GetFileName(datei), text = File.ReadAllText(datei); if (name is "Sprachen.cs" or "Englisch.cs") continue;
			foreach (Match m in XamlText.Matches(text)) benutzt.Add(m.Groups[2].Value);
			text = Regex.Replace(text, "\"\"\".*?\"\"\"", "", RegexOptions.Singleline); text = Regex.Replace(text, @"(?m)(^|\s)//.*$", "");
			foreach (Match m in aufruf.Matches(text)) benutzt.Add(Klar(m.Groups[2].Value));
			foreach (Match m in Regex.Matches(text, @"(?<![\w.])[TN]\((?!"")[^\n]{0,60}")) f.Add($"{name}: Schlüssel ist kein Literal: {m.Value}");
			foreach (Match m in literal.Matches(aufruf.Replace(text, ""))) if (deutsch.IsMatch(m.Groups[1].Value)) f.Add($"{name}: Text ohne T(): {m.Value}");
		}
		foreach (string s in benutzt.Where(s => !Texte.Englisch.ContainsKey(s))) f.Add("Übersetzung fehlt: " + s);
		foreach (string s in Texte.Englisch.Keys.Where(s => !benutzt.Contains(s))) f.Add("Übersetzung unbenutzt: " + s);
		static string Platz(string s) => string.Join(",", Regex.Matches(s, @"\{(\d+)").Select(m => m.Groups[1].Value).Distinct().Order());
		foreach (var (d, e) in Texte.Englisch) if (Platz(d) != Platz(e)) f.Add($"Platzhalter verschieden: {d}");

		int fehler = f.Count; f.Add(fehler == 0 ? $"ALLES OK, {benutzt.Count} Texte" : $"{fehler} FEHLER"); File.WriteAllLines(bericht, f); return fehler;
	}
}
