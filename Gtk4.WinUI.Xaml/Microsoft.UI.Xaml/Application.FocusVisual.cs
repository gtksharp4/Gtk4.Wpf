namespace Microsoft.UI.Xaml;

public partial class Application
{
	/// <summary>
	/// Stored and not applied: the layer draws one kind of focus visual, whatever the kind says. Defaults to
	/// <see cref="Microsoft.UI.Xaml.FocusVisualKind.DottedLine"/>.
	/// </summary>
	public FocusVisualKind FocusVisualKind { get; set; } = FocusVisualKind.DottedLine;

	/// <summary>
	/// Stored and not applied: the layer does not recolor elements in a high contrast theme, whatever the value says.
	/// Defaults to <see cref="ApplicationHighContrastAdjustment.Auto"/>.
	/// </summary>
	public ApplicationHighContrastAdjustment HighContrastAdjustment { get; set; } =
		ApplicationHighContrastAdjustment.Auto;
}
