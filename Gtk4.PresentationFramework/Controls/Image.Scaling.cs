using System.Windows.Media;

namespace System.Windows.Controls;

public partial class Image
{
	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == RenderOptions.BitmapScalingModeProperty && _picture != null)
			_picture.QueueDraw();
	}

	// WPF's Unspecified scaling is Linear: plain bilinear sampling without a mipmap or box prefilter, which is sharper
	// (and more aliased) than GTK's default texture downscale. HighQuality/Fant is the smooth mode.
	internal static Gsk.ScalingFilter ToScalingFilter(BitmapScalingMode mode) =>
		mode switch
		{
			BitmapScalingMode.NearestNeighbor => Gsk.ScalingFilter.Nearest,
			BitmapScalingMode.Fant => Gsk.ScalingFilter.Trilinear,
			_ => Gsk.ScalingFilter.Linear,
		};

	// The rectangle a source is drawn in: the Stretch-scaled size (unrounded), centred in the slot on whole pixels (as GTK
	// places a picture; the measured CRM icon sits on the slot edge, not half a pixel in).
	internal static (double X, double Y, double Width, double Height) FitRect(
		Media.Stretch stretch, double slotWidth, double slotHeight, double sourceWidth, double sourceHeight)
	{
		double w = slotWidth, h = slotHeight;
		switch (stretch)
		{
			case Media.Stretch.None:
				w = sourceWidth;
				h = sourceHeight;
				break;
			case Media.Stretch.Uniform:
			case Media.Stretch.UniformToFill:
				double sx = slotWidth / sourceWidth, sy = slotHeight / sourceHeight;
				double scale = stretch == Media.Stretch.Uniform ? Math.Min(sx, sy) : Math.Max(sx, sy);
				w = sourceWidth * scale;
				h = sourceHeight * scale;
				break;
		}
		return (Math.Floor((slotWidth - w) / 2), Math.Floor((slotHeight - h) / 2), w, h);
	}
}
