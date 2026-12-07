using System;
using Microsoft.UI.Xaml;

namespace Gtk4.WinUI.Testing;

public sealed partial class WinUIAppHost
{
	/// <summary>Starts a plain <see cref="Application"/> and activates the window the factory returns.</summary>
	public static WinUIAppHost Start(Func<Window> windowFactory)
	{
		if (windowFactory == null) throw new ArgumentNullException(nameof(windowFactory));
		return Launch(() => new HostedApplication(windowFactory), "The window factory showed no window.");
	}

	sealed class HostedApplication : Application
	{
		readonly Func<Window> _factory;

		internal HostedApplication(Func<Window> factory) => _factory = factory;

		protected override void OnLaunched(LaunchActivatedEventArgs args) => _factory().Activate();
	}
}
