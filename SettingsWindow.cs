using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FpsViewer;

/// <summary>Eine Farbe in den Auswahlfeldern: Name aus StandardColors und der Pinsel für den Farbpunkt.</summary>
public sealed class Farbwahl
{
	public string Name { get; }

	public string Anzeige => TName(Name);

	public Brush Pinsel { get; }

	public Farbwahl(string name, System.Drawing.Color farbe)
	{
		Name = name;
		SolidColorBrush pinsel = new SolidColorBrush(Color.FromRgb(farbe.R, farbe.G, farbe.B));
		pinsel.Freeze();
		Pinsel = pinsel;
	}
}

/// <summary>
/// Einstellungsfenster. Änderungen wirken sofort als Vorschau auf das Overlay; gespeichert wird erst mit
/// „Speichern“, „Abbrechen“ stellt den gespeicherten Stand wieder her.
/// </summary>
public sealed class SettingsWindow
{
	private const string Xaml = """
		<Window {{Kopf}} Title="FPS Viewer – Einstellungen" Width="480" SizeToContent="Height" ResizeMode="NoResize"
				WindowStartupLocation="CenterScreen" Background="{DynamicResource Bg}" Foreground="{DynamicResource Text}">
			<Window.Resources>
				{{Ressourcen}}
				<DataTemplate x:Key="FarbVorlage">
					<StackPanel Orientation="Horizontal">
						<Ellipse Width="14" Height="14" Fill="{Binding Pinsel}" Stroke="{StaticResource Rand}" StrokeThickness="1"
								 Margin="0,0,10,0" VerticalAlignment="Center"/>
						<TextBlock Text="{Binding Anzeige}" VerticalAlignment="Center"/>
					</StackPanel>
				</DataTemplate>
				<DataTemplate x:Key="ProzessVorlage">
					<Border Background="{StaticResource Bg}" BorderBrush="{StaticResource Rand}" BorderThickness="1" CornerRadius="13"
							Padding="11,2,4,2" Margin="0,0,6,6">
						<StackPanel Orientation="Horizontal">
							<TextBlock Text="{Binding}" VerticalAlignment="Center" Margin="0,0,4,1"/>
							<Button Style="{StaticResource KnopfKlein}" ToolTip="Entfernen"/>
						</StackPanel>
					</Border>
				</DataTemplate>
			</Window.Resources>

			<Grid Background="{StaticResource Bg}">
				<Grid Margin="22,20,22,18">
					<Grid.RowDefinitions>
						<RowDefinition Height="Auto"/><RowDefinition Height="*"/><RowDefinition Height="Auto"/>
					</Grid.RowDefinitions>

					<!-- Kopf -->
					<Grid>
						<Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
						<Image x:Name="KopfBild" Width="40" Height="40" Margin="0,0,14,0" VerticalAlignment="Center"
							   RenderOptions.BitmapScalingMode="HighQuality"/>
						<StackPanel Grid.Column="1" VerticalAlignment="Center">
							<TextBlock Text="FPS Viewer" FontFamily="Segoe UI Variable Display, Segoe UI" FontSize="21" FontWeight="SemiBold"/>
							<TextBlock Text="Änderungen siehst du sofort am Overlay" Foreground="{StaticResource Gedaempft}" Margin="0,1,0,0"/>
						</StackPanel>
					</Grid>

					<ScrollViewer Grid.Row="1" VerticalScrollBarVisibility="Auto" Margin="0,4,0,0">
						<StackPanel>

							<!-- Anzeige -->
							<TextBlock Text="ANZEIGE" Style="{StaticResource Abschnitt}"/>
							<Border Style="{StaticResource Kasten}">
								<StackPanel>
									<Grid Margin="0,7">
										<Grid.ColumnDefinitions><ColumnDefinition Width="140"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
										<TextBlock Text="Farbe" VerticalAlignment="Center"/>
										<ComboBox x:Name="FpsFarbe" Grid.Column="1" Style="{StaticResource Auswahlfeld}" ItemTemplate="{StaticResource FarbVorlage}"/>
									</Grid>
									<Grid Margin="0,7">
										<Grid.ColumnDefinitions><ColumnDefinition Width="140"/><ColumnDefinition Width="*"/><ColumnDefinition Width="52"/></Grid.ColumnDefinitions>
										<TextBlock Text="Schriftgröße" VerticalAlignment="Center"/>
										<Slider x:Name="Schrift" Grid.Column="1" Style="{StaticResource Regler}" Minimum="12" Maximum="36" LargeChange="2"/>
										<TextBlock x:Name="SchriftWert" Grid.Column="2" Style="{StaticResource Wert}"/>
									</Grid>
									<Grid Margin="0,7">
										<Grid.ColumnDefinitions><ColumnDefinition Width="140"/><ColumnDefinition Width="*"/><ColumnDefinition Width="52"/></Grid.ColumnDefinitions>
										<TextBlock Text="Transparenz" VerticalAlignment="Center"/>
										<Slider x:Name="TextTransparenz" Grid.Column="1" Style="{StaticResource Regler}" Minimum="0" Maximum="100" LargeChange="10"/>
										<TextBlock x:Name="TextTransparenzWert" Grid.Column="2" Style="{StaticResource Wert}"/>
									</Grid>
									<Grid Margin="0,7">
										<Grid.ColumnDefinitions><ColumnDefinition Width="140"/><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
										<TextBlock Text="Position" VerticalAlignment="Center"/>
										<Border Grid.Column="1" Width="116" Height="70" CornerRadius="8" BorderThickness="2"
												BorderBrush="{StaticResource Rand}" Background="{StaticResource Bg}">
											<Grid>
												<RadioButton x:Name="EckeOL" GroupName="Ecke" Style="{StaticResource Ecke}" ToolTip="Oben links"
															 HorizontalAlignment="Left" VerticalAlignment="Top"/>
												<RadioButton x:Name="EckeOR" GroupName="Ecke" Style="{StaticResource Ecke}" ToolTip="Oben rechts"
															 HorizontalAlignment="Right" VerticalAlignment="Top"/>
												<RadioButton x:Name="EckeUL" GroupName="Ecke" Style="{StaticResource Ecke}" ToolTip="Unten links"
															 HorizontalAlignment="Left" VerticalAlignment="Bottom"/>
												<RadioButton x:Name="EckeUR" GroupName="Ecke" Style="{StaticResource Ecke}" ToolTip="Unten rechts"
															 HorizontalAlignment="Right" VerticalAlignment="Bottom"/>
											</Grid>
										</Border>
										<TextBlock x:Name="EckeWert" Grid.Column="2" Foreground="{StaticResource Gedaempft}" VerticalAlignment="Center" Margin="14,0,0,0"/>
									</Grid>
								</StackPanel>
							</Border>

							<!-- Hintergrund -->
							<TextBlock Text="HINTERGRUND" Style="{StaticResource Abschnitt}"/>
							<Border Style="{StaticResource Kasten}">
								<StackPanel>
									<CheckBox x:Name="BgAn" Style="{StaticResource Schalter}" Margin="0,8" Content="Hintergrund anzeigen"/>
									<Grid Margin="0,7">
										<Grid.ColumnDefinitions><ColumnDefinition Width="140"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
										<TextBlock Text="Farbe" VerticalAlignment="Center"/>
										<ComboBox x:Name="BgFarbe" Grid.Column="1" Style="{StaticResource Auswahlfeld}" ItemTemplate="{StaticResource FarbVorlage}"/>
									</Grid>
									<Grid Margin="0,7">
										<Grid.ColumnDefinitions><ColumnDefinition Width="140"/><ColumnDefinition Width="*"/><ColumnDefinition Width="52"/></Grid.ColumnDefinitions>
										<TextBlock Text="Transparenz" VerticalAlignment="Center"/>
										<Slider x:Name="BgTransparenz" Grid.Column="1" Style="{StaticResource Regler}" Minimum="0" Maximum="100" LargeChange="10"/>
										<TextBlock x:Name="BgTransparenzWert" Grid.Column="2" Style="{StaticResource Wert}"/>
									</Grid>
								</StackPanel>
							</Border>

							<!-- Automatik -->
							<TextBlock Text="AUTOMATIK" Style="{StaticResource Abschnitt}"/>
							<Border Style="{StaticResource Kasten}">
								<StackPanel>
									<CheckBox x:Name="Auto" Style="{StaticResource Schalter}" Margin="0,8">
										<StackPanel>
											<TextBlock Text="Nur bei Spielen anzeigen"/>
											<TextBlock Text="Aus: Das Overlay ist immer zu sehen" Foreground="{StaticResource Gedaempft}" FontSize="12" Margin="0,2,0,0"/>
										</StackPanel>
									</CheckBox>
									<Border Height="1" Background="{StaticResource Rand}" Margin="0,6,0,0"/>
									<TextBlock Text="Ausgeschlossene Prozesse" Margin="0,12,0,0"/>
									<TextBlock Text="Bei diesen Programmen erscheint kein Overlay" Foreground="{StaticResource Gedaempft}" FontSize="12" Margin="0,2,0,10"/>
									<ItemsControl x:Name="Prozesse" ItemTemplate="{StaticResource ProzessVorlage}">
										<ItemsControl.ItemsPanel>
											<ItemsPanelTemplate><WrapPanel/></ItemsPanelTemplate>
										</ItemsControl.ItemsPanel>
									</ItemsControl>
									<TextBlock x:Name="ProzesseLeer" Text="Noch keine Prozesse ausgeschlossen" Foreground="{StaticResource Gedaempft}"
											   FontSize="12" Margin="0,0,0,8" Visibility="Collapsed"/>
									<Grid Margin="0,2,0,8">
										<Grid.ColumnDefinitions><ColumnDefinition Width="*"/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
										<TextBox x:Name="ProzessEingabe" Style="{StaticResource Eingabe}" ToolTip="Prozessname, z. B. brave oder brave.exe"/>
										<Button x:Name="BtnHinzu" Grid.Column="1" Style="{StaticResource Knopf}" Content="Hinzufügen" Margin="8,0,0,0"/>
									</Grid>
								</StackPanel>
							</Border>

							<!-- Sprache -->
							<TextBlock Text="ALLGEMEIN" Style="{StaticResource Abschnitt}"/>
							<Border Style="{StaticResource Kasten}">
								<Grid Margin="0,7">
									<Grid.ColumnDefinitions><ColumnDefinition Width="140"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
									<TextBlock Text="Sprache / Language" VerticalAlignment="Center"/>
									<ComboBox x:Name="Sprache" Grid.Column="1" Style="{StaticResource Auswahlfeld}" AutomationProperties.Name="Sprache / Language"/>
								</Grid>
							</Border>

						</StackPanel>
					</ScrollViewer>

					<!-- Knöpfe -->
					<StackPanel Grid.Row="2" Orientation="Horizontal" HorizontalAlignment="Right" Margin="0,18,0,0">
						<Button x:Name="BtnAbbrechen" Style="{StaticResource Knopf}" Content="Abbrechen" MinWidth="104" Height="38" IsCancel="True"/>
						<Button x:Name="BtnSpeichern" Style="{StaticResource KnopfHaupt}" Content="Speichern" MinWidth="104" Margin="8,0,0,0" IsDefault="True"/>
					</StackPanel>
				</Grid>
			</Grid>
		</Window>
		""";

