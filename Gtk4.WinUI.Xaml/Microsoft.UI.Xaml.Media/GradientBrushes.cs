using System;
using System.Collections;
using System.Collections.Generic;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

public enum GradientSpreadMethod
{
	Pad = 0,
	Reflect = 1,
	Repeat = 2,
}

public enum BrushMappingMode
{
	Absolute = 0,
	RelativeToBoundingBox = 1,
}

public enum ColorInterpolationMode
{
	ScRgbLinearInterpolation = 0,
	SRgbLinearInterpolation = 1,
}

public sealed class GradientStop : DependencyObject
{
	public GradientStop()
	{
	}

	public static DependencyProperty ColorProperty { get; } = DependencyProperty.Register(
		nameof(Color), typeof(Color), typeof(GradientStop), new PropertyMetadata(default(Color)));

	public static DependencyProperty OffsetProperty { get; } = DependencyProperty.Register(
		nameof(Offset), typeof(double), typeof(GradientStop), new PropertyMetadata(0.0));

	public Color Color
	{
		get => (Color)GetValue(ColorProperty);
		set => SetValue(ColorProperty, value);
	}

	public double Offset
	{
		get => (double)GetValue(OffsetProperty);
		set => SetValue(OffsetProperty, value);
	}

	internal Action? Changed { get; set; }

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue) =>
		Changed?.Invoke();
}

/// <summary>The stops of a gradient: a list that tells the brush when a stop is added, removed or edited.</summary>
sealed class GradientStopList
{
	readonly HookedList<GradientStop> _list;
	Action? _changed;

	public GradientStopList()
	{
		_list = new HookedList<GradientStop>(
			(i, stop) => { stop.Changed = Notify; Notify(); },
			(i, stop) => { stop.Changed = null; Notify(); });
	}

	public HookedList<GradientStop> Items => _list;

	public Action? Changed
	{
		get => _changed;
		set => _changed = value;
	}

	void Notify() => _changed?.Invoke();
}

public sealed class GradientStopCollection : IList<GradientStop>
{
	internal GradientStopList Core { get; } = new GradientStopList();

	public GradientStopCollection()
	{
	}

	HookedList<GradientStop> List => Core.Items;

	public int Count => List.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public GradientStop this[int index]
	{
		get => List[index];
		set => List[index] = value;
	}

	public void Add(GradientStop item) => List.Add(item);

	public void Insert(int index, GradientStop item) => List.Insert(index, item);

	public void RemoveAt(int index) => List.RemoveAt(index);

	public bool Remove(GradientStop item) => List.Remove(item);

	public void Clear() => List.Clear();

	public int IndexOf(GradientStop item) => List.IndexOf(item);

	public bool Contains(GradientStop item) => List.Contains(item);

	public void CopyTo(GradientStop[] array, int arrayIndex) => List.CopyTo(array, arrayIndex);

	public IEnumerator<GradientStop> GetEnumerator() => List.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The observable stop vector of a RadialGradientBrush.</summary>
sealed class GradientStopVector : IObservableVector<GradientStop>
{
	sealed class Args : IVectorChangedEventArgs
	{
		public Args(CollectionChange change, uint index)
		{
			CollectionChange = change;
			Index = index;
		}

		public CollectionChange CollectionChange { get; }

		public uint Index { get; }
	}

	readonly GradientStopList _core = new GradientStopList();
	VectorChangedEventHandler<GradientStop>? _changed;
	CollectionChange _pending;
	uint _pendingIndex;

	public GradientStopVector()
	{
		_core.Changed = () => _changed?.Invoke(this, new Args(_pending, _pendingIndex));
	}

	internal Action? Changed
	{
		get => _core.Changed;
		set
		{
			var inner = value;
			_core.Changed = () =>
			{
				inner?.Invoke();
				_changed?.Invoke(this, new Args(_pending, _pendingIndex));
			};
		}
	}

	HookedList<GradientStop> List => _core.Items;

	public event VectorChangedEventHandler<GradientStop> VectorChanged
	{
		add => _changed += value;
		remove => _changed -= value;
	}

	public int Count => List.Count;

	public bool IsReadOnly => false;

	public GradientStop this[int index]
	{
		get => List[index];
		set
		{
			Mark(CollectionChange.ItemChanged, index);
			List[index] = value;
		}
	}

	void Mark(CollectionChange change, int index)
	{
		_pending = change;
		_pendingIndex = (uint)Math.Max(index, 0);
	}

	public void Add(GradientStop item)
	{
		Mark(CollectionChange.ItemInserted, List.Count);
		List.Add(item);
	}

