using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using UiColor = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// A two-dimensional picture of colours (two HSV components), on which a colour is picked with the pointer or the
/// arrow keys. <see cref="Components"/> chooses the two components, <see cref="Shape"/> a box (the first component
/// runs left to right, the second bottom to top) or a ring (the first component is the angle, counter-clockwise from
/// the right, the second the distance from the centre). The picture is drawn with the third component at its current
/// value. <see cref="HsvColor"/> holds hue 0-360 and saturation, value and alpha 0-1; <see cref="Color"/> and
/// <see cref="HsvColor"/> follow each other. Pointer capture and the arrow keys (Shift moves ten steps) change the
/// colour; the alpha of the colour is never changed by picking. The marker is kept inside the picture, so at an edge it
/// is drawn half a marker in.
/// </summary>
public class ColorSpectrum : Control
{
	const int BitmapSize = 256;

	readonly Grid _root = new Grid { MinWidth = 80, MinHeight = 80 };
	readonly Canvas _markerLayer = new Canvas { IsHitTestVisible = false };
	readonly Border _marker = new Border
	{
		Width = 16, Height = 16, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(2),
		BorderBrush = new SolidColorBrush(UiColor.FromArgb(255, 255, 255, 255)),
	};
	readonly WriteableBitmap _bitmap = new WriteableBitmap(BitmapSize, BitmapSize);
	TypedEventHandler<ColorSpectrum, ColorChangedEventArgs>? _colorChanged;
	UiColor _previous = UiColor.FromArgb(255, 255, 255, 255);
	double _h, _s, _v = 100, _a = 1;
	bool _internal;
	bool _dragging;

	public ColorSpectrum()
	{
		_markerLayer.Children.Add(_marker);
		_root.Children.Add(_markerLayer);
		_root.PointerPressed += (s, e) =>
		{
			_dragging = true;
			_root.CapturePointer(e.Pointer);
			PickAt(e.GetCurrentPoint(_root).Position);
		};
		_root.PointerMoved += (s, e) =>
		{
			if (_dragging)
				PickAt(e.GetCurrentPoint(_root).Position);
		};
		_root.PointerReleased += (s, e) => _dragging = false;
		_root.PointerCaptureLost += (s, e) => _dragging = false;
		_root.SizeChanged += (s, e) => PlaceMarker();
		var peer = (global::System.Windows.Controls.ContentControl)Peer;
		peer.HorizontalContentAlignment = global::System.Windows.HorizontalAlignment.Stretch;
		peer.VerticalContentAlignment = global::System.Windows.VerticalAlignment.Stretch;
		ContentHost.Set(this, peer, _root);
		RefreshPicture();
	}

	public static DependencyProperty ColorProperty { get; } = DependencyProperty.Register(
		nameof(Color), typeof(UiColor), typeof(ColorSpectrum), new PropertyMetadata(UiColor.FromArgb(255, 255, 255, 255)));

	public static DependencyProperty ComponentsProperty { get; } = DependencyProperty.Register(
		nameof(Components), typeof(ColorSpectrumComponents), typeof(ColorSpectrum),
		new PropertyMetadata(ColorSpectrumComponents.HueSaturation));

	public static DependencyProperty HsvColorProperty { get; } = DependencyProperty.Register(
		nameof(HsvColor), typeof(Vector4), typeof(ColorSpectrum), new PropertyMetadata(new Vector4(0, 0, 1, 1)));

	public static DependencyProperty MaxHueProperty { get; } = Range(nameof(MaxHue), 359);

	public static DependencyProperty MaxSaturationProperty { get; } = Range(nameof(MaxSaturation), 100);

	public static DependencyProperty MaxValueProperty { get; } = Range(nameof(MaxValue), 100);

	public static DependencyProperty MinHueProperty { get; } = Range(nameof(MinHue), 0);

	public static DependencyProperty MinSaturationProperty { get; } = Range(nameof(MinSaturation), 0);

	public static DependencyProperty MinValueProperty { get; } = Range(nameof(MinValue), 0);

	public static DependencyProperty ShapeProperty { get; } = DependencyProperty.Register(
		nameof(Shape), typeof(ColorSpectrumShape), typeof(ColorSpectrum), new PropertyMetadata(ColorSpectrumShape.Box));

	static DependencyProperty Range(string name, int value) => DependencyProperty.Register(
		name, typeof(int), typeof(ColorSpectrum), new PropertyMetadata(value));

	public UiColor Color
	{
		get => (UiColor)GetValue(ColorProperty);
		set => SetValue(ColorProperty, value);
	}

	public ColorSpectrumComponents Components
	{
		get => (ColorSpectrumComponents)GetValue(ComponentsProperty);
		set => SetValue(ComponentsProperty, value);
	}

