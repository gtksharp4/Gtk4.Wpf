using System.Collections.Generic;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

sealed class FakeBackdropTarget : ICompositionSupportsSystemBackdrop
{
	public global::Windows.UI.Composition.CompositionBrush SystemBackdrop { get; set; } = null!;
}

/// <summary>
/// MicaController and DesktopAcrylicController on a platform that cannot draw the material: not supported, no target
/// is accepted, the configuration and properties are kept, and the state follows high contrast.
/// </summary>
public sealed class SystemBackdropControllerTests : GtkTestBase
{
	static IEnumerable<ISystemBackdropControllerWithTargets> Controllers()
	{
		yield return new MicaController();
		yield return new DesktopAcrylicController();
	}

	public static TheoryData<string> Names => new TheoryData<string> { "Mica", "Acrylic" };

	static ISystemBackdropControllerWithTargets Make(string name) =>
		name == "Mica" ? new MicaController() : new DesktopAcrylicController();

	[Fact]
	public void IsSupported_is_false()
	{
		Assert.False(MicaController.IsSupported());
		Assert.False(DesktopAcrylicController.IsSupported());
	}

	[Theory]
	[MemberData(nameof(Names))]
	public void No_target_is_accepted_or_removed(string name)
	{
		var controller = Make(name);
		var target = new FakeBackdropTarget();
		Assert.False(controller.AddSystemBackdropTarget(target));
		Assert.False(controller.RemoveSystemBackdropTarget(target));
		controller.RemoveAllSystemBackdropTargets();
		Assert.Null(target.SystemBackdrop);
	}

	[Theory]
	[MemberData(nameof(Names))]
	public void The_state_is_Fallback_until_the_configuration_says_high_contrast(string name)
	{
		var controller = Make(name);
		var states = new List<SystemBackdropState>();
		controller.StateChanged += (sender, args) =>
		{
			Assert.Same(controller, sender);
			states.Add(sender.State);
		};
		Assert.Equal(SystemBackdropState.Fallback, controller.State);

		var configuration = new SystemBackdropConfiguration();
		controller.SetSystemBackdropConfiguration(configuration);
		Assert.Equal(SystemBackdropState.Fallback, controller.State);
		Assert.Empty(states);

		configuration.IsHighContrast = true;
		Assert.Equal(SystemBackdropState.HighContrast, controller.State);
		configuration.IsHighContrast = true;
		configuration.Theme = SystemBackdropTheme.Dark;
		configuration.IsHighContrast = false;
		Assert.Equal(new[] { SystemBackdropState.HighContrast, SystemBackdropState.Fallback }, states);
	}

	[Fact]
	public void Replacing_the_configuration_stops_listening_to_the_old_one()
	{
		var controller = new MicaController();
		var first = new SystemBackdropConfiguration();
		var second = new SystemBackdropConfiguration { IsHighContrast = true };
		controller.SetSystemBackdropConfiguration(first);
		controller.SetSystemBackdropConfiguration(second);
		Assert.Equal(SystemBackdropState.HighContrast, controller.State);
		first.IsHighContrast = true;
		second.IsHighContrast = false;
		first.IsHighContrast = true;
		Assert.Equal(SystemBackdropState.Fallback, controller.State);
	}

	[Fact]
	public void The_configuration_keeps_its_values()
	{
		var configuration = new SystemBackdropConfiguration();
		Assert.Equal(SystemBackdropTheme.Default, configuration.Theme);
		Assert.False(configuration.IsInputActive);
		Assert.False(configuration.IsHighContrast);
		Assert.Null(configuration.HighContrastBackgroundColor);
		configuration.Theme = SystemBackdropTheme.Light;
		configuration.IsInputActive = true;
		configuration.HighContrastBackgroundColor = Color.FromArgb(255, 1, 2, 3);
		Assert.Equal(SystemBackdropTheme.Light, configuration.Theme);
		Assert.True(configuration.IsInputActive);
		Assert.Equal(Color.FromArgb(255, 1, 2, 3), configuration.HighContrastBackgroundColor);
	}

