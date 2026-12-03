namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>Values a ComboBox template reads: the drop-down geometry the ComboBox computes when it opens.</summary>
public sealed class ComboBoxTemplateSettings : DependencyObject
{
	internal ComboBoxTemplateSettings()
	{
	}

	public double DropDownClosedHeight { get; internal set; }

	public double DropDownContentMinWidth { get; internal set; }

	public double DropDownOffset { get; internal set; }

	public double DropDownOpenedHeight { get; internal set; }

	public AnimationDirection SelectedItemDirection { get; internal set; }
}

public enum AnimationDirection
{
	Left = 0,
	Top = 1,
	Right = 2,
	Bottom = 3,
}
