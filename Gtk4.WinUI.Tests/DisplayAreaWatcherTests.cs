using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Windowing;
using Windows.Graphics;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The display watcher over a described desktop, and over the real GDK monitor list.</summary>
public sealed class DisplayAreaWatcherTests : GtkTestBase, IDisposable
{
	readonly FakeMonitors _monitors = new FakeMonitors();

	public DisplayAreaWatcherTests()
	{
		DisplayArea.Source = _monitors;
	}

	public void Dispose() => DisplayArea.Source = new GdkMonitorSource();

	[Fact]
	public void Start_reports_every_display_then_completes_the_enumeration()
	{
		var watcher = DisplayArea.CreateWatcher();
		Assert.Equal(DisplayAreaWatcherStatus.Created, watcher.Status);
		var log = new List<string>();
		watcher.Added += (_, area) => log.Add("added " + area.DisplayId.Value);
		watcher.EnumerationCompleted += (_, _) => log.Add("done " + watcher.Status);

		watcher.Start();

		Assert.Equal(new[] { "added 11", "added 22", "done " + DisplayAreaWatcherStatus.EnumerationCompleted }, log);
		Assert.Equal(DisplayAreaWatcherStatus.EnumerationCompleted, watcher.Status);
		Assert.Throws<InvalidOperationException>(() => watcher.Start());
		watcher.Stop();
	}

	[Fact]
	public void A_plugged_unplugged_and_moved_display_is_reported_after_the_enumeration()
	{
		var watcher = DisplayArea.CreateWatcher();
		var log = new List<string>();
		watcher.Added += (_, area) => log.Add("added " + area.DisplayId.Value);
		watcher.Removed += (_, area) => log.Add("removed " + area.DisplayId.Value);
		watcher.Updated += (_, area) => log.Add("updated " + area.DisplayId.Value + " " + area.OuterBounds.Width);
		watcher.Start();
		log.Clear();

		_monitors.List.Add(new MonitorInfo(33, new RectInt32(3200, 0, 800, 600), false));
		watcher.Refresh();
		_monitors.List[1] = new MonitorInfo(22, new RectInt32(1920, 0, 2560, 1440), false);
		watcher.Refresh();
		_monitors.List.RemoveAt(0);
		watcher.Refresh();
		watcher.Refresh();

		Assert.Equal(new[] { "added 33", "updated 22 2560", "removed 11" }, log);
		watcher.Stop();
	}

	[Fact]
	public void Stop_raises_Stopped_and_silences_the_watcher_and_it_can_start_again()
	{
		var watcher = DisplayArea.CreateWatcher();
		Assert.Throws<InvalidOperationException>(() => watcher.Stop());
		int added = 0;
		int stopped = 0;
		watcher.Added += (_, _) => added++;
		watcher.Stopped += (_, _) => stopped++;
		watcher.Start();
		watcher.Stop();
		Assert.Equal(1, stopped);
		Assert.Equal(DisplayAreaWatcherStatus.Stopped, watcher.Status);
		_monitors.List.Add(new MonitorInfo(44, new RectInt32(0, 1080, 800, 600), false));
		watcher.Refresh();
		Assert.Equal(2, added);

		watcher.Start();
		Assert.Equal(5, added);
		watcher.Stop();
	}

	[Fact]
	public void The_watcher_over_the_real_GDK_displays_reports_the_same_displays_as_FindAll()
	{
		DisplayArea.Source = new GdkMonitorSource();
		Run(() =>
		{
			var seen = new List<ulong>();
			var watcher = DisplayArea.CreateWatcher();
			watcher.Added += (_, area) => seen.Add(area.DisplayId.Value);
			watcher.Start();
			Assert.Equal(DisplayArea.FindAll().Select(d => d.DisplayId.Value), seen);
			watcher.Stop();
		});
	}
}
