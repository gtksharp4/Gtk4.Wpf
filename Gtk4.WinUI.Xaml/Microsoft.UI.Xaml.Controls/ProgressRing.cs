using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public partial class ProgressRing : Control
{
	public ProgressRing()
	{
		Peer.Width = 32;
		Peer.Height = 32;
		ApplyFluentLook(ThemeResources.LookupTheme);
		Configure();
		SizeChanged += (s, e) => UpdateTemplateSettings();
	}

	public static DependencyProperty IsActiveProperty { get; } = DependencyProperty.Register(
		nameof(IsActive), typeof(bool), typeof(ProgressRing), new PropertyMetadata(true));

	public static DependencyProperty IsIndeterminateProperty { get; } = DependencyProperty.Register(
		nameof(IsIndeterminate), typeof(bool), typeof(ProgressRing), new PropertyMetadata(true));

	public static DependencyProperty MinimumProperty { get; } = DependencyProperty.Register(
		nameof(Minimum), typeof(double), typeof(ProgressRing), new PropertyMetadata(0.0));

	public static DependencyProperty MaximumProperty { get; } = DependencyProperty.Register(
		nameof(Maximum), typeof(double), typeof(ProgressRing), new PropertyMetadata(100.0));

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(double), typeof(ProgressRing), new PropertyMetadata(0.0));

	/// <summary>Whether the ring is shown and, when indeterminate, turning.</summary>
	public bool IsActive
	{
		get => (bool)GetValue(IsActiveProperty);
		set => SetValue(IsActiveProperty, value);
	}

	public bool IsIndeterminate
	{
		get => (bool)GetValue(IsIndeterminateProperty);
		set => SetValue(IsIndeterminateProperty, value);
	}

	public double Minimum
	{
		get => (double)GetValue(MinimumProperty);
		set => SetValue(MinimumProperty, value);
	}

	public double Maximum
	{
		get => (double)GetValue(MaximumProperty);
		set => SetValue(MaximumProperty, value);
	}

	public double Value
	{
		get => (double)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new SpinnerPeer();

	internal SpinnerPeer Spinner => (SpinnerPeer)Peer;

	void Configure()
	{
		double range = Maximum - Minimum;
		Spinner.Configure(IsActive, IsIndeterminate, range <= 0 ? 0 : (Value - Minimum) / range);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsActiveProperty || dp == IsIndeterminateProperty || dp == MinimumProperty
			|| dp == MaximumProperty || dp == ValueProperty)
			Configure();
	}

	internal override void ApplyFluentLook(ElementTheme theme) =>
		ApplyLook(theme, "AccentFillColorDefaultBrush", null, null);
}
