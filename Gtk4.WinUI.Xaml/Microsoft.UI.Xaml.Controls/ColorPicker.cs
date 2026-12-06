using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using UiColor = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls;

public enum ColorSpectrumComponents
{
	HueValue = 0,
	ValueHue = 1,
	HueSaturation = 2,
	SaturationHue = 3,
	SaturationValue = 4,
	ValueSaturation = 5,
}

public enum ColorSpectrumShape
{
	Box = 0,
	Ring = 1,
}

public sealed class ColorChangedEventArgs
{
	internal ColorChangedEventArgs(UiColor oldColor, UiColor newColor)
	{
		OldColor = oldColor;
		NewColor = newColor;
	}

	public UiColor NewColor { get; }

	public UiColor OldColor { get; }
}

/// <summary>
/// Picks a colour with a spectrum (two HSV components), a slider for the third, an alpha slider, a hex box and
/// red, green, blue and alpha boxes. The spectrum draws its gradient for the Hue-by-Saturation and Hue-by-Value
/// components (the other pairs pick correctly but draw the Hue-by-Saturation picture); the Ring shape is stored but
/// drawn as a box. Typing a complete value in a box applies it at once. Hue is 0-359 (MinHue and MaxHue bound
/// the slider and spectrum), saturation and value 0-100, alpha is shown as a percentage.
/// </summary>
public partial class ColorPicker : Control
{
	const double SpectrumSize = 256;

	readonly StackPanel _outer = new StackPanel();
	readonly Grid _spectrum = new Grid { Width = SpectrumSize, Height = SpectrumSize };
	readonly Border _hueLayer = new Border();
	readonly Border _whiteLayer = new Border();
	readonly Border _darkLayer = new Border { Background = new SolidColorBrush(UiColor.FromArgb(255, 0, 0, 0)) };
	readonly Canvas _markerLayer = new Canvas { IsHitTestVisible = false };
	readonly Border _marker = new Border
	{
		Width = 14, Height = 14, CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(2),
		BorderBrush = new SolidColorBrush(UiColor.FromArgb(255, 255, 255, 255)),
	};
	readonly Slider _thirdSlider = new Slider { Minimum = 0, Maximum = 100, Width = SpectrumSize };
	readonly Slider _alphaSlider = new Slider { Minimum = 0, Maximum = 100, Value = 100, Width = SpectrumSize };
	readonly Grid _preview = new Grid { Height = 32, Width = SpectrumSize };
	readonly Border _newColorBox = new Border();
	readonly Border _oldColorBox = new Border();
	readonly Button _more = new Button { Content = "More", HorizontalAlignment = HorizontalAlignment.Left };
	readonly TextBox _hex = new TextBox { Header = "Hex", Width = 110 };
	readonly TextBox _red = new TextBox { Header = "R", Width = 64 };
	readonly TextBox _green = new TextBox { Header = "G", Width = 64 };
	readonly TextBox _blue = new TextBox { Header = "B", Width = 64 };
	readonly TextBox _alphaText = new TextBox { Header = "A %", Width = 72 };
	readonly StackPanel _channels = new StackPanel { Orientation = Orientation.Horizontal };
	readonly StackPanel _hexRow = new StackPanel { Orientation = Orientation.Horizontal };
	TypedEventHandler<ColorPicker, ColorChangedEventArgs>? _colorChanged;
	UiColor _previous = UiColor.FromArgb(255, 255, 255, 255);
	double _h, _s, _v;
	double _a = 255;
	bool _internal;
	bool _updating;
	bool _dragging;
	bool _moreShown;

