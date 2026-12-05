using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>RefreshVisualizer and RefreshContainer: the refresh cycle started through the API, with deferrals.</summary>
public class RefreshTests : GtkTestBase
{
	[Fact]
	public void RequestRefresh_runs_Idle_Refreshing_Idle_and_raises_RefreshRequested()
	{
		Run(() =>
		{
			var visualizer = new RefreshVisualizer();
			var states = new List<(RefreshVisualizerState Old, RefreshVisualizerState New)>();
			int requested = 0;
			visualizer.RefreshRequested += (s, e) =>
			{
				requested++;
				Assert.Equal(RefreshVisualizerState.Refreshing, s.State);
			};
			visualizer.RefreshStateChanged += (s, e) => states.Add((e.OldState, e.NewState));
			visualizer.RequestRefresh();
			Assert.Equal(1, requested);
			Assert.Equal(RefreshVisualizerState.Idle, visualizer.State);
			Assert.Equal(new[]
			{
				(RefreshVisualizerState.Idle, RefreshVisualizerState.Refreshing),
				(RefreshVisualizerState.Refreshing, RefreshVisualizerState.Idle),
			}, states);
		});
	}

	[Fact]
	public void A_deferral_keeps_the_visualizer_refreshing_until_it_completes()
	{
		Run(() =>
		{
			var visualizer = new RefreshVisualizer();
			Windows.Foundation.Deferral? deferral = null;
			visualizer.RefreshRequested += (s, e) => deferral = e.GetDeferral();
			visualizer.RequestRefresh();
			Assert.Equal(RefreshVisualizerState.Refreshing, visualizer.State);
			deferral!.Complete();
			Assert.Equal(RefreshVisualizerState.Idle, visualizer.State);
		});
	}

	[Fact]
	public void Every_deferral_must_complete()
	{
		Run(() =>
		{
			var visualizer = new RefreshVisualizer();
			var taken = new List<Windows.Foundation.Deferral>();
			visualizer.RefreshRequested += (s, e) => taken.Add(e.GetDeferral());
			visualizer.RefreshRequested += (s, e) => taken.Add(e.GetDeferral());
			visualizer.RequestRefresh();
			taken[0].Complete();
			Assert.Equal(RefreshVisualizerState.Refreshing, visualizer.State);
			taken[1].Complete();
			taken[1].Complete();
			Assert.Equal(RefreshVisualizerState.Idle, visualizer.State);
		});
	}

	[Fact]
	public void A_request_while_refreshing_is_ignored()
	{
		Run(() =>
		{
			var visualizer = new RefreshVisualizer();
			int requested = 0;
			Windows.Foundation.Deferral? deferral = null;
			visualizer.RefreshRequested += (s, e) =>
			{
				requested++;
				deferral = e.GetDeferral();
			};
			visualizer.RequestRefresh();
			visualizer.RequestRefresh();
			Assert.Equal(1, requested);
			deferral!.Complete();
			visualizer.RequestRefresh();
			Assert.Equal(2, requested);
		});
	}

	[Fact]
	public void The_container_re_raises_the_request_of_its_visualizer_with_the_same_deferral()
	{
		Run(() =>
		{
			var container = new RefreshContainer();
			Windows.Foundation.Deferral? deferral = null;
			RefreshContainer? sender = null;
			container.RefreshRequested += (s, e) =>
			{
				sender = s;
				deferral = e.GetDeferral();
			};
			container.RequestRefresh();
			Assert.Same(container, sender);
			Assert.Equal(RefreshVisualizerState.Refreshing, container.Visualizer.State);
			deferral!.Complete();
			Assert.Equal(RefreshVisualizerState.Idle, container.Visualizer.State);
		});
	}

	[Fact]
	public void A_visualizer_set_on_the_container_replaces_the_default_one()
	{
		Run(() =>
		{
			var container = new RefreshContainer();
			var first = container.Visualizer;
			var custom = new RefreshVisualizer();
			container.Visualizer = custom;
			int requested = 0;
			container.RefreshRequested += (s, e) => requested++;
			first.RequestRefresh();
			Assert.Equal(0, requested);
			custom.RequestRefresh();
			Assert.Equal(1, requested);
			Assert.Equal(RefreshPullDirection.TopToBottom, container.PullDirection);
		});
	}

	[Fact]
	public void The_visualizer_content_is_a_logical_child_and_is_shown()
	{
		Run(() =>
		{
			var icon = new Microsoft.UI.Xaml.Shapes.Rectangle { Width = 20, Height = 20 };
			var visualizer = new RefreshVisualizer { Content = icon };
			Assert.Same(visualizer, icon.Parent);
			using var h = new LayoutHarness(visualizer, 60, 60);
			Assert.True(LayoutHarness.Pump(() => icon.Peer.ActualWidth > 0), "the content was not laid out");
			visualizer.Content = null!;
			Assert.Null(icon.Parent);
		});
	}

	[Fact]
	public void The_container_shows_its_content()
	{
		Run(() =>
		{
			var content = new Microsoft.UI.Xaml.Shapes.Rectangle { Width = 30, Height = 30 };
			var container = new RefreshContainer { Content = content };
			using var h = new LayoutHarness(container, 80, 80);
			Assert.True(LayoutHarness.Pump(() => content.Peer.ActualWidth > 0), "the content was not laid out");
		});
	}
}
