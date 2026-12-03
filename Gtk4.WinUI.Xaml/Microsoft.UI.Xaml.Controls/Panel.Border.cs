using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>BorderBrush, BorderThickness and CornerRadius of the Grid (declared on Grid and StackPanel, not on Panel).</summary>
public partial class Grid
{
	public static DependencyProperty BorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(BorderBrush), typeof(Brush), typeof(Grid), new PropertyMetadata(null!));

	public static DependencyProperty BorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(BorderThickness), typeof(Thickness), typeof(Grid), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty CornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CornerRadius), typeof(CornerRadius), typeof(Grid), new PropertyMetadata(default(CornerRadius)));

	public Brush BorderBrush
	{
		get => (Brush)GetValue(BorderBrushProperty);
		set => SetValue(BorderBrushProperty, value);
	}

	public Thickness BorderThickness
	{
		get => (Thickness)GetValue(BorderThicknessProperty);
		set => SetValue(BorderThicknessProperty, value);
	}

	public CornerRadius CornerRadius
	{
		get => (CornerRadius)GetValue(CornerRadiusProperty);
		set => SetValue(CornerRadiusProperty, value);
	}

	/// <summary>The space the tracks keep clear of the edge: the padding plus the border.</summary>
	Thickness Inset => new Thickness(Padding.Left + BorderThickness.Left, Padding.Top + BorderThickness.Top,
		Padding.Right + BorderThickness.Right, Padding.Bottom + BorderThickness.Bottom);

	void OnBorderChanged(DependencyProperty dp)
	{
		((BorderedGrid)Peer).SetBorder(PanelBorder.Css(BorderBrush, BorderThickness, CornerRadius));
		if (dp == BorderThicknessProperty)
			OnPaddingChanged();
	}
}

public partial class StackPanel
{
	public static DependencyProperty BorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(BorderBrush), typeof(Brush), typeof(StackPanel), new PropertyMetadata(null!));

	public static DependencyProperty BorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(BorderThickness), typeof(Thickness), typeof(StackPanel), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty CornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CornerRadius), typeof(CornerRadius), typeof(StackPanel), new PropertyMetadata(default(CornerRadius)));

	public Brush BorderBrush
	{
		get => (Brush)GetValue(BorderBrushProperty);
		set => SetValue(BorderBrushProperty, value);
	}

	public Thickness BorderThickness
	{
		get => (Thickness)GetValue(BorderThicknessProperty);
		set => SetValue(BorderThicknessProperty, value);
	}

	public CornerRadius CornerRadius
	{
		get => (CornerRadius)GetValue(CornerRadiusProperty);
		set => SetValue(CornerRadiusProperty, value);
	}

	void OnBorderChanged()
	{
		var peer = (SpacedStackPanel)Peer;
		peer.SetBorder(BorderThickness.ToWpf(), PanelBorder.Css(BorderBrush, BorderThickness, CornerRadius));
	}
}
