using System;
using Gtk4.WinUI.Platform;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The GNotification backend: its payload reading, and what the manager reports where none exists.</summary>
public class NotificationBackendTests : IDisposable
{
	public void Dispose() => AppNotificationManager.Reset();

	[Fact]
	public void The_title_and_body_are_the_first_two_texts_without_the_attribution_line()
	{
		var payload = new AppNotificationBuilder().AddText("Build done").SetAttributionText("via CI")
			.AddText("3 warnings").AddText("ignored").BuildNotification().Payload;
		Assert.Equal(("Build done", "3 warnings"), GLibNotificationBackend.Texts(payload));
		Assert.Equal(("Only", string.Empty), GLibNotificationBackend.Texts("<toast><visual><binding><text>Only</text></binding></visual></toast>"));
		Assert.Equal((string.Empty, string.Empty), GLibNotificationBackend.Texts("not xml"));
	}

	[Fact]
	public void The_default_backend_is_absent_on_Windows_so_the_manager_reports_Unsupported()
	{
		AppNotificationManager.Reset();
		if (OperatingSystem.IsWindows())
		{
			Assert.Null(GLibNotificationBackend.CreateDefault());
			Assert.False(AppNotificationManager.IsSupported());
			Assert.Equal(AppNotificationSetting.Unsupported, AppNotificationManager.Default.Setting);
		}
		else
		{
			// Elsewhere GNotification may or may not reach a desktop; either answer is consistent.
			Assert.Equal(AppNotificationManager.IsSupported(), AppNotificationManager.Default.Setting != AppNotificationSetting.Unsupported);
		}
	}
}
