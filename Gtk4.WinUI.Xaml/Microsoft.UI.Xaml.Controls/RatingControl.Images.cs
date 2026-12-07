using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Drawing the items of a rating with the images of a <see cref="RatingItemImageInfo"/>.</summary>
public partial class RatingControl
{
	void Update()
	{
		UpdateGlyphs();
		UpdateImages();
	}

	void HookInfo()
	{
		if (_hookedInfo != null)
			_hookedInfo.Invalidated = null;
		_hookedInfo = ItemInfo as RatingItemImageInfo;
		if (_hookedInfo != null)
			_hookedInfo.Invalidated = UpdateImages;
	}

	/// <summary>In image mode each item shows the image of its state in place of its glyph; otherwise the glyphs show.</summary>
	void UpdateImages()
	{
		var info = ItemInfo as RatingItemImageInfo;
		double value = Value;
		int placeholderCount = (int)global::System.Math.Round(PlaceholderValue, global::System.MidpointRounding.AwayFromZero);
		bool hovering = _hover > 0 && !IsReadOnly && IsEnabled;
		for (int i = 0; i < _items.Count; i++)
		{
			int index = i + 1;
			ImageSource? source = null;
			if (info != null)
			{
				if (hovering)
				{
					bool on = index <= _hover;
					source = !on ? info.UnsetImage
						: value < 0 && placeholderCount > 0 && info.PointerOverPlaceholderImage != null
							? info.PointerOverPlaceholderImage
							: info.PointerOverImage ?? info.Image;
				}
				else if (value >= 0)
					source = index <= (int)value ? (IsEnabled ? info.Image : info.DisabledImage ?? info.Image) : info.UnsetImage;
				else if (placeholderCount > 0 && index <= placeholderCount)
					source = info.PlaceholderImage ?? info.Image;
				else
					source = info.UnsetImage;
			}
			_images[i].Source = source!;
			_images[i].Visibility = info != null && source != null ? Visibility.Visible : Visibility.Collapsed;
			_items[i].Visibility = info == null ? Visibility.Visible : Visibility.Collapsed;
		}
	}

	/// <summary>The image drawn for each item, for tests.</summary>
	internal global::System.Collections.Generic.IReadOnlyList<Image> ItemImages => _images;
}
