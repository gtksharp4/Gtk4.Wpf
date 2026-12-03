using System;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Navigation;

public delegate void NavigatingCancelEventHandler(object sender, NavigatingCancelEventArgs e);

public delegate void NavigationFailedEventHandler(object sender, NavigationFailedEventArgs e);

public delegate void NavigationStoppedEventHandler(object sender, NavigationEventArgs e);

public sealed class NavigatingCancelEventArgs
{
	internal NavigatingCancelEventArgs(
		NavigationMode mode, Type sourcePageType, object parameter, NavigationTransitionInfo info)
	{
		NavigationMode = mode;
		SourcePageType = sourcePageType;
		Parameter = parameter;
		NavigationTransitionInfo = info;
	}

	public bool Cancel { get; set; }

	public NavigationMode NavigationMode { get; }

	public object Parameter { get; }

	public Type SourcePageType { get; }

	public NavigationTransitionInfo NavigationTransitionInfo { get; }
}

public sealed class NavigationFailedEventArgs
{
	internal NavigationFailedEventArgs(Type sourcePageType, Exception exception)
	{
		SourcePageType = sourcePageType;
		Exception = exception;
	}

	public Exception Exception { get; }

	public bool Handled { get; set; }

	public Type SourcePageType { get; }
}

/// <summary>One entry of a frame's back or forward stack.</summary>
public sealed class PageStackEntry : DependencyObject
{
	public PageStackEntry(Type sourcePageType, object parameter, NavigationTransitionInfo navigationTransitionInfo)
	{
		SetValue(SourcePageTypeProperty, sourcePageType);
		Parameter = parameter;
		NavigationTransitionInfo = navigationTransitionInfo;
	}

	public static DependencyProperty SourcePageTypeProperty { get; } = DependencyProperty.Register(
		nameof(SourcePageType), typeof(Type), typeof(PageStackEntry), new PropertyMetadata(null!));

	public Type SourcePageType => (Type)GetValue(SourcePageTypeProperty);

	public object Parameter { get; }

	public NavigationTransitionInfo NavigationTransitionInfo { get; }

	/// <summary>The page instance kept for a cached page (NavigationCacheMode Enabled or Required).</summary>
	internal Controls.Page? CachedPage { get; set; }
}