	/// <summary>Hue 0-360, then saturation, value and alpha 0-1 (x, y, z and w).</summary>
	public Vector4 HsvColor
	{
		get => (Vector4)GetValue(HsvColorProperty);
		set => SetValue(HsvColorProperty, value);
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

	public ColorSpectrumShape Shape
	{
		get => (ColorSpectrumShape)GetValue(ShapeProperty);
		set => SetValue(ShapeProperty, value);
	}

	public event TypedEventHandler<ColorSpectrum, ColorChangedEventArgs> ColorChanged
	{
		add => _colorChanged += value;
		remove => _colorChanged -= value;
	}

	/// <summary>The picture (tests).</summary>
	internal WriteableBitmap Picture => _bitmap;

	/// <summary>The marker that shows the picked colour (tests).</summary>
	internal Border Marker => _marker;

	internal FrameworkElement Surface => _root;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	/// <summary>Where, on a surface of the given size, the colour the spectrum holds is shown.</summary>
	internal Point MarkerCenter(double width, double height)
	{
		var map = Mapping();
		double u = Fraction(map.X), t = Fraction(map.Y);
		if (Shape == ColorSpectrumShape.Ring)
		{
			double angle = u * 2 * Math.PI;
			return new Point(
				width / 2 + Math.Cos(angle) * t * width / 2, height / 2 - Math.Sin(angle) * t * height / 2);
		}
		return new Point(u * width, (1 - t) * height);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ColorProperty)
		{
			var now = Color;
			if (!_internal)
				DeriveFromColor(now);
			Raise(now);
		}
		else if (dp == HsvColorProperty)
		{
			if (!_internal)
				DeriveFromHsv((Vector4)value!);
		}
		else if (dp == ComponentsProperty || dp == ShapeProperty || dp == MinHueProperty || dp == MaxHueProperty
			|| dp == MinSaturationProperty || dp == MaxSaturationProperty || dp == MinValueProperty
			|| dp == MaxValueProperty)
		{
			RefreshPicture();
			PlaceMarker();
		}
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled)
			return;
		double step = (global::Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(
			global::Windows.System.VirtualKey.Shift) & global::Windows.UI.Core.CoreVirtualKeyStates.Down) != 0 ? 10 : 1;
		var map = Mapping();
		int dx = 0, dy = 0;
		switch (e.Key)
		{
			case global::Windows.System.VirtualKey.Left: dx = -1; break;
			case global::Windows.System.VirtualKey.Right: dx = 1; break;
			case global::Windows.System.VirtualKey.Up: dy = 1; break;
			case global::Windows.System.VirtualKey.Down: dy = -1; break;
			default: return;
		}
		e.Handled = true;
		if (dx != 0)
			Put(map.X, Get(map.X) + dx * step);
		if (dy != 0)
			Put(map.Y, Get(map.Y) + dy * step);
		Commit();
	}

	// Which HSV component (0 hue, 1 saturation, 2 value) is first, second and third for the chosen pair.
	(int X, int Y, int Third) Mapping() => Components switch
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

	double Fraction(int component)
	{
		var (min, max) = RangeOf(component);
		return max > min ? Math.Max(0, Math.Min(1, (Get(component) - min) / (max - min))) : 0;
	}

	void DeriveFromColor(UiColor color)
	{
		var (h, s, v) = ColorMath.ToHsv(color);
		if (!double.IsNaN(h))
			_h = h;
		if (v > 0)
			_s = s;
		_v = v;
		_a = color.A / 255.0;
		_internal = true;
		try { HsvColor = new Vector4((float)_h, (float)(_s / 100), (float)(_v / 100), (float)_a); }
		finally { _internal = false; }
		AfterModelChanged();
	}

	void DeriveFromHsv(Vector4 hsv)
	{
		_h = Math.Max(0, Math.Min(360, hsv.X));
		_s = Math.Max(0, Math.Min(1, hsv.Y)) * 100;
		_v = Math.Max(0, Math.Min(1, hsv.Z)) * 100;
		_a = Math.Max(0, Math.Min(1, hsv.W));
		_internal = true;
		try { Color = ColorMath.FromHsv(_h, _s, _v, (byte)Math.Round(_a * 255)); }
		finally { _internal = false; }
		Raise(Color);
		AfterModelChanged();
	}

	void Raise(UiColor now)
	{
		var old = _previous;
		_previous = now;
		if (old != now)
			_colorChanged?.Invoke(this, new ColorChangedEventArgs(old, now));
	}

	void AfterModelChanged()
	{
		RefreshPicture();
		PlaceMarker();
	}

	void Commit()
	{
		var hsv = new Vector4((float)_h, (float)(_s / 100), (float)(_v / 100), (float)_a);
		_internal = true;
		try
		{
			HsvColor = hsv;
			Color = ColorMath.FromHsv(_h, _s, _v, (byte)Math.Round(_a * 255));
		}
		finally { _internal = false; }
		Raise(Color);
		AfterModelChanged();
	}

	void PickAt(Point position)
	{
		double w = _root.ActualWidth, h = _root.ActualHeight;
		if (w <= 0 || h <= 0)
			return;
		var map = Mapping();
		double u, t;
		if (Shape == ColorSpectrumShape.Ring)
		{
			double dx = (position.X - w / 2) / (w / 2), dy = -(position.Y - h / 2) / (h / 2);
			t = Math.Min(1, Math.Sqrt(dx * dx + dy * dy));
			double angle = Math.Atan2(dy, dx);
			if (angle < 0)
				angle += 2 * Math.PI;
			u = angle / (2 * Math.PI);
		}
		else
		{
			u = Math.Max(0, Math.Min(1, position.X / w));
			t = 1 - Math.Max(0, Math.Min(1, position.Y / h));
		}
		var (xMin, xMax) = RangeOf(map.X);
		var (yMin, yMax) = RangeOf(map.Y);
		Put(map.X, xMin + u * (xMax - xMin));
		Put(map.Y, yMin + t * (yMax - yMin));
		Commit();
	}

	void PlaceMarker()
	{
		double w = _root.ActualWidth, h = _root.ActualHeight;
		if (w <= 0 || h <= 0)
			return;
		var c = MarkerCenter(w, h);
		// The marker stays inside the surface: a child past the edge would make the layer, and so the control, larger.
		Canvas.SetLeft(_marker, Math.Max(0, Math.Min(w - _marker.Width, c.X - _marker.Width / 2)));
		Canvas.SetTop(_marker, Math.Max(0, Math.Min(h - _marker.Height, c.Y - _marker.Height / 2)));
		_marker.Background = new SolidColorBrush(ColorMath.FromHsv(_h, _s, _v, 255));
	}

	// Draws the two components over the box or ring with the third at its current value.
	void RefreshPicture()
	{
		var map = Mapping();
		var (xMin, xMax) = RangeOf(map.X);
		var (yMin, yMax) = RangeOf(map.Y);
		// The picture depends only on these: a pick along the two plotted components moves the marker alone.
		var key = (map.X, map.Y, Shape, xMin, xMax, yMin, yMax, Get(map.Third));
		if (_pictureKey.HasValue && _pictureKey.Value.Equals(key))
			return;
		_pictureKey = key;
		var pixels = new byte[BitmapSize * BitmapSize * 4];
		bool ring = Shape == ColorSpectrumShape.Ring;
		double half = BitmapSize / 2.0;
		var parts = new double[3];
		parts[map.Third] = Get(map.Third);
		for (int py = 0; py < BitmapSize; py++)
		{
			for (int px = 0; px < BitmapSize; px++)
			{
				double u, t, coverage = 1;
				if (ring)
				{
					double dx = (px + 0.5 - half) / half, dy = -(py + 0.5 - half) / half;
					double r = Math.Sqrt(dx * dx + dy * dy);
					coverage = Math.Max(0, Math.Min(1, (1 - r) * half + 0.5));
					if (coverage <= 0)
						continue;
					double angle = Math.Atan2(dy, dx);
					if (angle < 0)
						angle += 2 * Math.PI;
					u = angle / (2 * Math.PI);
					t = Math.Min(1, r);
				}
				else
				{
					u = (px + 0.5) / BitmapSize;
					t = 1 - (py + 0.5) / BitmapSize;
				}
				parts[map.X] = xMin + u * (xMax - xMin);
				parts[map.Y] = yMin + t * (yMax - yMin);
				var c = ColorMath.FromHsv(parts[0], parts[1], parts[2], 255);
				int i = (py * BitmapSize + px) * 4;
				pixels[i] = (byte)Math.Round(c.B * coverage);
				pixels[i + 1] = (byte)Math.Round(c.G * coverage);
				pixels[i + 2] = (byte)Math.Round(c.R * coverage);
				pixels[i + 3] = (byte)Math.Round(255 * coverage);
			}
		}
		pixels.CopyTo(_bitmap.PixelBuffer);
		_bitmap.Invalidate();
		// The picture is the background of the surface: an element of its own would keep the control at the bitmap size.
		_root.Background ??= new ImageBrush { ImageSource = _bitmap, Stretch = Stretch.Fill };
	}

	(int, int, ColorSpectrumShape, double, double, double, double, double)? _pictureKey;
}
