using Microsoft.UI.Xaml.Media;
using WpfS = System.Windows.Shapes;

namespace Microsoft.UI.Xaml.Shapes;

public partial class Shape
{
	public static DependencyProperty StretchProperty { get; } = DependencyProperty.Register(
		nameof(Stretch), typeof(Stretch), typeof(Shape), new PropertyMetadata(Stretch.None));

	public static DependencyProperty StrokeDashArrayProperty { get; } = DependencyProperty.Register(
		nameof(StrokeDashArray), typeof(DoubleCollection), typeof(Shape), new PropertyMetadata(null!));

	public static DependencyProperty StrokeDashCapProperty { get; } = DependencyProperty.Register(
		nameof(StrokeDashCap), typeof(PenLineCap), typeof(Shape), new PropertyMetadata(PenLineCap.Flat));

	public static DependencyProperty StrokeDashOffsetProperty { get; } = DependencyProperty.Register(
		nameof(StrokeDashOffset), typeof(double), typeof(Shape), new PropertyMetadata(0.0));

	public static DependencyProperty StrokeEndLineCapProperty { get; } = DependencyProperty.Register(
		nameof(StrokeEndLineCap), typeof(PenLineCap), typeof(Shape), new PropertyMetadata(PenLineCap.Flat));

	public static DependencyProperty StrokeLineJoinProperty { get; } = DependencyProperty.Register(
		nameof(StrokeLineJoin), typeof(PenLineJoin), typeof(Shape), new PropertyMetadata(PenLineJoin.Miter));

	public static DependencyProperty StrokeMiterLimitProperty { get; } = DependencyProperty.Register(
		nameof(StrokeMiterLimit), typeof(double), typeof(Shape), new PropertyMetadata(10.0));

	public static DependencyProperty StrokeStartLineCapProperty { get; } = DependencyProperty.Register(
		nameof(StrokeStartLineCap), typeof(PenLineCap), typeof(Shape), new PropertyMetadata(PenLineCap.Flat));

	public Stretch Stretch
	{
		get => (Stretch)GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
	}

	public DoubleCollection StrokeDashArray
	{
		get => (DoubleCollection)GetValue(StrokeDashArrayProperty);
		set => SetValue(StrokeDashArrayProperty, value);
	}

	public PenLineCap StrokeDashCap
	{
		get => (PenLineCap)GetValue(StrokeDashCapProperty);
		set => SetValue(StrokeDashCapProperty, value);
	}

	public double StrokeDashOffset
	{
		get => (double)GetValue(StrokeDashOffsetProperty);
		set => SetValue(StrokeDashOffsetProperty, value);
	}

	public PenLineCap StrokeEndLineCap
	{
		get => (PenLineCap)GetValue(StrokeEndLineCapProperty);
		set => SetValue(StrokeEndLineCapProperty, value);
	}

	public PenLineJoin StrokeLineJoin
	{
		get => (PenLineJoin)GetValue(StrokeLineJoinProperty);
		set => SetValue(StrokeLineJoinProperty, value);
	}

	public double StrokeMiterLimit
	{
		get => (double)GetValue(StrokeMiterLimitProperty);
		set => SetValue(StrokeMiterLimitProperty, value);
	}

	public PenLineCap StrokeStartLineCap
	{
		get => (PenLineCap)GetValue(StrokeStartLineCapProperty);
		set => SetValue(StrokeStartLineCapProperty, value);
	}

	void ApplyStrokeToPeer(WpfS.Shape peer, DependencyProperty dp, object? value)
	{
		if (dp == StretchProperty) peer.Stretch = (global::System.Windows.Media.Stretch)(int)(Stretch)value!;
		else if (dp == StrokeDashArrayProperty)
		{
			if (value is DoubleCollection dashes)
			{
				dashes.Changed = () => peer.StrokeDashArray = ToWpfDashes(dashes);
				peer.StrokeDashArray = ToWpfDashes(dashes);
			}
			else peer.StrokeDashArray = null!;
		}
		else if (dp == StrokeDashCapProperty) peer.StrokeDashCap = DashCap((PenLineCap)value!);
		else if (dp == StrokeDashOffsetProperty) peer.StrokeDashOffset = (double)value!;
		else if (dp == StrokeEndLineCapProperty) peer.StrokeEndLineCap = (global::System.Windows.Media.PenLineCap)(int)(PenLineCap)value!;
		else if (dp == StrokeStartLineCapProperty) peer.StrokeStartLineCap = (global::System.Windows.Media.PenLineCap)(int)(PenLineCap)value!;
		else if (dp == StrokeLineJoinProperty) peer.StrokeLineJoin = (global::System.Windows.Media.PenLineJoin)(int)(PenLineJoin)value!;
		else if (dp == StrokeMiterLimitProperty) peer.StrokeMiterLimit = (double)value!;
	}

	static global::System.Windows.Media.PenDashCap DashCap(PenLineCap cap) => cap switch
	{
		PenLineCap.Round => global::System.Windows.Media.PenDashCap.Round,
		PenLineCap.Triangle => global::System.Windows.Media.PenDashCap.Triangle,
		_ => global::System.Windows.Media.PenDashCap.Flat,
	};

	static global::System.Windows.Media.DoubleCollection ToWpfDashes(DoubleCollection dashes)
	{
		var wpf = new global::System.Windows.Media.DoubleCollection();
		foreach (var d in dashes)
			wpf.Add(d);
		return wpf;
	}
}
