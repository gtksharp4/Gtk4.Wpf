using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Images that draw the items of a <see cref="RatingControl"/>, in place of glyphs. An item shows the image of its
/// state: <see cref="Image"/> when set, <see cref="UnsetImage"/> when not, <see cref="PlaceholderImage"/> for a
/// placeholder value, <see cref="PointerOverImage"/> and <see cref="PointerOverPlaceholderImage"/> under the pointer and
/// <see cref="DisabledImage"/> when the control is disabled. A state without an image shows <see cref="Image"/>, except
/// the unset state, which shows nothing.
/// </summary>
public class RatingItemImageInfo : RatingItemInfo
{
	public RatingItemImageInfo()
	{
	}

	public static DependencyProperty DisabledImageProperty { get; } = DependencyProperty.Register(
		nameof(DisabledImage), typeof(ImageSource), typeof(RatingItemImageInfo), new PropertyMetadata(null!, OnImageChanged));

	public static DependencyProperty ImageProperty { get; } = DependencyProperty.Register(
		nameof(Image), typeof(ImageSource), typeof(RatingItemImageInfo), new PropertyMetadata(null!, OnImageChanged));

	public static DependencyProperty PlaceholderImageProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderImage), typeof(ImageSource), typeof(RatingItemImageInfo), new PropertyMetadata(null!, OnImageChanged));

	public static DependencyProperty PointerOverImageProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverImage), typeof(ImageSource), typeof(RatingItemImageInfo), new PropertyMetadata(null!, OnImageChanged));

	public static DependencyProperty PointerOverPlaceholderImageProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverPlaceholderImage), typeof(ImageSource), typeof(RatingItemImageInfo),
		new PropertyMetadata(null!, OnImageChanged));

	public static DependencyProperty UnsetImageProperty { get; } = DependencyProperty.Register(
		nameof(UnsetImage), typeof(ImageSource), typeof(RatingItemImageInfo), new PropertyMetadata(null!, OnImageChanged));

	public ImageSource DisabledImage
	{
		get => (ImageSource)GetValue(DisabledImageProperty);
		set => SetValue(DisabledImageProperty, value);
	}

	/// <summary>The image of a set item.</summary>
	public ImageSource Image
	{
		get => (ImageSource)GetValue(ImageProperty);
		set => SetValue(ImageProperty, value);
	}

	public ImageSource PlaceholderImage
	{
		get => (ImageSource)GetValue(PlaceholderImageProperty);
		set => SetValue(PlaceholderImageProperty, value);
	}

	public ImageSource PointerOverImage
	{
		get => (ImageSource)GetValue(PointerOverImageProperty);
		set => SetValue(PointerOverImageProperty, value);
	}

	public ImageSource PointerOverPlaceholderImage
	{
		get => (ImageSource)GetValue(PointerOverPlaceholderImageProperty);
		set => SetValue(PointerOverPlaceholderImageProperty, value);
	}

	/// <summary>The image of an item that is not set.</summary>
	public ImageSource UnsetImage
	{
		get => (ImageSource)GetValue(UnsetImageProperty);
		set => SetValue(UnsetImageProperty, value);
	}

	/// <summary>The rating controls that draw with this info, told when an image changes.</summary>
	internal global::System.Action? Invalidated { get; set; }

	static void OnImageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((RatingItemImageInfo)d).Invalidated?.Invoke();
}
