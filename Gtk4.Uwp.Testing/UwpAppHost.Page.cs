using System;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;

namespace Gtk4.Uwp.Testing;

public sealed partial class UwpAppHost
{
	/// <summary>
	/// Starts a plain <see cref="Application"/> whose launch puts the element the factory returns into
	/// <c>Window.Current</c> and activates it.
	/// </summary>
	public static UwpAppHost Start(Func<UIElement> contentFactory)
	{
		if (contentFactory == null) throw new ArgumentNullException(nameof(contentFactory));
		return Launch(() => new HostedApplication(contentFactory), "The content factory showed no window.");
	}

	// Window.Current is per thread and outlives its application: a fresh application needs a fresh window.
	static partial void ResetWindowState() => Window.ResetCurrent();

	sealed class HostedApplication : Application
	{
		readonly Func<UIElement> _factory;

		internal HostedApplication(Func<UIElement> factory) => _factory = factory;

		protected override void OnLaunched(LaunchActivatedEventArgs args)
		{
			Window.Current.Content = _factory();
			Window.Current.Activate();
		}
	}
}
