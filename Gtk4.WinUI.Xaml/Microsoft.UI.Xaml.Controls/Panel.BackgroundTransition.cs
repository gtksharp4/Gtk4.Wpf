namespace Microsoft.UI.Xaml.Controls;

public partial class Panel
{
	/// <summary>How a change of <see cref="Background"/> animates; stored only (see <see cref="BrushTransition"/>).</summary>
	public BrushTransition BackgroundTransition { get; set; } = null!;
}

public partial class ContentPresenter
{
	/// <summary>How a change of <see cref="Background"/> animates; stored only (see <see cref="BrushTransition"/>).</summary>
	public BrushTransition BackgroundTransition { get; set; } = null!;
}