	public void Insert(int index, GradientStop item)
	{
		Mark(CollectionChange.ItemInserted, index);
		List.Insert(index, item);
	}

	public void RemoveAt(int index)
	{
		Mark(CollectionChange.ItemRemoved, index);
		List.RemoveAt(index);
	}

	public bool Remove(GradientStop item)
	{
		Mark(CollectionChange.ItemRemoved, List.IndexOf(item));
		return List.Remove(item);
	}

	public void Clear()
	{
		Mark(CollectionChange.Reset, 0);
		List.Clear();
	}

	public int IndexOf(GradientStop item) => List.IndexOf(item);

	public bool Contains(GradientStop item) => List.Contains(item);

	public void CopyTo(GradientStop[] array, int arrayIndex) => List.CopyTo(array, arrayIndex);

	public IEnumerator<GradientStop> GetEnumerator() => List.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

[Markup.ContentProperty(Name = "GradientStops")]
public class GradientBrush : Brush
{
	protected GradientBrush()
	{
	}

	public static DependencyProperty ColorInterpolationModeProperty { get; } = DependencyProperty.Register(
		nameof(ColorInterpolationMode), typeof(ColorInterpolationMode), typeof(GradientBrush),
		new PropertyMetadata(ColorInterpolationMode.SRgbLinearInterpolation));

	public static DependencyProperty GradientStopsProperty { get; } = DependencyProperty.Register(
		nameof(GradientStops), typeof(GradientStopCollection), typeof(GradientBrush), new PropertyMetadata(null!));

	public static DependencyProperty MappingModeProperty { get; } = DependencyProperty.Register(
		nameof(MappingMode), typeof(BrushMappingMode), typeof(GradientBrush),
		new PropertyMetadata(BrushMappingMode.RelativeToBoundingBox));

	public static DependencyProperty SpreadMethodProperty { get; } = DependencyProperty.Register(
		nameof(SpreadMethod), typeof(GradientSpreadMethod), typeof(GradientBrush),
		new PropertyMetadata(GradientSpreadMethod.Pad));

	public ColorInterpolationMode ColorInterpolationMode
	{
		get => (ColorInterpolationMode)GetValue(ColorInterpolationModeProperty);
		set => SetValue(ColorInterpolationModeProperty, value);
	}

	public GradientStopCollection GradientStops
	{
		get
		{
			var stops = (GradientStopCollection?)GetValue(GradientStopsProperty);
			if (stops == null)
			{
				stops = new GradientStopCollection();
				SetValue(GradientStopsProperty, stops);
			}
			return stops;
		}
		set => SetValue(GradientStopsProperty, value);
	}

	public BrushMappingMode MappingMode
	{
		get => (BrushMappingMode)GetValue(MappingModeProperty);
		set => SetValue(MappingModeProperty, value);
	}

	public GradientSpreadMethod SpreadMethod
	{
		get => (GradientSpreadMethod)GetValue(SpreadMethodProperty);
		set => SetValue(SpreadMethodProperty, value);
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == GradientStopsProperty)
		{
			if (oldValue is GradientStopCollection old) old.Core.Changed = null;
			if (newValue is GradientStopCollection now) now.Core.Changed = RefreshPeerBrush;
		}
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}

	internal static void CopyStops(IEnumerable<GradientStop>? stops, WpfMedia.GradientBrush peer)
	{
		peer.GradientStops.Clear();
		if (stops == null)
			return;
		foreach (var stop in stops)
			peer.GradientStops.Add(new WpfMedia.GradientStop(stop.Color.ToWpf(), stop.Offset));
	}

	internal void UpdateGradient(WpfMedia.GradientBrush peer)
	{
		peer.MappingMode = (WpfMedia.BrushMappingMode)(MappingMode == BrushMappingMode.Absolute ? 0 : 1);
		peer.SpreadMethod = (WpfMedia.GradientSpreadMethod)(int)SpreadMethod;
		peer.ColorInterpolationMode = ColorInterpolationMode == ColorInterpolationMode.ScRgbLinearInterpolation
			? WpfMedia.ColorInterpolationMode.ScRgbLinearInterpolation
			: WpfMedia.ColorInterpolationMode.SRgbLinearInterpolation;
		CopyStops((GradientStopCollection?)GetValue(GradientStopsProperty), peer);
	}
}

public sealed class LinearGradientBrush : GradientBrush
{
	public LinearGradientBrush()
	{
		EndPoint = new Point(1, 1);
	}