	[Fact]
	public void The_properties_keep_their_values_and_ResetProperties_restores_the_defaults()
	{
		var mica = new MicaController { Kind = MicaKind.BaseAlt };
		var defaults = (mica.TintColor, mica.FallbackColor, mica.TintOpacity, mica.LuminosityOpacity);
		mica.TintColor = Color.FromArgb(255, 9, 8, 7);
		mica.FallbackColor = Color.FromArgb(255, 6, 5, 4);
		mica.TintOpacity = 0.25f;
		mica.LuminosityOpacity = 0.75f;
		Assert.Equal(MicaKind.BaseAlt, mica.Kind);
		Assert.Equal(Color.FromArgb(255, 9, 8, 7), mica.TintColor);
		Assert.Equal(Color.FromArgb(255, 6, 5, 4), mica.FallbackColor);
		Assert.Equal(0.25f, mica.TintOpacity);
		Assert.Equal(0.75f, mica.LuminosityOpacity);
		mica.ResetProperties();
		Assert.Equal(defaults, (mica.TintColor, mica.FallbackColor, mica.TintOpacity, mica.LuminosityOpacity));

		var acrylic = new DesktopAcrylicController { Kind = DesktopAcrylicKind.Thin };
		Assert.Equal(DesktopAcrylicKind.Thin, acrylic.Kind);
		Assert.Equal(DesktopAcrylicKind.Default, new DesktopAcrylicController().Kind);
	}

	[Fact]
	public void Dispose_closes_once_and_raises_Closed_once()
	{
		var controller = new MicaController();
		int closed = 0;
		controller.Closed += () => closed++;
		controller.FrameworkClosed += () => closed += 100;
		Assert.False(controller.IsClosed);
		controller.Dispose();
		controller.Dispose();
		Assert.True(controller.IsClosed);
		Assert.Equal(1, closed);
	}

	[Fact]
	public void A_closed_controller_ignores_its_configuration()
	{
		var controller = new DesktopAcrylicController();
		var configuration = new SystemBackdropConfiguration();
		controller.SetSystemBackdropConfiguration(configuration);
		controller.Dispose();
		configuration.IsHighContrast = true;
		Assert.Equal(SystemBackdropState.Fallback, controller.State);
		int changed = 0;
		controller.StateChanged += (_, _) => changed++;
		Assert.Throws<System.ObjectDisposedException>(() =>
			controller.SetSystemBackdropConfiguration(new SystemBackdropConfiguration { IsHighContrast = true }));
		Assert.Equal(SystemBackdropState.Fallback, controller.State);
		Assert.Equal(0, changed);
	}

	[Fact]
	public void Both_controllers_are_closable_notifiers_and_disposable()
	{
		foreach (var controller in Controllers())
		{
			Assert.IsAssignableFrom<Microsoft.UI.IClosableNotifier>(controller);
			Assert.IsAssignableFrom<System.IDisposable>(controller);
			Assert.IsAssignableFrom<ISystemBackdropController>(controller);
			ISystemBackdropController asBase = controller;
			asBase.Dispose();
			Assert.True(((Microsoft.UI.IClosableNotifier)controller).IsClosed);
		}
	}

	[Fact]
	public void Window_As_ICompositionSupportsSystemBackdrop_returns_an_adapter_the_controllers_decline()
	{
		Run(() =>
		{
			var window = new Microsoft.UI.Xaml.Window();
			var target = WinRT.CastExtensions.As<ICompositionSupportsSystemBackdrop>(window);
			Assert.NotNull(target);
			Assert.Same(target, WinRT.CastExtensions.As<ICompositionSupportsSystemBackdrop>(window));
			Assert.False(new MicaController().AddSystemBackdropTarget(target));
			Assert.Throws<System.InvalidCastException>(() => WinRT.CastExtensions.As<System.IDisposable>(window));
			window.Peer.Close();
		});
	}
}
