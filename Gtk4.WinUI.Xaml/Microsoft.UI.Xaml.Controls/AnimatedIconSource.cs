namespace Microsoft.UI.Xaml.Controls;

/// <summary>The icon source of an <see cref="AnimatedIcon"/>: the animated visual with its fallback.</summary>
public partial class AnimatedIconSource : IconSource
{
	public AnimatedIconSource()
	{
	}

	public static DependencyProperty FallbackIconSourceProperty { get; } = DependencyProperty.Register(
		nameof(FallbackIconSource), typeof(IconSource), typeof(AnimatedIconSource), new PropertyMetadata(null!));

	public static DependencyProperty MirroredWhenRightToLeftProperty { get; } = DependencyProperty.Register(
		nameof(MirroredWhenRightToLeft), typeof(bool), typeof(AnimatedIconSource), new PropertyMetadata(false));

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(IAnimatedVisualSource2), typeof(AnimatedIconSource), new PropertyMetadata(null!));

	public IconSource FallbackIconSource
	{
		get => (IconSource)GetValue(FallbackIconSourceProperty);
		set => SetValue(FallbackIconSourceProperty, value);
	}

	/// <summary>Stored only, as on AnimatedIcon.</summary>
	public bool MirroredWhenRightToLeft
	{
		get => (bool)GetValue(MirroredWhenRightToLeftProperty);
		set => SetValue(MirroredWhenRightToLeftProperty, value);
	}

	public IAnimatedVisualSource2 Source
	{
		get => (IAnimatedVisualSource2)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}
}
