using System.Drawing;

namespace FpsViewer;

public static class StandardColors
{
	/// <summary>Der deutsche Name steht auch in der Einstellungsdatei und bleibt dort immer deutsch; angezeigt wird TName(Name).</summary>
	public static readonly (string Name, Color Color)[] List = new(string, Color)[17]
	{
		(N("Schwarz"), Color.Black),
		(N("Weiß"), Color.White),
		(N("Grau"), Color.Gray),
		(N("Dunkelgrau"), Color.DimGray),
		(N("Rot"), Color.Red),
		(N("Orange"), Color.Orange),
		(N("Gelb"), Color.Yellow),
		(N("Grün"), Color.Lime),
		(N("Türkis"), Color.Cyan),
		(N("Himmelblau"), Color.DeepSkyBlue),
		(N("Blau"), Color.Blue),
		(N("Lila"), Color.Violet),
		(N("Magenta"), Color.Magenta),
		(N("Pink"), Color.Pink),
		(N("Braun"), Color.Peru),
		(N("Gold"), Color.Gold),
		(N("Silber"), Color.Silver)
	};

	public static Color Get(string name)
	{
		(string, Color)[] list = List;
		for (int i = 0; i < list.Length; i++)
		{
			(string, Color) tuple = list[i];
			if (tuple.Item1 == name)
			{
				return tuple.Item2;
			}
		}
		return Color.Lime;
	}
}
