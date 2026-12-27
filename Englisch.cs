using System.Collections.Generic;

namespace FpsViewer;

/// <summary>Englische Texte: links der deutsche Text aus dem Quelltext, rechts die Übersetzung. Prüfen mit --sprachtest.</summary>
public static class Texte
{
	public static readonly Dictionary<string, string> Englisch = new()
	{
		// Infobereich
		["Overlay anzeigen"] = "Show overlay",
		["Nur bei Spielen anzeigen"] = "Show only in games",
		["Einstellungen…"] = "Settings…",
		["Beenden"] = "Exit",
		["FPS Viewer (App-FPS)"] = "FPS Viewer (app FPS)",
		["FPS Viewer (ohne Adminrechte: nur Bildänderungen)"] = "FPS Viewer (no admin rights: screen changes only)",

		// Einstellungsfenster
		["FPS Viewer – Einstellungen"] = "FPS Viewer – Settings",
		["FPS Viewer"] = "FPS Viewer",
		["Änderungen siehst du sofort am Overlay"] = "Changes show on the overlay right away",
		["ANZEIGE"] = "DISPLAY",
		["Farbe"] = "Color",
		["Schriftgröße"] = "Font size",
		["Transparenz"] = "Transparency",
		["Position"] = "Position",
		["Oben links"] = "Top left",
		["Oben rechts"] = "Top right",
		["Unten links"] = "Bottom left",
		["Unten rechts"] = "Bottom right",
		["{0} %"] = "{0}%",
		["HINTERGRUND"] = "BACKGROUND",
		["Hintergrund anzeigen"] = "Show background",
		["AUTOMATIK"] = "AUTOMATIC DISPLAY",
		["Aus: Das Overlay ist immer zu sehen"] = "Off: the overlay is always visible",
		["Ausgeschlossene Prozesse"] = "Excluded processes",
		["Bei diesen Programmen erscheint kein Overlay"] = "The overlay doesn't appear for these programs",
		["Noch keine Prozesse ausgeschlossen"] = "No processes excluded yet",
		["Prozessname, z. B. brave oder brave.exe"] = "Process name, e.g. brave or brave.exe",
		["Hinzufügen"] = "Add",
		["Entfernen"] = "Remove",
		["ALLGEMEIN"] = "GENERAL",
		["Sprache / Language"] = "Sprache / Language",
		["Automatisch"] = "Automatic",
		["Abbrechen"] = "Cancel",
		["Speichern"] = "Save",
		["Element fehlt im Fenster: {0}"] = "Element missing in window: {0}",

		// Farben
		["Schwarz"] = "Black",
		["Weiß"] = "White",
		["Grau"] = "Gray",
		["Dunkelgrau"] = "Dark gray",
		["Rot"] = "Red",
		["Orange"] = "Orange",
		["Gelb"] = "Yellow",
		["Grün"] = "Green",
		["Türkis"] = "Turquoise",
		["Himmelblau"] = "Sky blue",
		["Blau"] = "Blue",
		["Lila"] = "Purple",
		["Magenta"] = "Magenta",
		["Pink"] = "Pink",
		["Braun"] = "Brown",
		["Gold"] = "Gold",
		["Silber"] = "Silver",
	};
}
