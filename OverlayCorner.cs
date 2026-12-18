using System.Text.Json.Serialization;

namespace FpsViewer;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OverlayCorner
{
	TopLeft,
	TopRight,
	BottomLeft,
	BottomRight
}
