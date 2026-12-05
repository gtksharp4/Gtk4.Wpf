using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls;

public partial class Panel
{
	/// <summary>The transitions of the children when they enter, leave or move; stored only.</summary>
	public TransitionCollection ChildrenTransitions { get; set; } = null!;
}

public partial class ItemsControl
{
	/// <summary>The transitions of the item containers; stored only.</summary>
	public TransitionCollection ItemContainerTransitions { get; set; } = null!;
}

public partial class ContentPresenter
{
	/// <summary>The transitions of the content when it changes; stored only.</summary>
	public TransitionCollection ContentTransitions { get; set; } = null!;
}
