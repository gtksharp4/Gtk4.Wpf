namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	public static DependencyProperty UseSystemFocusVisualsProperty { get; } = DependencyProperty.Register(
		nameof(UseSystemFocusVisuals), typeof(bool), typeof(Control), new PropertyMetadata(false));

	/// <summary>
	/// Whether the control uses the system focus rectangle instead of a template's own focus visuals. Stored and
	/// bindable like WinUI's; the GTK engine draws its own focus ring either way.
	/// </summary>
	public bool UseSystemFocusVisuals
	{
		get => (bool)GetValue(UseSystemFocusVisualsProperty);
		set => SetValue(UseSystemFocusVisualsProperty, value);
	}
}
