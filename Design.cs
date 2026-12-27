using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;
using Microsoft.Win32;

namespace FpsViewer;

/// <summary>
/// Gemeinsames Aussehen der Fenster: Farben für hell und dunkel sowie die Stile für Knöpfe, Schalter,
/// Regler, Auswahlfelder und Karten. Dieselbe Gestaltung wie beim Werkzeug UAC-Frei.
/// </summary>
public static class Design
{
	/// <summary>Nur für Prüfungen: erzwingt hell (false) oder dunkel (true) statt der Windows-Einstellung.</summary>
	public static bool? Erzwungen { get; set; }

	public static bool Dunkel => Erzwungen ?? WindowsIstDunkel();

	private static bool WindowsIstDunkel()
	{
		try
		{
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
			return key?.GetValue("AppsUseLightTheme") is int wert && wert == 0;
		}
		catch
		{
			return false;
		}
	}

	private static readonly Dictionary<string, string> DunkleFarben = new()
	{
		["Bg"] = "#18181B", ["Flaeche"] = "#232328", ["FlaecheHover"] = "#2C2C33", ["Rand"] = "#36363E",
		["Text"] = "#F4F4F5", ["Gedaempft"] = "#A1A1AA",
		["Akzent"] = "#4C8DF6", ["AkzentHover"] = "#6AA1F8", ["AkzentText"] = "#FFFFFF", ["Auswahl"] = "#1F2C44",
		["Rollbalken"] = "#4A4A54"
	};

	private static readonly Dictionary<string, string> HelleFarben = new()
	{
		["Bg"] = "#F4F5F7", ["Flaeche"] = "#FFFFFF", ["FlaecheHover"] = "#F0F2F6", ["Rand"] = "#DDE0E6",
		["Text"] = "#18181B", ["Gedaempft"] = "#6B7280",
		["Akzent"] = "#2563EB", ["AkzentHover"] = "#1D4FD8", ["AkzentText"] = "#FFFFFF", ["Auswahl"] = "#E8EFFD",
		["Rollbalken"] = "#C3C7CF"
	};

	/// <summary>Farbwert (#RRGGBB) aus der aktuellen Palette, z. B. Farbe("Akzent").</summary>
	public static string Farbe(string name) => (Dunkel ? DunkleFarben : HelleFarben)[name];

	public static System.Drawing.Color ZeichenFarbe(string name) => System.Drawing.ColorTranslator.FromHtml(Farbe(name));

	private const string Kopf = """
		xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
		xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
		FontFamily="Segoe UI Variable Text, Segoe UI" FontSize="13.5" UseLayoutRounding="True"
		""";

	/// <summary>
	/// Baut ein Fenster aus XAML. {{Kopf}} und {{Ressourcen}} werden eingesetzt, die Titelleiste folgt dem Design.
	/// </summary>
	public static Window LadeFenster(string xaml)
	{
		// Ohne Grafikkarte zeichnen. Mit ihr übersetzt WPF beim Zeigen und Schließen Shader, und der
		// Shader-Compiler öffnet dabei jedes Mal die EXE: bei der großen Einzeldatei-EXE dauert das je rund
		// zwei Sekunden, das Fenster hing dadurch 15 bis 45 Sekunden. Für diese kleinen Fenster reicht die
		// Software-Darstellung völlig.
		System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
		string ressourcen = Ressourcen;
		foreach (KeyValuePair<string, string> f in Dunkel ? DunkleFarben : HelleFarben)
		{
			ressourcen = ressourcen.Replace("{{" + f.Key + "}}", f.Value);
		}
		Window fenster = (Window)XamlReader.Parse(Sprachen.Xaml(xaml).Replace("{{Kopf}}", Kopf).Replace("{{Ressourcen}}", ressourcen));
		bool dunkel = Dunkel;
		fenster.SourceInitialized += delegate
		{
			try
			{
				int an = dunkel ? 1 : 0;
				// DWMWA_USE_IMMERSIVE_DARK_MODE = 20
				DwmSetWindowAttribute(new WindowInteropHelper(fenster).Handle, 20, ref an, 4);
			}
			catch
			{
			}
		};
		return fenster;
	}

