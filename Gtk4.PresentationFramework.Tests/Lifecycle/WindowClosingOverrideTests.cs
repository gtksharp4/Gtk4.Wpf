using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Lifecycle;

/// <summary>WPF's protected Window.OnClosing/OnClosed raise the events, and an override can cancel or observe.</summary>
public class WindowClosingOverrideTests : WpfGtkTestBase
{
	sealed class Recording : WpfWindow
	{
		public readonly List<string> Log = new();
		public bool CancelInOverride;

		protected override void OnClosing(CancelEventArgs e)
		{
			Log.Add("OnClosing");
			base.OnClosing(e);
			if (CancelInOverride) e.Cancel = true;
		}

		protected override void OnClosed(System.EventArgs e)
		{
			Log.Add("OnClosed");
			base.OnClosed(e);
		}
	}

	static Recording Open()
	{
		var w = new Recording { Width = 200, Height = 100 };
		w.Closing += (_, _) => w.Log.Add("Closing");
		w.Closed += (_, _) => w.Log.Add("Closed");
		w.Show();
		Assert.True(GtkPump.Until(() => w.Widget.IsMapped), "window never mapped");
		return w;
	}

	[Fact]
	public void The_overrides_run_and_base_raises_the_events() => Run(() =>
	{
		var w = Open();
		w.Close();
		Assert.Equal(new[] { "OnClosing", "Closing", "OnClosed", "Closed" }, w.Log);
	});

	[Fact]
	public void Cancelling_in_OnClosing_keeps_the_window_open() => Run(() =>
	{
		var w = Open();
		try
		{
			w.CancelInOverride = true;
			w.Close();
			Assert.Equal(new[] { "OnClosing", "Closing" }, w.Log);
			Assert.True(w.IsVisible);
		}
		finally
		{
			w.CancelInOverride = false;
			w.Close();
		}
	});

	[Fact]
	public void GetDpi_is_1_for_an_element_without_a_widget_and_follows_the_scale_factor_once_shown() => Run(() =>
	{
		var unshown = new Border();
		Assert.Equal(1.0, VisualTreeHelper.GetDpi(unshown).PixelsPerDip);
		var w = Open();
		try
		{
			var dpi = VisualTreeHelper.GetDpi(w);
			Assert.Equal(w.Widget.ScaleFactor, dpi.DpiScaleX);
			Assert.Equal(dpi.DpiScaleY, dpi.PixelsPerDip);
			Assert.Equal(96.0 * dpi.DpiScaleX, dpi.PixelsPerInchX);
		}
		finally { w.Close(); }
	});
}
