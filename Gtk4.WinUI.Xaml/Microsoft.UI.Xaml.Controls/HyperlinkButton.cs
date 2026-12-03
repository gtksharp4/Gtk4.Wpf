using System;
using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public class HyperlinkButton : ButtonBase
{
	public HyperlinkButton()
	{
	}

	public static DependencyProperty NavigateUriProperty { get; } = DependencyProperty.Register(
		nameof(NavigateUri), typeof(Uri), typeof(HyperlinkButton), new PropertyMetadata(null!));

	/// <summary>The URI the button opens in the default application when clicked, after the Click handlers ran.</summary>
	public Uri NavigateUri
	{
		get => (Uri)GetValue(NavigateUriProperty);
		set => SetValue(NavigateUriProperty, value);
	}

	// A Button peer, so that a keyboard accelerator clicks it like a Button.
	internal override Wpf.FrameworkElement CreatePeer() => new Wpf.Controls.Button();

	internal override void AfterClick()
	{
		var uri = NavigateUri;
		if (uri != null && uri.IsAbsoluteUri)
			_ = global::Windows.System.Launcher.LaunchUriAsync(uri);
	}
}
