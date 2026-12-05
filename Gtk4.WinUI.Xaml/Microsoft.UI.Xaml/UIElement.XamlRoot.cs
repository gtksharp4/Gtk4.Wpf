using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	XamlRoot? _xamlRoot;
	bool _contextFlyoutHooked;

	public static DependencyProperty ContextFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(ContextFlyout), typeof(FlyoutBase), typeof(UIElement),
		new PropertyMetadata(null!, (d, e) => ((UIElement)d).ApplyContextFlyout(e.NewValue)));

	/// <summary>The window host the element is in, null while it is in no window. Settable for elements not yet in one.</summary>
	public XamlRoot XamlRoot
	{
		get => _xamlRoot ?? ResolveXamlRoot()!;
		set => _xamlRoot = value;
	}

	/// <summary>A flyout shown when the element is right-tapped.</summary>
	public FlyoutBase ContextFlyout
	{
		get => (FlyoutBase)GetValue(ContextFlyoutProperty);
		set => SetValue(ContextFlyoutProperty, value);
	}

	XamlRoot? ResolveXamlRoot()
	{
		var host = Wpf.Window.GetWindow(Peer);
		return host == null ? null : Window.FromPeer(host)?.XamlRoot;
	}

	void ApplyContextFlyout(object? value)
	{
		if (value == null || _contextFlyoutHooked)
			return;
		_contextFlyoutHooked = true;
		RightTapped += OnContextFlyoutRightTapped;
	}

	void OnContextFlyoutRightTapped(object sender, Input.RightTappedRoutedEventArgs e)
	{
		var flyout = ContextFlyout;
		if (flyout == null || e.Handled || RaiseContextRequested(e))
			return;
		e.Handled = true;
		flyout.ShowAt(this, new FlyoutShowOptions { Position = e.GetPosition(this) });
	}
}