	public ColorPicker()
	{
		_spectrum.Children.Add(_hueLayer);
		_spectrum.Children.Add(_whiteLayer);
		_spectrum.Children.Add(_darkLayer);
		_markerLayer.Children.Add(_marker);
		_spectrum.Children.Add(_markerLayer);
		_preview.ColumnDefinitions.Add(new ColumnDefinition());
		_preview.ColumnDefinitions.Add(new ColumnDefinition());
		Grid.SetColumn(_oldColorBox, 1);
		_preview.Children.Add(_newColorBox);
		_preview.Children.Add(_oldColorBox);
		_hexRow.Children.Add(_hex);
		_hexRow.Children.Add(_more);
		_channels.Children.Add(_red);
		_channels.Children.Add(_green);
		_channels.Children.Add(_blue);
		_channels.Children.Add(_alphaText);
		_outer.Children.Add(_spectrum);
		_outer.Children.Add(_thirdSlider);
		_outer.Children.Add(_alphaSlider);
		_outer.Children.Add(_preview);
		_outer.Children.Add(_hexRow);
		_outer.Children.Add(_channels);
		_spectrum.PointerPressed += (s, e) =>
		{
			_dragging = true;
			_spectrum.CapturePointer(e.Pointer);
			PickAt(e.GetCurrentPoint(_spectrum).Position);
		};
		_spectrum.PointerMoved += (s, e) =>
		{
			if (_dragging)
				PickAt(e.GetCurrentPoint(_spectrum).Position);
		};
		_spectrum.PointerReleased += (s, e) => _dragging = false;
		_thirdSlider.ValueChanged += (s, e) =>
		{
			if (!_updating)
				SetComponent(Components.Third, e.NewValue);
		};
		_alphaSlider.ValueChanged += (s, e) =>
		{
			if (!_updating)
				SetAlpha(Math.Round(e.NewValue / 100 * 255));
		};
		_more.Click += (s, e) =>
		{
			_moreShown = !_moreShown;
			UpdateVisibility();
		};
		_hex.TextChanged += (s, e) => OnHexEdited();
		_red.TextChanged += (s, e) => OnChannelEdited(_red, 0);
		_green.TextChanged += (s, e) => OnChannelEdited(_green, 1);
		_blue.TextChanged += (s, e) => OnChannelEdited(_blue, 2);
		_alphaText.TextChanged += (s, e) => OnAlphaEdited();
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _outer);
		HorizontalAlignment = HorizontalAlignment.Left;
		_previous = Color;
		DeriveHsv(Color, true);
		UpdateVisibility();
		RefreshUi();
	}

	public static DependencyProperty ColorProperty { get; } = DependencyProperty.Register(
		nameof(Color), typeof(UiColor), typeof(ColorPicker), new PropertyMetadata(UiColor.FromArgb(255, 255, 255, 255)));

	public static DependencyProperty ColorSpectrumComponentsProperty { get; } = DependencyProperty.Register(
		nameof(ColorSpectrumComponents), typeof(ColorSpectrumComponents), typeof(ColorPicker),
		new PropertyMetadata(ColorSpectrumComponents.HueSaturation));

	public static DependencyProperty ColorSpectrumShapeProperty { get; } = DependencyProperty.Register(
		nameof(ColorSpectrumShape), typeof(ColorSpectrumShape), typeof(ColorPicker),
		new PropertyMetadata(ColorSpectrumShape.Box));

	public static DependencyProperty IsAlphaEnabledProperty { get; } = Flag(nameof(IsAlphaEnabled), false);

	public static DependencyProperty IsAlphaSliderVisibleProperty { get; } = Flag(nameof(IsAlphaSliderVisible), true);

	public static DependencyProperty IsAlphaTextInputVisibleProperty { get; } =
		Flag(nameof(IsAlphaTextInputVisible), true);

	public static DependencyProperty IsColorChannelTextInputVisibleProperty { get; } =
		Flag(nameof(IsColorChannelTextInputVisible), true);

	public static DependencyProperty IsColorPreviewVisibleProperty { get; } = Flag(nameof(IsColorPreviewVisible), true);

	public static DependencyProperty IsColorSliderVisibleProperty { get; } = Flag(nameof(IsColorSliderVisible), true);

	public static DependencyProperty IsColorSpectrumVisibleProperty { get; } =
		Flag(nameof(IsColorSpectrumVisible), true);

	public static DependencyProperty IsHexInputVisibleProperty { get; } = Flag(nameof(IsHexInputVisible), true);

	public static DependencyProperty IsMoreButtonVisibleProperty { get; } = Flag(nameof(IsMoreButtonVisible), false);

	public static DependencyProperty MaxHueProperty { get; } = Range(nameof(MaxHue), 359);

	public static DependencyProperty MaxSaturationProperty { get; } = Range(nameof(MaxSaturation), 100);

	public static DependencyProperty MaxValueProperty { get; } = Range(nameof(MaxValue), 100);

	public static DependencyProperty MinHueProperty { get; } = Range(nameof(MinHue), 0);

	public static DependencyProperty MinSaturationProperty { get; } = Range(nameof(MinSaturation), 0);

	public static DependencyProperty MinValueProperty { get; } = Range(nameof(MinValue), 0);

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(ColorPicker), new PropertyMetadata(Orientation.Vertical));

	public static DependencyProperty PreviousColorProperty { get; } = DependencyProperty.Register(
		nameof(PreviousColor), typeof(UiColor?), typeof(ColorPicker), new PropertyMetadata(null!));

	static DependencyProperty Flag(string name, bool value) => DependencyProperty.Register(
		name, typeof(bool), typeof(ColorPicker), new PropertyMetadata(value));

	static DependencyProperty Range(string name, int value) => DependencyProperty.Register(
		name, typeof(int), typeof(ColorPicker), new PropertyMetadata(value));

	public UiColor Color
	{
		get => (UiColor)GetValue(ColorProperty);
		set => SetValue(ColorProperty, value);
	}

	public ColorSpectrumComponents ColorSpectrumComponents
	{
		get => (ColorSpectrumComponents)GetValue(ColorSpectrumComponentsProperty);
		set => SetValue(ColorSpectrumComponentsProperty, value);
	}

	/// <summary>Stored: the spectrum is always drawn as a box.</summary>
	public ColorSpectrumShape ColorSpectrumShape
	{
		get => (ColorSpectrumShape)GetValue(ColorSpectrumShapeProperty);
		set => SetValue(ColorSpectrumShapeProperty, value);
	}

	/// <summary>Whether the alpha slider and box are available; off by default.</summary>
	public bool IsAlphaEnabled
	{
		get => (bool)GetValue(IsAlphaEnabledProperty);
		set => SetValue(IsAlphaEnabledProperty, value);
	}

	public bool IsAlphaSliderVisible
	{
		get => (bool)GetValue(IsAlphaSliderVisibleProperty);
		set => SetValue(IsAlphaSliderVisibleProperty, value);
	}

	public bool IsAlphaTextInputVisible
	{
		get => (bool)GetValue(IsAlphaTextInputVisibleProperty);
		set => SetValue(IsAlphaTextInputVisibleProperty, value);
	}

	public bool IsColorChannelTextInputVisible
	{
		get => (bool)GetValue(IsColorChannelTextInputVisibleProperty);
		set => SetValue(IsColorChannelTextInputVisibleProperty, value);
	}

	public bool IsColorPreviewVisible
	{
		get => (bool)GetValue(IsColorPreviewVisibleProperty);
		set => SetValue(IsColorPreviewVisibleProperty, value);
	}

	public bool IsColorSliderVisible
	{
		get => (bool)GetValue(IsColorSliderVisibleProperty);
		set => SetValue(IsColorSliderVisibleProperty, value);
	}

	public bool IsColorSpectrumVisible
	{
		get => (bool)GetValue(IsColorSpectrumVisibleProperty);
		set => SetValue(IsColorSpectrumVisibleProperty, value);
	}

	public bool IsHexInputVisible
	{
		get => (bool)GetValue(IsHexInputVisibleProperty);
		set => SetValue(IsHexInputVisibleProperty, value);
	}

	/// <summary>When on, the red, green and blue boxes show only after the More button is pressed.</summary>
	public bool IsMoreButtonVisible
	{
		get => (bool)GetValue(IsMoreButtonVisibleProperty);
		set => SetValue(IsMoreButtonVisibleProperty, value);
	}

	public int MaxHue
	{
		get => (int)GetValue(MaxHueProperty);
		set => SetValue(MaxHueProperty, value);
	}

	public int MaxSaturation
	{
		get => (int)GetValue(MaxSaturationProperty);
		set => SetValue(MaxSaturationProperty, value);
	}

	public int MaxValue
	{
		get => (int)GetValue(MaxValueProperty);
		set => SetValue(MaxValueProperty, value);
	}

	public int MinHue
	{
		get => (int)GetValue(MinHueProperty);
		set => SetValue(MinHueProperty, value);
	}

	public int MinSaturation
	{
		get => (int)GetValue(MinSaturationProperty);
		set => SetValue(MinSaturationProperty, value);
	}

	public int MinValue
	{
		get => (int)GetValue(MinValueProperty);
		set => SetValue(MinValueProperty, value);
	}

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	/// <summary>The colour shown beside the new one in the preview; the starting colour when null.</summary>
	public UiColor? PreviousColor
	{
		get => (UiColor?)GetValue(PreviousColorProperty);
		set => SetValue(PreviousColorProperty, value!);
	}

	public event TypedEventHandler<ColorPicker, ColorChangedEventArgs> ColorChanged
	{
		add => _colorChanged += value;
		remove => _colorChanged -= value;
	}

	internal Grid SpectrumHost => _spectrum;

	internal Slider ThirdSlider => _thirdSlider;

	internal Slider AlphaSlider => _alphaSlider;

	internal TextBox HexBox => _hex;

	internal TextBox RedBox => _red;

	internal TextBox GreenBox => _green;

	internal TextBox BlueBox => _blue;

	internal TextBox AlphaBox => _alphaText;

	internal Button MoreButton => _more;

	internal Border NewColorBox => _newColorBox;

	internal Border OldColorBox => _oldColorBox;

	internal (double H, double S, double V) Hsv => (_h, _s, _v);

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _outer };

	enum Components
	{
		X,
		Y,
		Third,
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ColorProperty)
		{
			var old = _previous;
			var now = Color;
			if (!_internal)
				DeriveHsv(now, false);
			_previous = now;
			RefreshUi();
			if (old != now)
				_colorChanged?.Invoke(this, new ColorChangedEventArgs(old, now));
		}
		else if (dp == OrientationProperty)
			_outer.Orientation = Orientation;
		else if (dp == PreviousColorProperty)
			RefreshUi();
		else if (dp == IsMoreButtonVisibleProperty || dp == IsAlphaEnabledProperty || dp == IsAlphaSliderVisibleProperty
			|| dp == IsAlphaTextInputVisibleProperty || dp == IsColorChannelTextInputVisibleProperty
			|| dp == IsColorPreviewVisibleProperty || dp == IsColorSliderVisibleProperty
			|| dp == IsColorSpectrumVisibleProperty || dp == IsHexInputVisibleProperty)
		{
			UpdateVisibility();
			RefreshUi();
		}
		else if (dp == ColorSpectrumComponentsProperty || dp == MinHueProperty || dp == MaxHueProperty
			|| dp == MinSaturationProperty || dp == MaxSaturationProperty || dp == MinValueProperty
			|| dp == MaxValueProperty)
			RefreshUi();
	}

	/// <summary>Keeps the hue (and saturation) the user had when the new colour does not define them.</summary>
	void DeriveHsv(UiColor color, bool initial)
	{
		var (h, s, v) = ColorMath.ToHsv(color);
		if (!double.IsNaN(h) || initial)
			_h = double.IsNaN(h) ? 0 : h;
		if (v > 0 || initial)
			_s = s;
		_v = v;
		_a = color.A;
	}

	// The three HSV components as (kind, index) for the chosen spectrum: 0 hue, 1 saturation, 2 value.
	(int X, int Y, int Third) Mapping() => ColorSpectrumComponents switch
	{
		ColorSpectrumComponents.HueValue => (0, 2, 1),
		ColorSpectrumComponents.ValueHue => (2, 0, 1),
		ColorSpectrumComponents.SaturationHue => (1, 0, 2),
		ColorSpectrumComponents.SaturationValue => (1, 2, 0),
		ColorSpectrumComponents.ValueSaturation => (2, 1, 0),
		_ => (0, 1, 2),
	};

	(double Min, double Max) RangeOf(int component) => component switch
	{
		0 => (MinHue, Math.Max(MinHue, MaxHue)),
		1 => (MinSaturation, Math.Max(MinSaturation, MaxSaturation)),
		_ => (MinValue, Math.Max(MinValue, MaxValue)),
	};

	double Get(int component) => component == 0 ? _h : component == 1 ? _s : _v;

	void Put(int component, double value)
	{
		var (min, max) = RangeOf(component);
		value = Math.Max(min, Math.Min(max, value));
		if (component == 0) _h = value;
		else if (component == 1) _s = value;
		else _v = value;
	}

	void PickAt(Point position)
	{
		var map = Mapping();
		double u = Math.Max(0, Math.Min(1, position.X / SpectrumSize));
		double t = 1 - Math.Max(0, Math.Min(1, position.Y / SpectrumSize));
		var (xMin, xMax) = RangeOf(map.X);
		var (yMin, yMax) = RangeOf(map.Y);
		Put(map.X, xMin + u * (xMax - xMin));
		Put(map.Y, yMin + t * (yMax - yMin));
		CommitHsv();
	}

	void SetComponent(Components which, double value)
	{
		var map = Mapping();
		Put(which == Components.X ? map.X : which == Components.Y ? map.Y : map.Third, value);
		CommitHsv();
	}

	void SetAlpha(double alpha)
	{
		_a = Math.Max(0, Math.Min(255, alpha));
		CommitHsv();
	}

	void CommitHsv()
	{
		var color = ColorMath.FromHsv(_h, _s, _v, (byte)_a);
		_internal = true;
		try { Color = color; }
		finally { _internal = false; }
		RefreshUi();
	}

	void OnHexEdited()
	{
		if (_updating || !ColorMath.TryParseHex(_hex.Text, out var color))
			return;
		if (!IsAlphaEnabled || _hex.Text.Trim().TrimStart('#').Length == 6)
			color = UiColor.FromArgb(IsAlphaEnabled ? (byte)_a : color.A, color.R, color.G, color.B);
		ApplyTyped(color, _hex);
	}

	void OnChannelEdited(TextBox box, int channel)
	{
		if (_updating || !int.TryParse(box.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int value)
			|| value > 255)
			return;
		var c = Color;
		byte v = (byte)value;
		ApplyTyped(UiColor.FromArgb(c.A, channel == 0 ? v : c.R, channel == 1 ? v : c.G, channel == 2 ? v : c.B), box);
	}

	void OnAlphaEdited()
	{
		if (_updating || !int.TryParse(_alphaText.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int pct)
			|| pct > 100)
			return;
		var c = Color;
		ApplyTyped(UiColor.FromArgb((byte)Math.Round(pct / 100.0 * 255), c.R, c.G, c.B), _alphaText);
	}

	// A typed value changes the colour; the box being typed in keeps its text.
	void ApplyTyped(UiColor color, TextBox source)
	{
		var keep = source.Text;
		Color = color;
		_updating = true;
		try { source.Text = keep; }
		finally { _updating = false; }
	}

	void UpdateVisibility()
	{
		_spectrum.Visibility = Show(IsColorSpectrumVisible);
		_thirdSlider.Visibility = Show(IsColorSliderVisible);
		_alphaSlider.Visibility = Show(IsAlphaEnabled && IsAlphaSliderVisible);
		_preview.Visibility = Show(IsColorPreviewVisible);
		_hex.Visibility = Show(IsHexInputVisible);
		_more.Visibility = Show(IsMoreButtonVisible);
		bool channels = IsColorChannelTextInputVisible && (!IsMoreButtonVisible || _moreShown);
		_red.Visibility = _green.Visibility = _blue.Visibility = Show(channels);
		_alphaText.Visibility = Show(IsAlphaEnabled && IsAlphaTextInputVisible && channels);
		_channels.Visibility = Show(channels);
	}

	static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

	void RefreshUi()
	{
		if (_updating)
			return;
		_updating = true;
		try
		{
			var color = Color;
			var map = Mapping();
			var (tMin, tMax) = RangeOf(map.Third);
			_thirdSlider.Minimum = tMin;
			_thirdSlider.Maximum = tMax;
			_thirdSlider.Value = Math.Max(tMin, Math.Min(tMax, Get(map.Third)));
			_alphaSlider.Value = Math.Round(_a / 255 * 100);
			_newColorBox.Background = new SolidColorBrush(color);
			_oldColorBox.Background = new SolidColorBrush(PreviousColor ?? color);
			bool alpha = IsAlphaEnabled;
			SetText(_hex, ColorMath.ToHex(color, alpha));
			SetText(_red, color.R.ToString(CultureInfo.InvariantCulture));
			SetText(_green, color.G.ToString(CultureInfo.InvariantCulture));
			SetText(_blue, color.B.ToString(CultureInfo.InvariantCulture));
			SetText(_alphaText, Math.Round(color.A / 255.0 * 100).ToString(CultureInfo.InvariantCulture));
			RefreshSpectrum(map);
			SyncTemplateParts();
		}
		finally
		{
			_updating = false;
		}
	}

	static void SetText(TextBox box, string text)
	{
		if (box.Text != text)
			box.Text = text;
	}

	void RefreshSpectrum((int X, int Y, int Third) map)
	{
		var hue = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
		for (int i = 0; i <= 6; i++)
			hue.GradientStops.Add(new GradientStop
			{
				Color = ColorMath.FromHsv(i * 60, 100, 100, 255), Offset = i / 6.0,
			});
		_hueLayer.Background = hue;
		var white = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
		white.GradientStops.Add(new GradientStop { Color = UiColor.FromArgb(0, 255, 255, 255), Offset = 0 });
		white.GradientStops.Add(new GradientStop { Color = UiColor.FromArgb(255, 255, 255, 255), Offset = 1 });
		_whiteLayer.Background = white;
		_darkLayer.Opacity = Math.Max(0, Math.Min(1, 1 - _v / 100));
		var (xMin, xMax) = RangeOf(map.X);
		var (yMin, yMax) = RangeOf(map.Y);
		double u = xMax > xMin ? (Get(map.X) - xMin) / (xMax - xMin) : 0;
		double t = yMax > yMin ? (Get(map.Y) - yMin) / (yMax - yMin) : 0;
		Canvas.SetLeft(_marker, u * SpectrumSize - 7);
		Canvas.SetTop(_marker, (1 - t) * SpectrumSize - 7);
	}
}