	public LinearGradientBrush(GradientStopCollection gradientStopCollection, double angle)
	{
		GradientStops = gradientStopCollection;
		double radians = angle * Math.PI / 180;
		var direction = new Point(Math.Cos(radians), Math.Sin(radians));
		// The gradient line of the angle runs through the centre of the unit square, as in WinUI.
		StartPoint = new Point(0.5 - direction.X / 2, 0.5 - direction.Y / 2);
		EndPoint = new Point(0.5 + direction.X / 2, 0.5 + direction.Y / 2);
	}

	public static DependencyProperty EndPointProperty { get; } = DependencyProperty.Register(
		nameof(EndPoint), typeof(Point), typeof(LinearGradientBrush), new PropertyMetadata(new Point(1, 1)));

	public static DependencyProperty StartPointProperty { get; } = DependencyProperty.Register(
		nameof(StartPoint), typeof(Point), typeof(LinearGradientBrush), new PropertyMetadata(default(Point)));

	public Point EndPoint
	{
		get => (Point)GetValue(EndPointProperty);
		set => SetValue(EndPointProperty, value);
	}

	public Point StartPoint
	{
		get => (Point)GetValue(StartPointProperty);
		set => SetValue(StartPointProperty, value);
	}

	internal override WpfMedia.Brush? CreatePeerBrush() => new WpfMedia.LinearGradientBrush();

	internal override void UpdatePeerBrush(WpfMedia.Brush peer)
	{
		var brush = (WpfMedia.LinearGradientBrush)peer;
		brush.StartPoint = new global::System.Windows.Point(StartPoint.X, StartPoint.Y);
		brush.EndPoint = new global::System.Windows.Point(EndPoint.X, EndPoint.Y);
		UpdateGradient(brush);
	}
}

public partial class XamlCompositionBrushBase : Brush
{
	protected XamlCompositionBrushBase()
	{
	}

	public static DependencyProperty FallbackColorProperty { get; } = DependencyProperty.Register(
		nameof(FallbackColor), typeof(Color), typeof(XamlCompositionBrushBase), new PropertyMetadata(default(Color)));

	public Color FallbackColor
	{
		get => (Color)GetValue(FallbackColorProperty);
		set => SetValue(FallbackColorProperty, value);
	}

	protected virtual void OnConnected()
	{
	}

	protected virtual void OnDisconnected()
	{
	}
}

/// <summary>
/// The radial gradient, drawn by the WPF radial gradient brush. <c>Auto</c> and <c>Rgb</c> blend the stops in sRGB;
/// the other <see cref="InterpolationSpace"/> values are approximated with 16 sRGB sub-stops per segment.
/// </summary>
[Markup.ContentProperty(Name = "GradientStops")]
public partial class RadialGradientBrush : XamlCompositionBrushBase
{
	public RadialGradientBrush()
	{
		Center = new Point(0.5, 0.5);
		GradientOrigin = new Point(0.5, 0.5);
		RadiusX = 0.5;
		RadiusY = 0.5;
	}

	public static DependencyProperty CenterProperty { get; } = DependencyProperty.Register(
		nameof(Center), typeof(Point), typeof(RadialGradientBrush), new PropertyMetadata(new Point(0.5, 0.5)));

	public static DependencyProperty GradientOriginProperty { get; } = DependencyProperty.Register(
		nameof(GradientOrigin), typeof(Point), typeof(RadialGradientBrush), new PropertyMetadata(new Point(0.5, 0.5)));

	public static DependencyProperty MappingModeProperty { get; } = DependencyProperty.Register(
		nameof(MappingMode), typeof(BrushMappingMode), typeof(RadialGradientBrush),
		new PropertyMetadata(BrushMappingMode.RelativeToBoundingBox));

	public static DependencyProperty RadiusXProperty { get; } = DependencyProperty.Register(
		nameof(RadiusX), typeof(double), typeof(RadialGradientBrush), new PropertyMetadata(0.5));

	public static DependencyProperty RadiusYProperty { get; } = DependencyProperty.Register(
		nameof(RadiusY), typeof(double), typeof(RadialGradientBrush), new PropertyMetadata(0.5));

	public static DependencyProperty SpreadMethodProperty { get; } = DependencyProperty.Register(
		nameof(SpreadMethod), typeof(GradientSpreadMethod), typeof(RadialGradientBrush),
		new PropertyMetadata(GradientSpreadMethod.Pad));

	readonly GradientStopVector _stops = new GradientStopVector();

	public Point Center
	{
		get => (Point)GetValue(CenterProperty);
		set => SetValue(CenterProperty, value);
	}

	public Point GradientOrigin
	{
		get => (Point)GetValue(GradientOriginProperty);
		set => SetValue(GradientOriginProperty, value);
	}

	public IObservableVector<GradientStop> GradientStops
	{
		get
		{
			_stops.Changed = RefreshPeerBrush;
			return _stops;
		}
	}

