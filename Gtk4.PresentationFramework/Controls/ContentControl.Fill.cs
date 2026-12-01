namespace System.Windows.Controls;

public partial class ContentControl
{
	// WPF arranges the content in the whole control when VerticalContentAlignment is Stretch (UserControl's
	// default). A homogeneous GTK box gives its one visible child the full height instead of its natural one.
	internal void ApplyContentFill()
	{
		if (_box != null && _box.Orientation == Gtk.Orientation.Vertical)
			_box.Homogeneous = VerticalContentAlignment == VerticalAlignment.Stretch;
		ApplyTextAlignment();
	}

	// WPF places text content by HorizontalContentAlignment (Left unless a style says otherwise): the label spans
	// the content area and aligns its text in it. A horizontal box (Label's) gives its one visible child the full
	// width only when homogeneous, so it is while the text is shown.
	void ApplyTextAlignment()
	{
		if (_label == null) return;
		_label.Xalign = HorizontalContentAlignment switch
		{
			HorizontalAlignment.Center => 0.5f,
			HorizontalAlignment.Right => 1f,
			_ => 0f,
		};
		if (_box != null && _box.Orientation == Gtk.Orientation.Horizontal) _box.Homogeneous = _label.Visible;
		ApplyTextInset(_label);
	}

	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == VerticalContentAlignmentProperty || e.Property == HorizontalContentAlignmentProperty
			|| e.Property == PaddingProperty)
			ApplyContentFill();
	}

	/// <summary>Insets and vertically places the text label (Label: Padding and VerticalContentAlignment).</summary>
	internal virtual void ApplyTextInset(Gtk.Label label)
	{
	}

	// The label shows text content only: an empty GTK label still takes a line of height above a hosted element.
	void ShowLabel(bool visible)
	{
		if (_label == null) return;
		_label.Visible = visible;
		ApplyTextAlignment();
	}
}
