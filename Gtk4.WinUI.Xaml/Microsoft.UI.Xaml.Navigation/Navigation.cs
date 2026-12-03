using System;

namespace Microsoft.UI.Xaml.Navigation;

public enum NavigationMode
{
	New = 0,
	Back = 1,
	Forward = 2,
	Refresh = 3,
}

public enum NavigationCacheMode
{
	Disabled = 0,
	Required = 1,
	Enabled = 2,
}

public delegate void NavigatedEventHandler(object sender, NavigationEventArgs e);

public sealed class NavigationEventArgs
{
	internal NavigationEventArgs()
	{
	}

	public object Content { get; internal set; } = null!;

	public object Parameter { get; internal set; } = null!;

	public Type SourcePageType { get; internal set; } = null!;

	public NavigationMode NavigationMode { get; internal set; }

	public Uri Uri { get; set; } = null!;

	public Microsoft.UI.Xaml.Media.Animation.NavigationTransitionInfo NavigationTransitionInfo { get; internal set; } = null!;
}
