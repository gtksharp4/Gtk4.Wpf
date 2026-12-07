namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// The UWP source of the acrylic backdrop. Neither source can be blurred on GTK (the brush is flat), so the value
/// is stored.
/// </summary>
public enum AcrylicBackgroundSource
{
	HostBackdrop = 0,
	Backdrop = 1,
}

public partial class AcrylicBrush
{
	public static DependencyProperty BackgroundSourceProperty { get; } = DependencyProperty.Register(
		nameof(BackgroundSource), typeof(AcrylicBackgroundSource), typeof(AcrylicBrush),
		new PropertyMetadata(AcrylicBackgroundSource.HostBackdrop));

	/// <summary>Stored only: the engine paints the flat tint either way.</summary>
	public AcrylicBackgroundSource BackgroundSource
	{
		get => (AcrylicBackgroundSource)GetValue(BackgroundSourceProperty);
		set => SetValue(BackgroundSourceProperty, value);
	}
}