	private static readonly string[] EckenNamen = { N("Oben links"), N("Oben rechts"), N("Unten links"), N("Unten rechts") };

	private readonly FpsSettings _settings;

	private readonly OverlayForm _overlay;

	private readonly ComboBox _fpsFarbe;

	private readonly ComboBox _bgFarbe;

	private readonly ComboBox _sprache;

	private readonly Slider _schrift;

	private readonly Slider _textTransparenz;

	private readonly Slider _bgTransparenz;

	private readonly TextBlock _schriftWert;

	private readonly TextBlock _textTransparenzWert;

	private readonly TextBlock _bgTransparenzWert;

	private readonly CheckBox _bgAn;

	private readonly CheckBox _auto;

	private readonly RadioButton[] _ecken;

	private readonly TextBlock _eckeWert;

	private readonly TextBox _prozessEingabe;

	private readonly TextBlock _prozesseLeer;

	private readonly ObservableCollection<string> _prozesse;

	private bool _gespeichert;

	/// <summary>Das eigentliche Fenster (für Prüfungen von außen erreichbar).</summary>
	public Window Fenster { get; }

	public SettingsWindow(FpsSettings settings, OverlayForm overlay)
	{
		_settings = settings;
		_overlay = overlay;
		Fenster = Design.LadeFenster(Xaml);
		Fenster.MaxHeight = Math.Max(480.0, SystemParameters.WorkArea.Height - 40.0);

		ImageSource? symbol = LadeSymbol();
		if (symbol != null)
		{
			Fenster.Icon = symbol;
			Hole<Image>("KopfBild").Source = symbol;
		}

		_fpsFarbe = Hole<ComboBox>("FpsFarbe");
		_bgFarbe = Hole<ComboBox>("BgFarbe");
		_sprache = Hole<ComboBox>("Sprache");
		_schrift = Hole<Slider>("Schrift");
		_textTransparenz = Hole<Slider>("TextTransparenz");
		_bgTransparenz = Hole<Slider>("BgTransparenz");
		_schriftWert = Hole<TextBlock>("SchriftWert");
		_textTransparenzWert = Hole<TextBlock>("TextTransparenzWert");
		_bgTransparenzWert = Hole<TextBlock>("BgTransparenzWert");
		_bgAn = Hole<CheckBox>("BgAn");
		_auto = Hole<CheckBox>("Auto");
		_ecken = new[] { Hole<RadioButton>("EckeOL"), Hole<RadioButton>("EckeOR"), Hole<RadioButton>("EckeUL"), Hole<RadioButton>("EckeUR") };
		_eckeWert = Hole<TextBlock>("EckeWert");
		_prozessEingabe = Hole<TextBox>("ProzessEingabe");
		_prozesseLeer = Hole<TextBlock>("ProzesseLeer");

		// --- Werte einsetzen (noch ohne Ereignisse, damit das Laden keine Vorschau auslöst)
		Farbwahl[] farben = StandardColors.List.Select(f => new Farbwahl(f.Name, f.Color)).ToArray();
		_fpsFarbe.ItemsSource = farben;
		_bgFarbe.ItemsSource = farben;
		_fpsFarbe.SelectedIndex = Math.Max(0, Array.FindIndex(farben, f => f.Name == _settings.FpsColorName));
		_bgFarbe.SelectedIndex = Math.Max(0, Array.FindIndex(farben, f => f.Name == _settings.BgColorName));
		_sprache.ItemsSource = Sprachen.Namen;
		_sprache.SelectedIndex = Math.Max(0, Array.IndexOf(Sprachen.Werte, Sprachen.Erzwungen ?? _settings.Sprache));
		_schrift.Value = Math.Clamp(_settings.FontSize, 12, 36);
		_textTransparenz.Value = Math.Clamp(_settings.TextTransparency, 0, 100);
		_bgTransparenz.Value = Math.Clamp(_settings.BgTransparency, 0, 100);
		_bgAn.IsChecked = _settings.ShowBackground;
		_auto.IsChecked = _settings.AutoDetect;
		_ecken[Math.Clamp((int)_settings.Corner, 0, 3)].IsChecked = true;
		_prozesse = new ObservableCollection<string>(_settings.ExcludedProcesses);
		ItemsControl liste = Hole<ItemsControl>("Prozesse");
		liste.ItemsSource = _prozesse;
		ZeigeWerte();
		ZeigeHintergrundAktiv();
		ZeigeProzesseLeer();

		// --- Ereignisse
		_fpsFarbe.SelectionChanged += delegate { Vorschau(); };
		_bgFarbe.SelectionChanged += delegate { Vorschau(); };
		_schrift.ValueChanged += delegate { ZeigeWerte(); Vorschau(); };
		_textTransparenz.ValueChanged += delegate { ZeigeWerte(); Vorschau(); };
		_bgTransparenz.ValueChanged += delegate { ZeigeWerte(); Vorschau(); };
		_bgAn.Checked += delegate { ZeigeHintergrundAktiv(); Vorschau(); };
		_bgAn.Unchecked += delegate { ZeigeHintergrundAktiv(); Vorschau(); };
		foreach (RadioButton ecke in _ecken)
		{
			ecke.Checked += delegate
			{
				ZeigeWerte();
				_overlay.SetCorner(GewaehlteEcke());
			};
		}

		// Das kleine x an einem Prozess: der Klick kommt als Ereignis des Knopfs in der Liste an
		liste.AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler(delegate(object _, RoutedEventArgs e)
		{
			if (e.OriginalSource is Button { DataContext: string name })
			{
				_prozesse.Remove(name);
				ZeigeProzesseLeer();
			}
		}));
		Hole<Button>("BtnHinzu").Click += delegate { FuegeProzessHinzu(); };
		_prozessEingabe.PreviewKeyDown += delegate(object _, KeyEventArgs e)
		{
			// Enter im Eingabefeld fügt hinzu, statt das Fenster zu speichern
			if (e.Key == Key.Return)
			{
				e.Handled = true;
				FuegeProzessHinzu();
			}
		};
		Hole<Button>("BtnSpeichern").Click += delegate { Speichere(); };
		Hole<Button>("BtnAbbrechen").Click += delegate { Fenster.Close(); };
		Fenster.Closed += delegate
		{
			if (!_gespeichert)
			{
				StelleGespeichertenStandHer();
			}
		};
	}

	public void ShowDialog()
	{
		Fenster.ShowDialog();
	}

	/// <summary>
	/// Baut das Fenster einmal unsichtbar auf und verwirft es wieder. Das erste Öffnen muss sonst erst WPF laden,
	/// die Stile übersetzen und den Render-Faden starten – in der Einzeldatei-EXE dauert das zwei bis vier
	/// Sekunden; danach geht es in einem Bruchteil.
	/// Muss im Hauptfaden laufen: WPF baut die Verbindung zum Render-Faden je Faden auf, ein Vorwärmen in einem
	/// eigenen Faden (am 06.12.2026 gemessen) bringt für das erste Öffnen nichts.
	/// </summary>
	public static void Vorwaermen(OverlayForm overlay)
	{
		try
		{
			SettingsWindow probe = new SettingsWindow(new FpsSettings(), overlay);
			probe._gespeichert = true; // beim Schließen nichts am Overlay zurückstellen
			new System.Windows.Interop.WindowInteropHelper(probe.Fenster).EnsureHandle();
			probe.Fenster.Measure(new Size(probe.Fenster.Width, double.PositiveInfinity));
			probe.Fenster.Arrange(new Rect(probe.Fenster.DesiredSize));
			probe.Fenster.UpdateLayout();
			probe.Fenster.Close();
		}
		catch
		{
			// Vorwärmen ist nur eine Beschleunigung – ein Fehler hier darf das Programm nicht stören
		}
	}

	/// <summary>Nur für Prüfungen: bildet das Fenster mit den gespeicherten Einstellungen ab, ohne es zu zeigen.</summary>
	public static void BildeAb(string datei)
	{
		using OverlayForm overlay = new OverlayForm();
		SettingsWindow fenster = new SettingsWindow(FpsSettings.Load(), overlay);
		FrameworkElement inhalt = (FrameworkElement)fenster.Fenster.Content;
		fenster.Fenster.MaxHeight = double.PositiveInfinity;
		fenster.Fenster.Content = null;
		Border rahmen = new Border { Resources = fenster.Fenster.Resources, Background = fenster.Fenster.Background, Child = inhalt, Width = 464 };
		System.Windows.Documents.TextElement.SetForeground(rahmen, fenster.Fenster.Foreground);
		System.Windows.Documents.TextElement.SetFontFamily(rahmen, fenster.Fenster.FontFamily);
		System.Windows.Documents.TextElement.SetFontSize(rahmen, fenster.Fenster.FontSize);
		rahmen.Measure(new Size(464, double.PositiveInfinity));
		rahmen.Arrange(new Rect(rahmen.DesiredSize));
		rahmen.UpdateLayout();
		RenderTargetBitmap bild = new RenderTargetBitmap(464, (int)rahmen.ActualHeight, 96, 96, PixelFormats.Pbgra32);
		bild.Render(rahmen);
		PngBitmapEncoder png = new PngBitmapEncoder();
		png.Frames.Add(BitmapFrame.Create(bild));
		using FileStream ziel = File.Create(datei);
		png.Save(ziel);
	}

	/// <summary>Holt das Fenster nach vorn (wenn die Einstellungen schon offen sind).</summary>
	public void Aktiviere()
	{
		if (Fenster.WindowState == WindowState.Minimized)
		{
			Fenster.WindowState = WindowState.Normal;
		}
		Fenster.Activate();
	}

	private TElement Hole<TElement>(string name) where TElement : class
	{
		return Fenster.FindName(name) as TElement ?? throw new InvalidOperationException(T("Element fehlt im Fenster: {0}", name));
	}

	private static ImageSource? LadeSymbol()
	{
		try
		{
			using Stream? strom = typeof(SettingsWindow).Assembly.GetManifestResourceStream("FpsViewer.ico");
			if (strom == null)
			{
				return null;
			}
			IconBitmapDecoder decoder = new IconBitmapDecoder(strom, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
			BitmapFrame bild = decoder.Frames.OrderByDescending(f => f.PixelWidth).First();
			bild.Freeze();
			return bild;
		}
		catch
		{
			return null;
		}
	}

	private OverlayCorner GewaehlteEcke()
	{
		int nr = Array.FindIndex(_ecken, e => e.IsChecked == true);
		return (OverlayCorner)Math.Max(0, nr);
	}

	private string GewaehlteFarbe(ComboBox feld, string ersatz)
	{
		return (feld.SelectedItem as Farbwahl)?.Name ?? ersatz;
	}

	private void ZeigeWerte()
	{
		_schriftWert.Text = $"{(int)_schrift.Value} pt";
		_textTransparenzWert.Text = T("{0} %", (int)_textTransparenz.Value);
		_bgTransparenzWert.Text = T("{0} %", (int)_bgTransparenz.Value);
		_eckeWert.Text = TName(EckenNamen[(int)GewaehlteEcke()]);
	}

	private void ZeigeHintergrundAktiv()
	{
		bool an = _bgAn.IsChecked == true;
		_bgFarbe.IsEnabled = an;
		_bgTransparenz.IsEnabled = an;
	}

	private void ZeigeProzesseLeer()
	{
		_prozesseLeer.Visibility = _prozesse.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
	}

	private void FuegeProzessHinzu()
	{
		string name = _prozessEingabe.Text.Trim().TrimEnd('.');
		if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			name = name.Substring(0, name.Length - 4);
		}
		if (name.Length > 0 && !_prozesse.Any(p => string.Equals(p, name, StringComparison.OrdinalIgnoreCase)))
		{
			_prozesse.Add(name);
			ZeigeProzesseLeer();
		}
		_prozessEingabe.Clear();
		_prozessEingabe.Focus();
	}

	private void Vorschau()
	{
		FpsSettings probe = new FpsSettings
		{
			FpsColorName = GewaehlteFarbe(_fpsFarbe, _settings.FpsColorName),
			BgColorName = GewaehlteFarbe(_bgFarbe, _settings.BgColorName)
		};
		// ohne Hintergrund: volle Transparenz, so macht es auch der Start des Programms
		int bgTransparenz = _bgAn.IsChecked == true ? (int)_bgTransparenz.Value : 100;
		_overlay.ApplySettings(probe.FpsColor, probe.BgColor, bgTransparenz, (int)_textTransparenz.Value, (int)_schrift.Value);
	}

	private void StelleGespeichertenStandHer()
	{
		_overlay.ApplySettings(_settings.FpsColor, _settings.BgColor, _settings.ShowBackground ? _settings.BgTransparency : 100,
			_settings.TextTransparency, _settings.FontSize);
		_overlay.SetCorner(_settings.Corner);
	}

	private void Speichere()
	{
		_settings.FpsColorName = GewaehlteFarbe(_fpsFarbe, _settings.FpsColorName);
		_settings.BgColorName = GewaehlteFarbe(_bgFarbe, _settings.BgColorName);
		_settings.ShowBackground = _bgAn.IsChecked == true;
		_settings.AutoDetect = _auto.IsChecked == true;
		_settings.BgTransparency = (int)_bgTransparenz.Value;
		_settings.TextTransparency = (int)_textTransparenz.Value;
		_settings.FontSize = (int)_schrift.Value;
		_settings.Corner = GewaehlteEcke();
		_settings.ExcludedProcesses = _prozesse.ToList();
		string sprache = Sprachen.Werte[Math.Max(0, _sprache.SelectedIndex)];
		if (sprache != (Sprachen.Erzwungen ?? _settings.Sprache))
		{
			// Menü und Symbol beschriftet TrayApp nach dem Schließen neu
			Sprachen.Erzwungen = null;
			_settings.Sprache = sprache;
			Sprachen.Waehle(sprache);
		}
		_settings.Save();
		_gespeichert = true;
		Fenster.Close();
	}
}
