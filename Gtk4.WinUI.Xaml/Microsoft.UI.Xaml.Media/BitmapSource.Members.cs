namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>The dependency properties behind the read-only pixel size.</summary>
public partial class BitmapSource
{
	public static DependencyProperty PixelHeightProperty { get; } = DependencyProperty.Register(
		nameof(PixelHeight), typeof(int), typeof(BitmapSource), new PropertyMetadata(0));

	public static DependencyProperty PixelWidthProperty { get; } = DependencyProperty.Register(
		nameof(PixelWidth), typeof(int), typeof(BitmapSource), new PropertyMetadata(0));

	internal override bool TryGetComputed(DependencyProperty dp, out object? value)
	{
		if (dp == PixelHeightProperty)
			value = PixelHeight;
		else if (dp == PixelWidthProperty)
			value = PixelWidth;
		else
			return base.TryGetComputed(dp, out value);
		return true;
	}
}

public sealed partial class BitmapImage
{
	bool _notifiedPlaying;
	bool _notifiedAnimated;

	public static DependencyProperty IsAnimatedBitmapProperty { get; } = DependencyProperty.Register(
		nameof(IsAnimatedBitmap), typeof(bool), typeof(BitmapImage), new PropertyMetadata(false));

	public static DependencyProperty IsPlayingProperty { get; } = DependencyProperty.Register(
		nameof(IsPlaying), typeof(bool), typeof(BitmapImage), new PropertyMetadata(false));

	internal override bool TryGetComputed(DependencyProperty dp, out object? value)
	{
		if (dp == IsAnimatedBitmapProperty)
			value = IsAnimatedBitmap;
		else if (dp == IsPlayingProperty)
			value = IsPlaying;
		else
			return base.TryGetComputed(dp, out value);
		return true;
	}

	/// <summary>Tells the watchers of IsPlaying and IsAnimatedBitmap about a change of the animation.</summary>
	void NotifyAnimationState()
	{
		bool playing = IsPlaying, animated = IsAnimatedBitmap;
		if (playing != _notifiedPlaying)
		{
			_notifiedPlaying = playing;
			RaiseComputedChanged(IsPlayingProperty, !playing, playing);
		}
		if (animated != _notifiedAnimated)
		{
			_notifiedAnimated = animated;
			RaiseComputedChanged(IsAnimatedBitmapProperty, !animated, animated);
		}
	}
}
