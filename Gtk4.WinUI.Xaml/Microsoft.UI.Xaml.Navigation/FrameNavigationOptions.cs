using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Navigation;

/// <summary>The options of <c>Frame.NavigateToType</c> for one navigation.</summary>
public class FrameNavigationOptions
{
	public FrameNavigationOptions()
	{
	}

	/// <summary>Whether the page navigated away from is recorded in the back stack (default true).</summary>
	public bool IsNavigationStackEnabled { get; set; } = true;

	/// <summary>The transition to play for this navigation; null plays the default one.</summary>
	public NavigationTransitionInfo TransitionInfoOverride { get; set; } = null!;
}
