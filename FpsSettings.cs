using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.Json;

namespace FpsViewer;

public sealed class FpsSettings
{
	public string FpsColorName { get; set; } = N("Grün");

	public string BgColorName { get; set; } = N("Schwarz");

	public bool ShowBackground { get; set; }

	public int BgTransparency { get; set; } = 20;

	public int TextTransparency { get; set; }

	public bool AutoDetect { get; set; } = true;

	public List<string> ExcludedProcesses { get; set; } = new List<string> { "brave" };

	public int FontSize { get; set; } = 24;

	public OverlayCorner Corner { get; set; } = OverlayCorner.TopRight;

	/// <summary>auto, de oder en.</summary>
	public string Sprache { get; set; } = "auto";

	public Color FpsColor => StandardColors.Get(FpsColorName);

	public Color BgColor => StandardColors.Get(BgColorName);

	/// <summary>Nur für Prüfungen: anderer Ablageordner, damit die echten Einstellungen unberührt bleiben.</summary>
	public static string? TestOrdner { get; set; }

	public static string SettingsDir => TestOrdner ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FpsViewer");

	public static string SettingsPath => Path.Combine(SettingsDir, "settings.json");

	public static FpsSettings Load()
	{
		FpsSettings einstellungen = Lies();
		Sprachen.Waehle(einstellungen.Sprache);
		return einstellungen;
	}

	private static FpsSettings Lies()
	{
		try
		{
			if (File.Exists(SettingsPath))
			{
				return JsonSerializer.Deserialize<FpsSettings>(File.ReadAllText(SettingsPath)) ?? new FpsSettings();
			}
		}
		catch
		{
		}
		return new FpsSettings();
	}

	public void Save()
	{
		try
		{
			Directory.CreateDirectory(SettingsDir);
			File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch
		{
		}
	}
}
