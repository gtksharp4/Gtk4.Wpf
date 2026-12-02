namespace System.Windows.Controls;

public partial class Image
{
	/// <inheritdoc/>
	protected override Size MeasureOverride(Size availableSize)
	{
		RaiseInitialDpiChanged();
		return MeasureArrange(availableSize);
	}

	/// <inheritdoc/>
	protected override Size ArrangeOverride(Size finalSize) => MeasureArrange(finalSize);

	// WPF Image.MeasureArrangeHelper: the source's device-independent size scaled by Stretch/StretchDirection.
	Size MeasureArrange(Size input)
	{
		// Every ImageSource sizes itself (DrawingImage from its drawing bounds), as WPF does.
		if (Source is not { } source)
			return new Size(0, 0);
		var natural = new Size(source.Width, source.Height);
		var scale = ComputeScaleFactor(input, natural, Stretch, StretchDirection);
		return new Size(natural.Width * scale.Width, natural.Height * scale.Height);
	}

	// WPF Viewbox.ComputeScaleFactor.
	static Size ComputeScaleFactor(Size available, Size content, Media.Stretch stretch, StretchDirection direction)
	{
		double scaleX = 1.0, scaleY = 1.0;
		bool constrainedWidth = !double.IsPositiveInfinity(available.Width);
		bool constrainedHeight = !double.IsPositiveInfinity(available.Height);
		if (stretch == Media.Stretch.None || (!constrainedWidth && !constrainedHeight))
			return new Size(scaleX, scaleY);

		scaleX = content.Width == 0 ? 0.0 : available.Width / content.Width;
		scaleY = content.Height == 0 ? 0.0 : available.Height / content.Height;
		if (!constrainedWidth)
			scaleX = scaleY;
		else if (!constrainedHeight)
			scaleY = scaleX;
		else if (stretch == Media.Stretch.Uniform)
			scaleX = scaleY = Math.Min(scaleX, scaleY);
		else if (stretch == Media.Stretch.UniformToFill)
			scaleX = scaleY = Math.Max(scaleX, scaleY);

		switch (direction)
		{
			case StretchDirection.UpOnly:
				scaleX = Math.Max(1.0, scaleX);
				scaleY = Math.Max(1.0, scaleY);
				break;
			case StretchDirection.DownOnly:
				scaleX = Math.Min(1.0, scaleX);
				scaleY = Math.Min(1.0, scaleY);
				break;
		}
		return new Size(scaleX, scaleY);
	}
}

public partial class Image
{
	/// <inheritdoc/>
	internal override void QueueSlotResize() => _picture?.QueueResize();

	// A picture's natural size is its paintable's, so a wide image would widen a fixed Grid track; WPF clips it to
	// the slot instead (see FrameworkElement.CapMeasure).
	[Gtk.CssName("picture")]
	sealed class SlotCappedPicture : Gtk.Picture
	{
		readonly Image _owner;

		internal SlotCappedPicture(Image owner)
		{
			_owner = owner;
			Name = "GtkSlotCappedPicture";
			Overflow = Gtk.Overflow.Hidden; // a picture paints within its allocation, so this never cuts ink
		}

		protected override void OnMeasure(Gtk.Orientation orientation, int forSize, out int minimum, out int natural,
			out int minimumBaseline, out int naturalBaseline)
		{
			// WPF sizes an Image with an explicit Width/Height to exactly that and stretches the source inside (the
			// size request alone is only a minimum, so a 128 px bitmap would win over Width="24"). With one side
			// given, the other follows the source's aspect, as GTK computes for that size.
			bool horizontal = orientation == Gtk.Orientation.Horizontal;
			double own = horizontal ? _owner.Width : _owner.Height;
			double other = horizontal ? _owner.Height : _owner.Width;
			if (forSize < 0 && !double.IsNaN(other)) forSize = (int)Math.Round(other);
			base.OnMeasure(orientation, forSize, out minimum, out natural, out minimumBaseline, out naturalBaseline);
			if (!double.IsNaN(own))
			{
				minimum = natural = (int)Math.Round(Math.Max(0, own));
				return;
			}
			_owner.CapMeasure(orientation, ref minimum, ref natural);
		}

		protected override void OnSnapshot(Gtk.Snapshot snapshot)
		{
			// GTK's picture scales a texture with its default filter; WPF's BitmapScalingMode decides it instead.
			if (Paintable is not Gdk.Texture texture || texture.Width <= 0 || texture.Height <= 0 || Width <= 0
				|| Height <= 0)
			{
				base.OnSnapshot(snapshot);
				return;
			}
			var (x, y, w, h) = FitRect(_owner.Stretch, Width, Height, texture.Width, texture.Height);
			using var rect = Graphene.Rect.Alloc();
			rect.Init((float)x, (float)y, (float)w, (float)h);
			snapshot.AppendScaledTexture(texture, ToScalingFilter(Media.RenderOptions.GetBitmapScalingMode(_owner)), rect);
		}
	}
}
