using System;
using System.Collections.Generic;
using Microsoft.UI;
using Microsoft.UI.System;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Microsoft.UI.System.ThemeSettings over a described desktop. The fixture itself proves the namespace
/// Microsoft.UI.System can exist next to the layer's Microsoft.UI.* code: it compiles only because every
/// qualified System.X in those namespaces is written global::System.X.
/// </summary>
public sealed class ThemeSettingsTests : IDisposable
{
	readonly FakeContrast _contrast = new FakeContrast();

	public ThemeSettingsTests()
	{
		HighContrastState.Source = _contrast;
	}

	public void Dispose()
	{
		HighContrastState.Source = new GtkHighContrastSource();
	}

	[Fact]
	public void High_contrast_follows_the_scheme_of_the_desktop()
	{
		var settings = ThemeSettings.CreateForWindowId(new WindowId(1));
		Assert.False(settings.HighContrast);
		Assert.Equal(string.Empty, settings.HighContrastScheme);
		_contrast.Value = "HighContrastInverse";
		Assert.True(settings.HighContrast);
		Assert.Equal("HighContrastInverse", settings.HighContrastScheme);
	}

	[Fact]
	public void Settings_for_two_windows_are_separate_objects_over_the_same_reading()
	{
		var a = ThemeSettings.CreateForWindowId(new WindowId(1));
		var b = ThemeSettings.CreateForWindowId(new WindowId(2));
		Assert.NotSame(a, b);
		_contrast.Value = "HighContrast";
		Assert.True(a.HighContrast && b.HighContrast);
	}

	[Fact]
	public void Changed_is_raised_with_the_sender_when_the_scheme_changes_and_only_then()
	{
		var settings = ThemeSettings.CreateForWindowId(new WindowId(1));
		var raised = new List<bool>();
		TypedEventHandler<ThemeSettings, object> handler = (sender, args) =>
		{
			Assert.Same(settings, sender);
			raised.Add(sender.HighContrast);
		};
		settings.Changed += handler;
		Assert.Equal(1, _contrast.Watchers);
		_contrast.Changed!();
		Assert.Empty(raised);
		_contrast.Value = "HighContrast";
		_contrast.Changed!();
		_contrast.Changed!();
		_contrast.Value = string.Empty;
		_contrast.Changed!();
		Assert.Equal(new[] { true, false }, raised);
		settings.Changed -= handler;
		Assert.Equal(0, _contrast.Watchers);
	}

	[Fact]
	public void The_watch_lasts_while_any_handler_is_subscribed()
	{
		var settings = ThemeSettings.CreateForWindowId(new WindowId(1));
		TypedEventHandler<ThemeSettings, object> a = (s, e) => { };
		TypedEventHandler<ThemeSettings, object> b = (s, e) => { };
		settings.Changed += a;
		settings.Changed += b;
		Assert.Equal(1, _contrast.Watchers);
		settings.Changed -= a;
		Assert.Equal(1, _contrast.Watchers);
		settings.Changed -= b;
		Assert.Equal(0, _contrast.Watchers);
	}

	[Fact]
	public void The_GTK_source_reads_a_real_or_absent_display_without_throwing()
	{
		var source = new GtkHighContrastSource();
		Assert.NotNull(source.Scheme());
	}
}