	/// <summary>Runde Ecken für rahmenlose Fenster wie das Tray-Menü (DWMWA_WINDOW_CORNER_PREFERENCE = 33, rund = 2).</summary>
	public static void RundeEcken(IntPtr fenster)
	{
		try
		{
			int rund = 2;
			DwmSetWindowAttribute(fenster, 33, ref rund, 4);
		}
		catch
		{
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribut, ref int wert, int groesse);

	private const string Ressourcen = """
		<SolidColorBrush x:Key="Bg" Color="{{Bg}}"/>
		<SolidColorBrush x:Key="Flaeche" Color="{{Flaeche}}"/>
		<SolidColorBrush x:Key="FlaecheHover" Color="{{FlaecheHover}}"/>
		<SolidColorBrush x:Key="Rand" Color="{{Rand}}"/>
		<SolidColorBrush x:Key="Text" Color="{{Text}}"/>
		<SolidColorBrush x:Key="Gedaempft" Color="{{Gedaempft}}"/>
		<SolidColorBrush x:Key="Akzent" Color="{{Akzent}}"/>
		<SolidColorBrush x:Key="AkzentHover" Color="{{AkzentHover}}"/>
		<SolidColorBrush x:Key="AkzentText" Color="{{AkzentText}}"/>
		<SolidColorBrush x:Key="Auswahl" Color="{{Auswahl}}"/>
		<SolidColorBrush x:Key="Rollbalken" Color="{{Rollbalken}}"/>
		<FontFamily x:Key="Symbole">Segoe Fluent Icons, Segoe MDL2 Assets</FontFamily>

		<!-- Knöpfe -->
		<Style x:Key="Knopf" TargetType="Button">
			<Setter Property="Foreground" Value="{StaticResource Text}"/>
			<Setter Property="Background" Value="{StaticResource Flaeche}"/>
			<Setter Property="BorderBrush" Value="{StaticResource Rand}"/>
			<Setter Property="BorderThickness" Value="1"/>
			<Setter Property="Padding" Value="14,0"/>
			<Setter Property="Height" Value="36"/>
			<Setter Property="Cursor" Value="Hand"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="Button">
						<Border x:Name="R" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
								BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="8">
							<ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" Margin="{TemplateBinding Padding}"/>
						</Border>
						<ControlTemplate.Triggers>
							<Trigger Property="IsMouseOver" Value="True">
								<Setter TargetName="R" Property="Background" Value="{StaticResource FlaecheHover}"/>
							</Trigger>
							<Trigger Property="IsKeyboardFocused" Value="True">
								<Setter TargetName="R" Property="BorderBrush" Value="{StaticResource Akzent}"/>
							</Trigger>
							<Trigger Property="IsPressed" Value="True">
								<Setter TargetName="R" Property="Opacity" Value="0.75"/>
							</Trigger>
							<Trigger Property="IsEnabled" Value="False">
								<Setter Property="Opacity" Value="0.4"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>

		<Style x:Key="KnopfHaupt" TargetType="Button">
			<Setter Property="Foreground" Value="{StaticResource AkzentText}"/>
			<Setter Property="Background" Value="{StaticResource Akzent}"/>
			<Setter Property="Padding" Value="18,0"/>
			<Setter Property="Height" Value="38"/>
			<Setter Property="FontWeight" Value="SemiBold"/>
			<Setter Property="Cursor" Value="Hand"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="Button">
						<Border x:Name="R" Background="{TemplateBinding Background}" CornerRadius="8"
								BorderThickness="2" BorderBrush="Transparent">
							<ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" Margin="{TemplateBinding Padding}"/>
						</Border>
						<ControlTemplate.Triggers>
							<Trigger Property="IsMouseOver" Value="True">
								<Setter TargetName="R" Property="Background" Value="{StaticResource AkzentHover}"/>
							</Trigger>
							<Trigger Property="IsKeyboardFocused" Value="True">
								<Setter TargetName="R" Property="BorderBrush" Value="{StaticResource AkzentHover}"/>
							</Trigger>
							<Trigger Property="IsPressed" Value="True">
								<Setter TargetName="R" Property="Opacity" Value="0.8"/>
							</Trigger>
							<Trigger Property="IsEnabled" Value="False">
								<Setter Property="Opacity" Value="0.4"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>

		<!-- Karte und Abschnittsüberschrift -->
		<Style x:Key="Kasten" TargetType="Border">
			<Setter Property="Background" Value="{StaticResource Flaeche}"/>
			<Setter Property="BorderBrush" Value="{StaticResource Rand}"/>
			<Setter Property="BorderThickness" Value="1"/>
			<Setter Property="CornerRadius" Value="10"/>
			<Setter Property="Padding" Value="16,8"/>
		</Style>
		<Style x:Key="Abschnitt" TargetType="TextBlock">
			<Setter Property="FontSize" Value="11"/>
			<Setter Property="FontWeight" Value="SemiBold"/>
			<Setter Property="Foreground" Value="{StaticResource Gedaempft}"/>
			<Setter Property="Margin" Value="2,16,0,6"/>
		</Style>
		<Style x:Key="Wert" TargetType="TextBlock">
			<Setter Property="Foreground" Value="{StaticResource Gedaempft}"/>
			<Setter Property="HorizontalAlignment" Value="Right"/>
			<Setter Property="VerticalAlignment" Value="Center"/>
		</Style>

		<!-- Rollbalken -->
		<Style x:Key="Greifer" TargetType="Thumb">
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="Thumb">
						<Border Background="{StaticResource Rollbalken}" CornerRadius="3"/>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>
		<Style TargetType="ScrollBar">
			<Setter Property="Width" Value="10"/>
			<Setter Property="MinWidth" Value="10"/>
			<Setter Property="Background" Value="Transparent"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="ScrollBar">
						<Grid Background="Transparent">
							<Track x:Name="PART_Track" IsDirectionReversed="True">
								<Track.Thumb>
									<Thumb Style="{StaticResource Greifer}" Margin="2,0"/>
								</Track.Thumb>
							</Track>
						</Grid>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>

		<Style TargetType="ToolTip">
			<Setter Property="Background" Value="{StaticResource Flaeche}"/>
			<Setter Property="Foreground" Value="{StaticResource Text}"/>
			<Setter Property="BorderBrush" Value="{StaticResource Rand}"/>
			<Setter Property="Padding" Value="10,6"/>
		</Style>

		<!-- Schalter (CheckBox): Beschriftung links, Schalter rechts -->
		<Style x:Key="Schalter" TargetType="CheckBox">
			<Setter Property="Foreground" Value="{StaticResource Text}"/>
			<Setter Property="Cursor" Value="Hand"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="CheckBox">
						<Grid Background="Transparent">
							<Grid.ColumnDefinitions><ColumnDefinition Width="*"/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
							<ContentPresenter VerticalAlignment="Center"/>
							<Border x:Name="Bahn" Grid.Column="1" Width="42" Height="22" CornerRadius="11" Margin="14,0,0,0"
									Background="{StaticResource Bg}" BorderBrush="{StaticResource Gedaempft}" BorderThickness="1" VerticalAlignment="Center">
								<Ellipse x:Name="Punkt" Width="12" Height="12" Fill="{StaticResource Gedaempft}" HorizontalAlignment="Left" Margin="4,0"/>
							</Border>
						</Grid>
						<ControlTemplate.Triggers>
							<Trigger Property="IsChecked" Value="True">
								<Setter TargetName="Bahn" Property="Background" Value="{StaticResource Akzent}"/>
								<Setter TargetName="Bahn" Property="BorderBrush" Value="{StaticResource Akzent}"/>
								<Setter TargetName="Punkt" Property="Fill" Value="{StaticResource AkzentText}"/>
								<Setter TargetName="Punkt" Property="HorizontalAlignment" Value="Right"/>
							</Trigger>
							<Trigger Property="IsKeyboardFocused" Value="True">
								<Setter TargetName="Bahn" Property="BorderBrush" Value="{StaticResource AkzentHover}"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>

		<!-- Schieberegler -->
		<Style x:Key="ReglerSpur" TargetType="RepeatButton">
			<Setter Property="Focusable" Value="False"/>
			<Setter Property="IsTabStop" Value="False"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="RepeatButton">
						<Border Background="Transparent" Height="22">
							<Border Height="4" CornerRadius="2" Background="{TemplateBinding Background}" VerticalAlignment="Center"/>
						</Border>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>
		<Style x:Key="ReglerGriff" TargetType="Thumb">
			<Setter Property="Cursor" Value="Hand"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="Thumb">
						<Grid Width="18" Height="18">
							<Ellipse Fill="{StaticResource Akzent}"/>
							<Ellipse x:Name="Kern" Fill="{StaticResource AkzentText}" Width="8" Height="8"/>
						</Grid>
						<ControlTemplate.Triggers>
							<Trigger Property="IsMouseOver" Value="True">
								<Setter TargetName="Kern" Property="Width" Value="10"/>
								<Setter TargetName="Kern" Property="Height" Value="10"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>
		<Style x:Key="Regler" TargetType="Slider">
			<Setter Property="IsMoveToPointEnabled" Value="True"/>
			<Setter Property="IsSnapToTickEnabled" Value="True"/>
			<Setter Property="TickFrequency" Value="1"/>
			<Setter Property="SmallChange" Value="1"/>
			<Setter Property="VerticalAlignment" Value="Center"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="Slider">
						<Grid Height="22" Background="Transparent">
							<Track x:Name="PART_Track">
								<Track.DecreaseRepeatButton>
									<RepeatButton Command="Slider.DecreaseLarge" Style="{StaticResource ReglerSpur}" Background="{StaticResource Akzent}"/>
								</Track.DecreaseRepeatButton>
								<Track.IncreaseRepeatButton>
									<RepeatButton Command="Slider.IncreaseLarge" Style="{StaticResource ReglerSpur}" Background="{StaticResource Rand}"/>
								</Track.IncreaseRepeatButton>
								<Track.Thumb>
									<Thumb Style="{StaticResource ReglerGriff}"/>
								</Track.Thumb>
							</Track>
						</Grid>
						<ControlTemplate.Triggers>
							<Trigger Property="IsEnabled" Value="False">
								<Setter Property="Opacity" Value="0.4"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>

		<!-- Auswahlfeld (ComboBox) -->
		<Style x:Key="AuswahlEintrag" TargetType="ComboBoxItem">
			<Setter Property="Foreground" Value="{StaticResource Text}"/>
			<Setter Property="Padding" Value="10,7"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="ComboBoxItem">
						<Border x:Name="R" Background="Transparent" CornerRadius="6" Padding="{TemplateBinding Padding}" Margin="0,1">
							<ContentPresenter/>
						</Border>
						<ControlTemplate.Triggers>
							<Trigger Property="IsSelected" Value="True">
								<Setter TargetName="R" Property="Background" Value="{StaticResource Auswahl}"/>
							</Trigger>
							<Trigger Property="IsHighlighted" Value="True">
								<Setter TargetName="R" Property="Background" Value="{StaticResource FlaecheHover}"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>
		<Style x:Key="Auswahlfeld" TargetType="ComboBox">
			<Setter Property="Foreground" Value="{StaticResource Text}"/>
			<Setter Property="Height" Value="36"/>
			<Setter Property="MaxDropDownHeight" Value="336"/>
			<Setter Property="ItemContainerStyle" Value="{StaticResource AuswahlEintrag}"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="ScrollViewer.CanContentScroll" Value="False"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="ComboBox">
						<Grid>
							<ToggleButton x:Name="Knopf" Focusable="False" ClickMode="Press" Cursor="Hand"
										  IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
								<ToggleButton.Template>
									<ControlTemplate TargetType="ToggleButton">
										<Border x:Name="R" Background="{StaticResource Bg}" BorderBrush="{StaticResource Rand}" BorderThickness="1" CornerRadius="8">
											<TextBlock Text="&#xE70D;" FontFamily="{StaticResource Symbole}" FontSize="11" Foreground="{StaticResource Gedaempft}"
													   HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,1,12,0"/>
										</Border>
										<ControlTemplate.Triggers>
											<Trigger Property="IsMouseOver" Value="True">
												<Setter TargetName="R" Property="Background" Value="{StaticResource FlaecheHover}"/>
											</Trigger>
											<Trigger Property="IsChecked" Value="True">
												<Setter TargetName="R" Property="BorderBrush" Value="{StaticResource Akzent}"/>
											</Trigger>
										</ControlTemplate.Triggers>
									</ControlTemplate>
								</ToggleButton.Template>
							</ToggleButton>
							<ContentPresenter IsHitTestVisible="False" Margin="12,0,34,0" VerticalAlignment="Center" HorizontalAlignment="Left"
											  Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
							<Popup x:Name="PART_Popup" Placement="Bottom" VerticalOffset="4" AllowsTransparency="True" Focusable="False" PopupAnimation="Fade"
								   IsOpen="{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}}">
								<Border Background="{StaticResource Flaeche}" BorderBrush="{StaticResource Rand}" BorderThickness="1" CornerRadius="10" Padding="5"
										MinWidth="{TemplateBinding ActualWidth}" MaxHeight="{TemplateBinding MaxDropDownHeight}">
									<ScrollViewer VerticalScrollBarVisibility="Auto">
										<ItemsPresenter/>
									</ScrollViewer>
								</Border>
							</Popup>
						</Grid>
						<ControlTemplate.Triggers>
							<Trigger Property="IsEnabled" Value="False">
								<Setter Property="Opacity" Value="0.4"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>

		<!-- Eingabefeld -->
		<Style x:Key="Eingabe" TargetType="TextBox">
			<Setter Property="Foreground" Value="{StaticResource Text}"/>
			<Setter Property="CaretBrush" Value="{StaticResource Text}"/>
			<Setter Property="SelectionBrush" Value="{StaticResource Akzent}"/>
			<Setter Property="Height" Value="36"/>
			<Setter Property="Padding" Value="10,0"/>
			<Setter Property="VerticalContentAlignment" Value="Center"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="TextBox">
						<Border x:Name="R" Background="{StaticResource Bg}" BorderBrush="{StaticResource Rand}" BorderThickness="1" CornerRadius="8">
							<ScrollViewer x:Name="PART_ContentHost" Margin="{TemplateBinding Padding}" VerticalAlignment="Center"/>
						</Border>
						<ControlTemplate.Triggers>
							<Trigger Property="IsKeyboardFocused" Value="True">
								<Setter TargetName="R" Property="BorderBrush" Value="{StaticResource Akzent}"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>

		<!-- Kleiner runder Knopf nur mit Symbol (Entfernen in der Prozessliste) -->
		<Style x:Key="KnopfKlein" TargetType="Button">
			<Setter Property="Foreground" Value="{StaticResource Gedaempft}"/>
			<Setter Property="Width" Value="20"/>
			<Setter Property="Height" Value="20"/>
			<Setter Property="Cursor" Value="Hand"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="Button">
						<Border x:Name="R" Background="Transparent" CornerRadius="10">
							<TextBlock Text="&#xE711;" FontFamily="{StaticResource Symbole}" FontSize="9" Foreground="{TemplateBinding Foreground}"
									   HorizontalAlignment="Center" VerticalAlignment="Center"/>
						</Border>
						<ControlTemplate.Triggers>
							<Trigger Property="IsMouseOver" Value="True">
								<Setter TargetName="R" Property="Background" Value="{StaticResource Rand}"/>
								<Setter Property="Foreground" Value="{StaticResource Text}"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>

		<!-- Ecke im Positionswähler -->
		<Style x:Key="Ecke" TargetType="RadioButton">
			<Setter Property="Cursor" Value="Hand"/>
			<Setter Property="FocusVisualStyle" Value="{x:Null}"/>
			<Setter Property="Template">
				<Setter.Value>
					<ControlTemplate TargetType="RadioButton">
						<Border Background="Transparent" Padding="6,5">
							<Border x:Name="P" Width="24" Height="12" CornerRadius="3" Background="{StaticResource Rand}"/>
						</Border>
						<ControlTemplate.Triggers>
							<Trigger Property="IsMouseOver" Value="True">
								<Setter TargetName="P" Property="Background" Value="{StaticResource Gedaempft}"/>
							</Trigger>
							<Trigger Property="IsKeyboardFocused" Value="True">
								<Setter TargetName="P" Property="Background" Value="{StaticResource Gedaempft}"/>
							</Trigger>
							<Trigger Property="IsChecked" Value="True">
								<Setter TargetName="P" Property="Background" Value="{StaticResource Akzent}"/>
							</Trigger>
						</ControlTemplate.Triggers>
					</ControlTemplate>
				</Setter.Value>
			</Setter>
		</Style>
		""";
}
