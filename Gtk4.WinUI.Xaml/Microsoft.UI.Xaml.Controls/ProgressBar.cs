using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public partial class ProgressBar : RangeBase
{
	public ProgressBar()
	{
		ApplyFluentLook(ThemeResources.LookupTheme);
		SizeChanged += (s, e) => UpdateIndicator();
		Loaded += (s, e) => UpdateIndicator();
	}

	public static DependencyProperty IsIndeterminateProperty { get; } = DependencyProperty.Register(
		nameof(IsIndeterminate), typeof(bool), typeof(ProgressBar), new PropertyMetadata(false));

	public static DependencyProperty ShowErrorProperty { get; } = DependencyProperty.Register(
		nameof(ShowError), typeof(bool), typeof(ProgressBar), new PropertyMetadata(false));

	public static DependencyProperty ShowPausedProperty { get; } = DependencyProperty.Register(
		nameof(ShowPaused), typeof(bool), typeof(ProgressBar), new PropertyMetadata(false));

	public bool IsIndeterminate
	{
		get => (bool)GetValue(IsIndeterminateProperty);
		set => SetValue(IsIndeterminateProperty, value);
	}

	/// <summary>Stored; the error and paused colours need the control template.</summary>
	public bool ShowError
	{
		get => (bool)GetValue(ShowErrorProperty);
		set => SetValue(ShowErrorProperty, value);
	}

	public bool ShowPaused
	{
		get => (bool)GetValue(ShowPausedProperty);
		set => SetValue(ShowPausedProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new TemplatedProgressBarPeer();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsIndeterminateProperty)
			((WpfC.ProgressBar)Peer).IsIndeterminate = (bool)value!;
		if (dp == IsIndeterminateProperty || dp == ValueProperty || dp == MinimumProperty || dp == MaximumProperty)
			UpdateIndicator();
	}

	internal override void ApplyFluentLook(ElementTheme theme) =>
		ApplyLook(theme, "AccentFillColorDefaultBrush", "ControlStrongStrokeColorDefaultBrush", Transparent);
}
