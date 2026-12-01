namespace System.Windows.Controls;

public partial class ContentControl
{
	// WPF arranges the content in the whole control when VerticalContentAlignment is Stretch (UserControl's
	// default). A homogeneous GTK box gives its one visible child the full height instead of its natural one.
	internal void ApplyContentFill()
	{
		if (_box != null) _box.Homogeneous = VerticalContentAlignment == VerticalAlignment.Stretch;
	}

	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == VerticalContentAlignmentProperty) ApplyContentFill();
	}

	// The label shows text content only: an empty GTK label still takes a line of height above a hosted element.
	void ShowLabel(bool visible)
	{
		if (_label != null) _label.Visible = visible;
	}
}
