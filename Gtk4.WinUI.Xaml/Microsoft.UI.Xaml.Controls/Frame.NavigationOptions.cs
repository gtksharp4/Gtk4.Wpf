using System;
using Microsoft.UI.Xaml.Navigation;

namespace Microsoft.UI.Xaml.Controls;

public partial class Frame
{
	bool? _stackOverride;

	/// <summary>
	/// Navigates like <see cref="Navigate(Type, object)"/>, with options for this navigation only: whether the
	/// page it leaves is pushed on the back stack (instead of <see cref="IsNavigationStackEnabled"/>) and the
	/// transition to play (instead of the page's default). Null options behave like no options.
	/// </summary>
	public bool NavigateToType(Type sourcePageType, object parameter, FrameNavigationOptions navigationOptions)
	{
		if (navigationOptions == null)
			return Navigate(sourcePageType, parameter);
		_stackOverride = navigationOptions.IsNavigationStackEnabled;
		try
		{
			return Navigate(sourcePageType, parameter, navigationOptions.TransitionInfoOverride);
		}
		finally
		{
			_stackOverride = null;
		}
	}
}
