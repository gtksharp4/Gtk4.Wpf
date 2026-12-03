using Wpf = System.Windows;
using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public sealed class RepeatButton : ButtonBase
{
	public RepeatButton()
	{
		ApplyFluentLook(ThemeResources.LookupTheme);
	}

	public static DependencyProperty DelayProperty { get; } = DependencyProperty.Register(
		nameof(Delay), typeof(int), typeof(RepeatButton), new PropertyMetadata(250));

	public static DependencyProperty IntervalProperty { get; } = DependencyProperty.Register(
		nameof(Interval), typeof(int), typeof(RepeatButton), new PropertyMetadata(250));

	public int Delay
	{
		get => (int)GetValue(DelayProperty);
		set => SetValue(DelayProperty, value);
	}

	public int Interval
	{
		get => (int)GetValue(IntervalProperty);
		set => SetValue(IntervalProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() =>
		new WpfP.RepeatButton { Delay = 250, Interval = 250 };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == DelayProperty) ((WpfP.RepeatButton)Peer).Delay = (int)value!;
		else if (dp == IntervalProperty) ((WpfP.RepeatButton)Peer).Interval = (int)value!;
	}

	internal override void ApplyFluentLook(ElementTheme theme)
	{
		if (IsEnabled)
			ApplyLook(
				theme, "TextFillColorPrimaryBrush", "ControlFillColorDefaultBrush",
				"ControlStrokeColorDefaultBrush");
		else
			ApplyLook(
				theme, "TextFillColorDisabledBrush", "ControlFillColorDisabledBrush",
				"ControlStrokeColorDefaultBrush");
	}
}
