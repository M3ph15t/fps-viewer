using System.Drawing;

namespace FpsViewer;

public static class StandardColors
{
	public static readonly (string Name, Color Color)[] List = new(string, Color)[17]
	{
		("Schwarz", Color.Black),
		("Weiß", Color.White),
		("Grau", Color.Gray),
		("Dunkelgrau", Color.DimGray),
		("Rot", Color.Red),
		("Orange", Color.Orange),
		("Gelb", Color.Yellow),
		("Grün", Color.Lime),
		("Türkis", Color.Cyan),
		("Himmelblau", Color.DeepSkyBlue),
		("Blau", Color.Blue),
		("Lila", Color.Violet),
		("Magenta", Color.Magenta),
		("Pink", Color.Pink),
		("Braun", Color.Peru),
		("Gold", Color.Gold),
		("Silber", Color.Silver)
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
