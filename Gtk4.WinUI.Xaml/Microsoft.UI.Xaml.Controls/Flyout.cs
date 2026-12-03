using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

[Markup.ContentProperty(Name = "Content")]
public class Flyout : FlyoutBase
{
	FrameworkElement? _hostedContent;

	public Flyout()
	{
	}

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(Flyout), new PropertyMetadata(null!));

	public UIElement Content
	{
		get => (UIElement)GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	internal override Wpf.FrameworkElement BuildPresenter(FrameworkElement target)
	{
		var chrome = NewChrome(OverlaySurface.ThemeOf(target), new Wpf.Thickness(16));
		chrome.MinWidth = 320;
		chrome.MaxWidth = 456;
		chrome.MaxHeight = 756;
		if (Content != null)
		{
			chrome.Child = Content.Peer;
			if (Content is FrameworkElement element)
			{
				_hostedContent = element;
				element.SetParentCore(target);
			}
		}
		return chrome;
	}

	internal override void OnPresenterClosed()
	{
		if (Content != null && Content.Peer.Parent is WpfC.Border chrome)
			chrome.Child = null;
		_hostedContent?.SetParentCore(null);
		_hostedContent = null;
	}
}
