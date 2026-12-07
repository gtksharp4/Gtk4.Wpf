using Microsoft.UI.Xaml.Navigation;

namespace Microsoft.UI.Xaml.Controls;

public partial class Page : UserControl
{
	public Page()
	{
	}

	public static DependencyProperty FrameProperty { get; } = DependencyProperty.Register(
		nameof(Frame), typeof(Frame), typeof(Page), new PropertyMetadata(null!));

	public Frame Frame
	{
		get => (Frame)GetValue(FrameProperty);
		internal set => SetValue(FrameProperty, value);
	}

	/// <summary>Whether the frame keeps this page instance when it navigates away (see <see cref="Frame.CacheSize"/>).</summary>
	public NavigationCacheMode NavigationCacheMode { get; set; }

	protected virtual void OnNavigatedTo(NavigationEventArgs e)
	{
	}

	protected virtual void OnNavigatedFrom(NavigationEventArgs e)
	{
	}

	protected virtual void OnNavigatingFrom(NavigatingCancelEventArgs e)
	{
	}

	internal void RaiseNavigatedTo(NavigationEventArgs e) => OnNavigatedTo(e);

	internal void RaiseNavigatedFrom(NavigationEventArgs e) => OnNavigatedFrom(e);

	internal void RaiseNavigatingFrom(NavigatingCancelEventArgs e) => OnNavigatingFrom(e);
}
