using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>TextBlock.IsTextTrimmed, ScrollViewer zoom and Application.LoadComponent.</summary>
public class CoreCoverageTests : GtkTestBase
{
	static bool PumpUntil(Func<bool> done) => LayoutHarness.Pump(done, 5000);

	// The block fills a fixed-width grid, so the slot (not the text) decides its width.
	static LayoutHarness Host(TextBlock block, double width)
	{
		var grid = new Grid();
		grid.Children.Add(block);
		return new LayoutHarness(grid, width, 20);
	}

	[Fact]
	public void IsTextTrimmed_is_true_when_the_ellipsis_cuts_the_text_and_raises_the_event()
	{
		Run(() =>
		{
			var block = new TextBlock
			{
				Text = new string('W', 80),
				TextTrimming = TextTrimming.CharacterEllipsis,
			};
			int raised = 0;
			block.IsTextTrimmedChanged += (s, e) => raised++;
			Assert.False(block.IsTextTrimmed);
			using var host = Host(block, 60);
			Assert.True(PumpUntil(() => block.IsTextTrimmed), "the text was not reported as trimmed");
			Assert.Equal(1, raised);
		});
	}

	[Fact]
	public void IsTextTrimmed_is_false_when_the_text_fits_or_trimming_is_off()
	{
		Run(() =>
		{
			var fits = new TextBlock { Text = "ab", TextTrimming = TextTrimming.CharacterEllipsis };
			using (var host = Host(fits, 200))
			{
				LayoutHarness.Pump(() => false, 200);
				Assert.False(fits.IsTextTrimmed);
			}
			var cut = new TextBlock { Text = new string('W', 80), TextTrimming = TextTrimming.None };
			using (var host = Host(cut, 60))
			{
				LayoutHarness.Pump(() => false, 200);
				Assert.False(cut.IsTextTrimmed);
			}
		});
	}

	[Fact]
	public void IsTextTrimmed_clears_when_the_text_gets_shorter()
	{
		Run(() =>
		{
			var block = new TextBlock { Text = new string('W', 80), TextTrimming = TextTrimming.CharacterEllipsis };
			using var host = Host(block, 60);
			Assert.True(PumpUntil(() => block.IsTextTrimmed));
			int raised = 0;
			block.IsTextTrimmedChanged += (s, e) => raised++;
			block.Text = "a";
			Assert.True(PumpUntil(() => !block.IsTextTrimmed), "the trimmed state stayed set");
			Assert.Equal(1, raised);
		});
	}

	[Fact]
	public void IsTextTrimmed_is_true_for_multi_word_text_that_wraps_at_word_boundaries_when_ellipsized()
	{
		Run(() =>
		{
			var block = new TextBlock
			{
				Text = "The quick brown fox jumps over the lazy dog again and again",
				TextTrimming = TextTrimming.CharacterEllipsis,
			};
			using var host = Host(block, 60);
			Assert.True(PumpUntil(() => block.IsTextTrimmed), "multi-word text was not reported as trimmed");
		});
	}

	static (ScrollViewer Viewer, LayoutHarness Host) Zoomable()
	{
		var viewer = new ScrollViewer
		{
			Content = new Rectangle { Width = 200, Height = 300 },
			HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
		};
		var host = new LayoutHarness(viewer, 100, 100);
		Assert.True(PumpUntil(() => viewer.ExtentHeight >= 300), "no extent");
		return (viewer, host);
	}

	[Fact]
	public void Zoom_defaults_match_WinUI()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer();
			Assert.Equal(1f, viewer.ZoomFactor);
			Assert.Equal(0.1f, viewer.MinZoomFactor);
			Assert.Equal(10f, viewer.MaxZoomFactor);
			Assert.Equal(ZoomMode.Disabled, viewer.ZoomMode);
			Assert.Equal(ZoomMode.Enabled, ScrollViewer.GetZoomMode(new ScrollViewer { ZoomMode = ZoomMode.Enabled }));
		});
	}

	[Fact]
	public void Zoom_requests_leave_the_view_unzoomed_and_ChangeView_reports_it()
	{
		Run(() =>
		{
			var (viewer, host) = Zoomable();
			using var h = host;
			viewer.ZoomToFactor(2f);
			Assert.Equal(1f, viewer.ZoomFactor);
			Assert.Equal(300, viewer.ExtentHeight, 1);
			Assert.False(viewer.ChangeView(null, 50, 2f, true));
			Assert.Equal(50, viewer.VerticalOffset);
			Assert.Equal(1f, viewer.ZoomFactor);
			Assert.True(viewer.ChangeView(null, 60, 1f, true));
			Assert.True(viewer.ChangeView(null, 70, null, true));
			Assert.Equal(70, viewer.VerticalOffset);
		});
	}

	[Fact]
	public void The_zoom_range_and_options_are_stored()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer { MinZoomFactor = 0.5f, MaxZoomFactor = 4f, IsZoomInertiaEnabled = false };
			Assert.Equal(0.5f, viewer.MinZoomFactor);
			Assert.Equal(4f, viewer.MaxZoomFactor);
			Assert.False(viewer.IsZoomInertiaEnabled);
			Assert.True(ScrollViewer.GetIsZoomChainingEnabled(viewer));
		});
	}

	[Fact]
	public void ViewChanging_precedes_ViewChanged_with_the_new_offsets()
	{
		Run(() =>
		{
			var (viewer, host) = Zoomable();
			using var h = host;
			var order = new System.Collections.Generic.List<string>();
			double seen = -1;
			viewer.ViewChanging += (s, e) =>
			{
				order.Add("changing");
				seen = e.FinalView.VerticalOffset;
				Assert.Equal(1f, e.NextView.ZoomFactor);
				Assert.False(e.IsInertial);
			};
			viewer.ViewChanged += (s, e) => order.Add("changed");
			viewer.ChangeView(null, 40, null, true);
			Assert.True(PumpUntil(() => order.Count >= 2));
			Assert.Equal(new[] { "changing", "changed" }, order.GetRange(0, 2));
			Assert.Equal(40, seen);
		});
	}

	sealed class Loadable : UserControl
	{
		public int Initialised;

		public void InitializeComponent() => Initialised++;
	}

	[Fact]
	public void LoadComponent_runs_the_compiled_InitializeComponent()
	{
		Run(() =>
		{
			var control = new Loadable();
			Application.LoadComponent(control, new Uri("ms-appx:///Loadable.xaml"));
			Application.LoadComponent(control, new Uri("ms-appx:///Loadable.xaml"), ComponentResourceLocation.Nested);
			Assert.Equal(2, control.Initialised);
		});
	}

	[Fact]
	public void LoadComponent_rejects_a_null_argument_and_a_type_without_XAML()
	{
		Run(() =>
		{
			var uri = new Uri("ms-appx:///A.xaml");
			Assert.Throws<ArgumentNullException>(() => Application.LoadComponent(null!, uri));
			Assert.Throws<ArgumentNullException>(() => Application.LoadComponent(new Loadable(), null!));
			Assert.Throws<XamlParseException>(() => Application.LoadComponent(new Button(), uri));
		});
	}
}
