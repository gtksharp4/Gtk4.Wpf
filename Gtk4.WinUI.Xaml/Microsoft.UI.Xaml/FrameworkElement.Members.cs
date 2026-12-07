using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml;

/// <summary>The focus-visual properties and the dependency properties behind ActualWidth and ActualHeight.</summary>
public partial class FrameworkElement
{
	double _notifiedWidth;
	double _notifiedHeight;
	bool _actualSizeWatched;

	public static DependencyProperty ActualWidthProperty { get; } = DependencyProperty.Register(
		nameof(ActualWidth), typeof(double), typeof(FrameworkElement), new PropertyMetadata(0.0));

	public static DependencyProperty ActualHeightProperty { get; } = DependencyProperty.Register(
		nameof(ActualHeight), typeof(double), typeof(FrameworkElement), new PropertyMetadata(0.0));

	public static DependencyProperty FocusVisualMarginProperty { get; } = DependencyProperty.Register(
		nameof(FocusVisualMargin), typeof(Thickness), typeof(FrameworkElement), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty FocusVisualPrimaryBrushProperty { get; } = DependencyProperty.Register(
		nameof(FocusVisualPrimaryBrush), typeof(Brush), typeof(FrameworkElement), new PropertyMetadata(null!));

	public static DependencyProperty FocusVisualPrimaryThicknessProperty { get; } = DependencyProperty.Register(
		nameof(FocusVisualPrimaryThickness), typeof(Thickness), typeof(FrameworkElement),
		new PropertyMetadata(new Thickness(2)));

	public static DependencyProperty FocusVisualSecondaryBrushProperty { get; } = DependencyProperty.Register(
		nameof(FocusVisualSecondaryBrush), typeof(Brush), typeof(FrameworkElement), new PropertyMetadata(null!));

	public static DependencyProperty FocusVisualSecondaryThicknessProperty { get; } = DependencyProperty.Register(
		nameof(FocusVisualSecondaryThickness), typeof(Thickness), typeof(FrameworkElement),
		new PropertyMetadata(new Thickness(1)));

	/// <summary>
	/// The focus visual's margin and its two brushes and thicknesses are stored and bindable like WinUI's. The GTK
	/// engine draws its own focus ring, which they do not change.
	/// </summary>
	public Thickness FocusVisualMargin
	{
		get => (Thickness)GetValue(FocusVisualMarginProperty);
		set => SetValue(FocusVisualMarginProperty, value);
	}

	/// <summary>See <see cref="FocusVisualMargin"/>.</summary>
	public Brush FocusVisualPrimaryBrush
	{
		get => (Brush)GetValue(FocusVisualPrimaryBrushProperty);
		set => SetValue(FocusVisualPrimaryBrushProperty, value);
	}

	/// <summary>See <see cref="FocusVisualMargin"/>.</summary>
	public Thickness FocusVisualPrimaryThickness
	{
		get => (Thickness)GetValue(FocusVisualPrimaryThicknessProperty);
		set => SetValue(FocusVisualPrimaryThicknessProperty, value);
	}

	/// <summary>See <see cref="FocusVisualMargin"/>.</summary>
	public Brush FocusVisualSecondaryBrush
	{
		get => (Brush)GetValue(FocusVisualSecondaryBrushProperty);
		set => SetValue(FocusVisualSecondaryBrushProperty, value);
	}

	/// <summary>See <see cref="FocusVisualMargin"/>.</summary>
	public Thickness FocusVisualSecondaryThickness
	{
		get => (Thickness)GetValue(FocusVisualSecondaryThicknessProperty);
		set => SetValue(FocusVisualSecondaryThicknessProperty, value);
	}

	internal override bool TryGetComputed(DependencyProperty dp, out object? value)
	{
		if (dp == ActualWidthProperty)
			value = ActualWidth;
		else if (dp == ActualHeightProperty)
			value = ActualHeight;
		else
			return base.TryGetComputed(dp, out value);
		return true;
	}

	internal override void OnWatchRegistered(DependencyProperty dp)
	{
		if ((dp == ActualWidthProperty || dp == ActualHeightProperty) && !_actualSizeWatched)
		{
			_actualSizeWatched = true;
			_notifiedWidth = ActualWidth;
			_notifiedHeight = ActualHeight;
			Peer.SizeChanged += (s, e) => NotifyActualSizeChanged();
		}
		base.OnWatchRegistered(dp);
	}

	void NotifyActualSizeChanged()
	{
		double width = ActualWidth, height = ActualHeight;
		double oldWidth = _notifiedWidth, oldHeight = _notifiedHeight;
		_notifiedWidth = width;
		_notifiedHeight = height;
		if (width != oldWidth)
			RaiseComputedChanged(ActualWidthProperty, oldWidth, width);
		if (height != oldHeight)
			RaiseComputedChanged(ActualHeightProperty, oldHeight, height);
	}
}