	public BrushMappingMode MappingMode
	{
		get => (BrushMappingMode)GetValue(MappingModeProperty);
		set => SetValue(MappingModeProperty, value);
	}

	public double RadiusX
	{
		get => (double)GetValue(RadiusXProperty);
		set => SetValue(RadiusXProperty, value);
	}

	public double RadiusY
	{
		get => (double)GetValue(RadiusYProperty);
		set => SetValue(RadiusYProperty, value);
	}

	public GradientSpreadMethod SpreadMethod
	{
		get => (GradientSpreadMethod)GetValue(SpreadMethodProperty);
		set => SetValue(SpreadMethodProperty, value);
	}

	internal override WpfMedia.Brush? CreatePeerBrush() => new WpfMedia.RadialGradientBrush();

	internal override void UpdatePeerBrush(WpfMedia.Brush peer)
	{
		var brush = (WpfMedia.RadialGradientBrush)peer;
		brush.Center = new global::System.Windows.Point(Center.X, Center.Y);
		brush.GradientOrigin = new global::System.Windows.Point(GradientOrigin.X, GradientOrigin.Y);
		brush.RadiusX = RadiusX;
		brush.RadiusY = RadiusY;
		brush.MappingMode = (WpfMedia.BrushMappingMode)(MappingMode == BrushMappingMode.Absolute ? 0 : 1);
		brush.SpreadMethod = (WpfMedia.GradientSpreadMethod)(int)SpreadMethod;
		CopyStopsInSpace(brush);
	}
}

/// <summary>
/// Acrylic needs a backdrop to blur, which GTK does not offer: the brush is the tint colour at the tint opacity,
/// or the fallback colour when <see cref="AlwaysUseFallback"/> is set.
/// </summary>
public partial class AcrylicBrush : XamlCompositionBrushBase
{
	public AcrylicBrush()
	{
	}

	public static DependencyProperty AlwaysUseFallbackProperty { get; } = DependencyProperty.Register(
		nameof(AlwaysUseFallback), typeof(bool), typeof(AcrylicBrush), new PropertyMetadata(false));

	public static DependencyProperty TintColorProperty { get; } = DependencyProperty.Register(
		nameof(TintColor), typeof(Color), typeof(AcrylicBrush), new PropertyMetadata(default(Color)));

	public static DependencyProperty TintLuminosityOpacityProperty { get; } = DependencyProperty.Register(
		nameof(TintLuminosityOpacity), typeof(double?), typeof(AcrylicBrush), new PropertyMetadata(null!));

	public static DependencyProperty TintOpacityProperty { get; } = DependencyProperty.Register(
		nameof(TintOpacity), typeof(double), typeof(AcrylicBrush), new PropertyMetadata(1.0));

	public static DependencyProperty TintTransitionDurationProperty { get; } = DependencyProperty.Register(
		nameof(TintTransitionDuration), typeof(TimeSpan), typeof(AcrylicBrush),
		new PropertyMetadata(TimeSpan.FromMilliseconds(250)));

	public bool AlwaysUseFallback
	{
		get => (bool)GetValue(AlwaysUseFallbackProperty);
		set => SetValue(AlwaysUseFallbackProperty, value);
	}

	public Color TintColor
	{
		get => (Color)GetValue(TintColorProperty);
		set => SetValue(TintColorProperty, value);
	}

	public double? TintLuminosityOpacity
	{
		get => (double?)GetValue(TintLuminosityOpacityProperty);
		set => SetValue(TintLuminosityOpacityProperty, value!);
	}

	public double TintOpacity
	{
		get => (double)GetValue(TintOpacityProperty);
		set => SetValue(TintOpacityProperty, value);
	}

	public TimeSpan TintTransitionDuration
	{
		get => (TimeSpan)GetValue(TintTransitionDurationProperty);
		set => SetValue(TintTransitionDurationProperty, value);
	}

	/// <summary>The flat colour the brush stands in with.</summary>
	internal Color FlatColor
	{
		get
		{
			if (AlwaysUseFallback)
				return FallbackColor;
			var tint = TintColor;
			byte alpha = (byte)Math.Round(tint.A * Math.Max(0, Math.Min(1, TintOpacity)));
			return Color.FromArgb(alpha, tint.R, tint.G, tint.B);
		}
	}

	internal override WpfMedia.Brush? CreatePeerBrush() => new WpfMedia.SolidColorBrush();

	internal override void UpdatePeerBrush(WpfMedia.Brush peer) =>
		((WpfMedia.SolidColorBrush)peer).Color = FlatColor.ToWpf();
}
