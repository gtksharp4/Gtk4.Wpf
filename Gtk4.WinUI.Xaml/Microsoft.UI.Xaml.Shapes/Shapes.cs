using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfS = System.Windows.Shapes;

namespace Microsoft.UI.Xaml.Shapes;

public partial class Shape : FrameworkElement
{
	protected Shape()
	{
	}

	public static DependencyProperty FillProperty { get; } = DependencyProperty.Register(
		nameof(Fill), typeof(Brush), typeof(Shape), new PropertyMetadata(null!));

	public static DependencyProperty StrokeProperty { get; } = DependencyProperty.Register(
		nameof(Stroke), typeof(Brush), typeof(Shape), new PropertyMetadata(null!));

	public static DependencyProperty StrokeThicknessProperty { get; } = DependencyProperty.Register(
		nameof(StrokeThickness), typeof(double), typeof(Shape), new PropertyMetadata(1.0));

	public Brush Fill
	{
		get => (Brush)GetValue(FillProperty);
		set => SetValue(FillProperty, value);
	}

	public Brush Stroke
	{
		get => (Brush)GetValue(StrokeProperty);
		set => SetValue(StrokeProperty, value);
	}

	public double StrokeThickness
	{
		get => (double)GetValue(StrokeThicknessProperty);
		set => SetValue(StrokeThicknessProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfS.Rectangle();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfS.Shape)Peer;
		ApplyStrokeToPeer(peer, dp, value);
		if (dp == FillProperty) peer.Fill = ((Brush?)value).ToWpf();
		else if (dp == StrokeProperty) peer.Stroke = ((Brush?)value).ToWpf();
		else if (dp == StrokeThicknessProperty) peer.StrokeThickness = (double)value!;
	}
}

public sealed class Rectangle : Shape
{
	public Rectangle()
	{
	}

	public static DependencyProperty RadiusXProperty { get; } = DependencyProperty.Register(
		nameof(RadiusX), typeof(double), typeof(Rectangle), new PropertyMetadata(0.0));

	public static DependencyProperty RadiusYProperty { get; } = DependencyProperty.Register(
		nameof(RadiusY), typeof(double), typeof(Rectangle), new PropertyMetadata(0.0));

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

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfS.Rectangle)Peer;
		if (dp == RadiusXProperty) peer.RadiusX = (double)value!;
		else if (dp == RadiusYProperty) peer.RadiusY = (double)value!;
	}
}
