using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Microsoft.UI.Content: the island of a window, created islands, child site links and the converter.</summary>
public class ContentIslandTests : GtkTestBase
{
	static ContentIsland Created(out Compositor compositor, out ContainerVisual root)
	{
		compositor = new Compositor();
		root = compositor.CreateContainerVisual();
		return ContentIsland.Create(root);
	}

	[Fact]
	public void The_island_of_a_window_follows_its_size_scale_and_environment()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var xamlRoot = h.XamlRoot;
			var island = xamlRoot.ContentIsland;
			Assert.Same(island, xamlRoot.ContentIsland);
			Assert.Same(island.Environment, xamlRoot.ContentIslandEnvironment);
			Assert.Same(island.CoordinateConverter, xamlRoot.CoordinateConverter);
			Assert.True(island.IsConnected);
			Assert.False(island.IsClosed);
			Assert.True(island.IsSiteVisible && island.IsSiteEnabled);
			Assert.True(island.ProcessesKeyboardInput && island.ProcessesPointerInput);
			Assert.Equal(ContentLayoutDirection.LeftToRight, island.LayoutDirection);
			Assert.Equal(xamlRoot.Size.Width, island.ActualSize.X, 0.5);
			Assert.Equal(xamlRoot.Size.Height, island.ActualSize.Y, 0.5);
			Assert.True(island.ActualSize.X > 0 && island.ActualSize.Y > 0);
			Assert.Equal((float)xamlRoot.RasterizationScale, island.RasterizationScale);
			Assert.Equal(h.Window.AppWindow.Id.Value, island.Environment.AppWindowId.Value);
			Assert.Equal(island.RasterizationScale, island.Environment.DisplayScale);
			Assert.Same(island, ContentIsland.GetFromId(island.Id));
			Assert.Contains(island, ContentIsland.FindAllForCompositor(h.Window.Compositor));
			Assert.Empty(island.Children);
			Assert.Same(h.XamlRoot, h.Target.XamlRoot);
		});
	}

	[Fact]
	public void StateChanged_reports_a_resize_of_the_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var island = h.XamlRoot.ContentIsland;
			var seen = new List<ContentIslandStateChangedEventArgs>();
			island.StateChanged += (s, e) =>
			{
				Assert.Same(island, s);
				seen.Add(e);
			};
			float before = island.ActualSize.X;
			h.Window.AppWindow.Resize(new SizeInt32((int)before + 120, 380));
			Assert.True(OverlayHarness.Pump(() => Math.Abs(island.ActualSize.X - (before + 120)) < 1.0));
			Assert.Equal(h.XamlRoot.Size.Width, island.ActualSize.X, 0.5);
			Assert.Contains(seen, e => e.DidActualSizeChange);
			Assert.All(seen.Where(e => e.DidActualSizeChange), e => Assert.False(e.DidRasterizationScaleChange));
			Assert.True(island.ActualSize.X > before);
		});
	}

	[Fact]
	public void StateChanged_reports_the_window_being_hidden_and_shown()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var island = h.XamlRoot.ContentIsland;
			var seen = new List<ContentIslandStateChangedEventArgs>();
			island.StateChanged += (s, e) => seen.Add(e);
			h.Window.AppWindow.Hide();
			Assert.True(OverlayHarness.Pump(() => !island.IsSiteVisible));
			Assert.Contains(seen, e => e.DidSiteVisibleChange);
			Assert.True(island.IsConnected);

			seen.Clear();
			h.Window.AppWindow.Show(false);
			Assert.True(OverlayHarness.Pump(() => island.IsSiteVisible));
			Assert.Contains(seen, e => e.DidSiteVisibleChange);
		});
	}

	[Fact]
	public void The_layout_direction_is_the_site_s_and_not_the_flow_direction_of_the_content()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var island = h.XamlRoot.ContentIsland;
			var seen = new List<ContentIslandStateChangedEventArgs>();
			island.StateChanged += (s, e) => seen.Add(e);
			h.Root.FlowDirection = FlowDirection.RightToLeft;
			OverlayHarness.Pump(() => false);
			Assert.Equal(ContentLayoutDirection.LeftToRight, island.LayoutDirection);
			Assert.DoesNotContain(seen, e => e.DidLayoutDirectionChange);
			h.Window.Peer.FlowDirection = global::System.Windows.FlowDirection.RightToLeft;
			Assert.True(OverlayHarness.Pump(() => island.LayoutDirection == ContentLayoutDirection.RightToLeft));
			Assert.Contains(seen, e => e.DidLayoutDirectionChange);
			h.Window.Peer.FlowDirection = global::System.Windows.FlowDirection.LeftToRight;
			Assert.True(OverlayHarness.Pump(() => island.LayoutDirection == ContentLayoutDirection.LeftToRight));
		});
	}

	[Fact]
	public void A_cancelled_window_close_leaves_the_island_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var island = h.XamlRoot.ContentIsland;
			h.Window.Closed += (s, e) => e.Handled = true;
			h.Window.Close();
			Assert.False(island.IsClosed);
			Assert.True(island.IsConnected);
			float before = island.ActualSize.X;
			h.Window.AppWindow.Resize(new SizeInt32((int)before + 80, 380));
			Assert.True(OverlayHarness.Pump(() => island.ActualSize.X > before + 40));
		});
	}

	[Fact]
	public void A_child_island_follows_the_environment_of_its_parent()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var parent = h.XamlRoot.ContentIsland;
			var compositor = h.Window.Compositor;
			var link = ChildSiteLink.Create(parent, compositor.CreateContainerVisual());
			var child = ContentIsland.Create(compositor.CreateContainerVisual());
			link.Connect(child);
			Assert.Equal(parent.Environment.DisplayScale, child.Environment.DisplayScale);
			int raised = 0;
			child.Environment.StateChanged += (s, e) => raised++;
			child.Environment.Update(default, default, 5f);
			raised = 0;
			parent.Refresh();
			Assert.Equal(parent.Environment.DisplayScale, child.Environment.DisplayScale);
			Assert.Equal(parent.Environment.AppWindowId.Value, child.Environment.AppWindowId.Value);
			Assert.True(raised > 0);
		});
	}

	[Fact]
	public void XamlRoot_Changed_is_raised_when_the_scale_of_the_window_changes()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			int raised = 0;
			h.XamlRoot.Changed += (s, e) => raised++;
			var one = new global::System.Windows.DpiScale(1, 1);
			var two = new global::System.Windows.DpiScale(2, 2);
			h.Window.Peer.NotifyDpiChanged(one, two);
			Assert.True(raised > 0);
		});
	}


	[Fact]
	public void Closing_the_window_closes_its_island_framework_first()
	{
		Run(() =>
		{
			var h = new OverlayHarness();
			var island = h.XamlRoot.ContentIsland;
			var log = new List<string>();
			island.FrameworkClosed += () => log.Add("framework");
			island.Closed += () => log.Add("closed");
			h.Window.Close();
			Assert.True(island.IsClosed);
			Assert.False(island.IsConnected);
			Assert.Equal(new[] { "framework", "closed" }, log);
			Assert.Null(ContentIsland.GetFromId(island.Id));
			island.Dispose();
			Assert.Equal(2, log.Count);
		});
	}

	[Fact]
	public void A_deferral_holds_StateChanged_back_until_it_is_completed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var island = h.XamlRoot.ContentIsland;
			int raised = 0;
			island.StateChanged += (s, e) => raised++;
			var first = island.GetStateChangeDeferral();
			var second = island.GetStateChangeDeferral();
			float before = island.ActualSize.X;
			h.Window.AppWindow.Resize(new SizeInt32((int)before + 80, 380));
			Assert.True(OverlayHarness.Pump(() => island.ActualSize.X > before + 40));
			Assert.Equal(0, raised);
			first.Complete();
			first.Complete();
			Assert.Equal(0, raised);
			second.Complete();
			Assert.True(raised > 0);
		});
	}

	[Fact]
	public void The_environment_reports_what_changed()
	{
		Run(() =>
		{
			var island = Created(out _, out _);
			Assert.Equal(0UL, island.Environment.AppWindowId.Value);
			Assert.Equal(1f, island.Environment.DisplayScale);
			var seen = new List<ContentEnvironmentStateChangedEventArgs>();
			island.Environment.StateChanged += (s, e) => seen.Add(e);
			island.Environment.Update(new WindowId(7), default, 1f);
			island.Environment.Update(new WindowId(7), default, 1f);
			island.Environment.Update(new WindowId(7), new DisplayId(3), 2f);
			Assert.Equal(2, seen.Count);
			Assert.True(seen[0].DidAppWindowIdChange);
			Assert.False(seen[0].DidDisplayIdChange || seen[0].DidDisplayScaleChange);
			Assert.True(seen[1].DidDisplayIdChange && seen[1].DidDisplayScaleChange);
			Assert.False(seen[1].DidAppWindowIdChange);
		});
	}

	[Fact]
	public void Create_makes_an_island_that_is_found_by_its_visual_and_forgotten_when_closed()
	{
		Run(() =>
		{
			var island = Created(out var compositor, out var root);
			var inner = compositor.CreateSpriteVisual();
			root.Children.InsertAtTop(inner);
			Assert.False(island.IsConnected);
			Assert.False(island.IsClosed);
			Assert.Equal(Vector2.Zero, island.ActualSize);
			Assert.Equal(1f, island.RasterizationScale);
			Assert.False(island.IsSiteVisible || island.IsSiteEnabled);
			Assert.False(island.ProcessesKeyboardInput || island.ProcessesPointerInput);
			Assert.Equal(Matrix4x4.Identity, island.LocalToClientTransformMatrix);
			Assert.Same(island, ContentIsland.GetByVisual(root));
			Assert.Same(island, ContentIsland.GetByVisual(inner));
			Assert.Same(island, ContentIsland.GetFromId(island.Id));
			Assert.Contains(island, ContentIsland.FindAllForCompositor(compositor));
			Assert.Contains(island, ContentIsland.FindAllForCurrentThread());
			Assert.DoesNotContain(island, ContentIsland.FindAllForCompositor(new Compositor()));
			Assert.Throws<ArgumentException>(() => ContentIsland.Create(root));
			Assert.Throws<ArgumentNullException>(() => ContentIsland.Create(null!));

			island.AppData = "tag";
			Assert.Equal("tag", island.AppData);
			island.CustomProperties["key"] = 5;
			Assert.Equal(5, island.CustomProperties["key"]);
			Assert.Same(island.DispatcherQueue, Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());

			island.Dispose();
			Assert.True(island.IsClosed);
			Assert.Null(ContentIsland.GetByVisual(root));
			Assert.Null(ContentIsland.GetFromId(island.Id));
			Assert.DoesNotContain(island, ContentIsland.FindAllForCompositor(compositor));
		});
	}

	[Fact]
	public void A_child_site_link_places_the_child_root_visual_and_gives_it_its_state()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var parent = h.XamlRoot.ContentIsland;
			var compositor = h.Window.Compositor;
			var placement = compositor.CreateContainerVisual();
			var link = ChildSiteLink.Create(parent, placement);
			Assert.Same(parent, link.Parent);
			Assert.Equal(new[] { link }, parent.Children);
			Assert.False(link.SiteView.IsConnected);

			var child = ContentIsland.Create(compositor.CreateContainerVisual());
			var seen = new List<ContentIslandStateChangedEventArgs>();
			child.StateChanged += (s, e) => seen.Add(e);
			link.Connect(child);
			Assert.True(child.IsConnected && link.SiteView.IsConnected);
			Assert.Contains(child.Root, placement.Children);
			Assert.True(child.IsSiteVisible && child.IsSiteEnabled);
			Assert.True(child.ProcessesKeyboardInput && child.ProcessesPointerInput);
			Assert.Equal(parent.RasterizationScale, child.RasterizationScale);
			Assert.Equal(parent.Environment.AppWindowId.Value, child.Environment.AppWindowId.Value);
			Assert.Contains(seen, e => e.DidSiteVisibleChange && e.DidSiteEnabledChange);

			seen.Clear();
			link.ActualSize = new Vector2(120, 80);
			link.LocalToParentTransformMatrix = Matrix4x4.CreateTranslation(10, 20, 0);
			Assert.Equal(new Vector2(120, 80), child.ActualSize);
			Assert.Equal(new Vector2(120, 80), link.SiteView.ActualSize);
			Assert.Equal(Matrix4x4.CreateTranslation(10, 20, 0), child.LocalToParentTransformMatrix);
			Assert.Equal(Matrix4x4.CreateTranslation(10, 20, 0), child.LocalToClientTransformMatrix);
			Assert.Equal(Matrix4x4.CreateTranslation(10, 20, 0), child.Root.TransformMatrix);
			Assert.Contains(seen, e => e.DidActualSizeChange);
			Assert.Contains(seen, e => e.DidLocalToParentTransformMatrixChange && e.DidLocalToClientTransformMatrixChange);
			var scale = child.RasterizationScale;
			Assert.Equal((int)Math.Round(120 * scale), link.SiteView.ClientSize.Width);
			Assert.Equal((int)Math.Round(80 * scale), link.SiteView.ClientSize.Height);

			child.RequestSize(new Vector2(300, 200));
			Assert.Equal(new Vector2(300, 200), link.SiteView.RequestedSize);

			link.ProcessesPointerInput = false;
			Assert.False(child.ProcessesPointerInput);
			Assert.False(child.Root.IsHitTestVisible);

			link.Dispose();
			Assert.True(link.IsClosed);
			Assert.False(child.IsConnected);
			Assert.DoesNotContain(child.Root, placement.Children);
			Assert.Equal(Matrix4x4.Identity, child.Root.TransformMatrix);
			Assert.True(child.Root.IsHitTestVisible);
			Assert.Empty(parent.Children);
			Assert.False(child.IsClosed);
		});
	}

	[Fact]
	public void A_child_island_follows_the_visibility_of_its_parent_and_nests()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var parent = h.XamlRoot.ContentIsland;
			var compositor = h.Window.Compositor;
			var middlePlacement = compositor.CreateContainerVisual();
			var middle = ContentIsland.Create(compositor.CreateContainerVisual());
			var middleLink = ChildSiteLink.Create(parent, middlePlacement);
			middleLink.Connect(middle);
			var leafLink = ChildSiteLink.Create(middle, compositor.CreateContainerVisual());
			var leaf = ContentIsland.Create(compositor.CreateContainerVisual());
			leafLink.Connect(leaf);
			leafLink.LocalToParentTransformMatrix = Matrix4x4.CreateTranslation(5, 0, 0);
			middleLink.LocalToParentTransformMatrix = Matrix4x4.CreateTranslation(0, 7, 0);
			Assert.Equal(Matrix4x4.CreateTranslation(5, 7, 0), leaf.LocalToClientTransformMatrix);
			Assert.Equal(Matrix4x4.CreateTranslation(5, 0, 0), leaf.LocalToParentTransformMatrix);

			var seen = new List<ContentIslandStateChangedEventArgs>();
			leaf.StateChanged += (s, e) => seen.Add(e);
			middle.IsIslandVisible = false;
			Assert.False(leaf.IsSiteVisible);
			Assert.False(middle.Root.IsVisible);
			Assert.Contains(seen, e => e.DidSiteVisibleChange);
			middle.IsIslandVisible = true;
			Assert.True(leaf.IsSiteVisible && middle.Root.IsVisible);

			middle.IsIslandEnabled = false;
			Assert.False(leaf.IsSiteEnabled);
			middle.IsIslandEnabled = true;
			Assert.True(leaf.IsSiteEnabled);

			h.Window.AppWindow.Hide();
			Assert.True(OverlayHarness.Pump(() => !leaf.IsSiteVisible && !middle.IsSiteVisible));
			Assert.False(leaf.Root.IsVisible);

			middle.Dispose();
			Assert.True(leafLink.IsClosed);
			Assert.False(leaf.IsConnected);
			Assert.False(middleLink.SiteView.IsConnected);
			Assert.Equal(new[] { middleLink }, parent.Children);
		});
	}

	[Fact]
	public void A_link_refuses_what_cannot_be_hosted()
	{
		Run(() =>
		{
			var parent = Created(out var compositor, out _);
			var link = ChildSiteLink.Create(parent, compositor.CreateContainerVisual());
			Assert.Throws<InvalidOperationException>(() => link.Connect(parent));
			var child = ContentIsland.Create(compositor.CreateContainerVisual());
			link.Connect(child);
			var cycle = ChildSiteLink.Create(child, compositor.CreateContainerVisual());
			Assert.Throws<InvalidOperationException>(() => cycle.Connect(parent));
			var other = ChildSiteLink.Create(parent, compositor.CreateContainerVisual());
			Assert.Throws<InvalidOperationException>(() => other.Connect(child));
			Assert.Throws<ArgumentNullException>(() => link.Connect(null!));
			Assert.Throws<ArgumentNullException>(() => ChildSiteLink.Create(null!, compositor.CreateContainerVisual()));
			Assert.Throws<ArgumentNullException>(() => ChildSiteLink.Create(parent, null!));

			var second = ContentIsland.Create(compositor.CreateContainerVisual());
			link.Connect(second);
			Assert.False(child.IsConnected);
			Assert.True(second.IsConnected);

			link.Dispose();
			Assert.Throws<InvalidOperationException>(() => link.Connect(child));
			parent.Dispose();
			Assert.Throws<InvalidOperationException>(() => ChildSiteLink.Create(parent, compositor.CreateContainerVisual()));
		});
	}

	[Fact]
	public void The_converter_maps_local_coordinates_to_screen_pixels_and_back()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var island = h.XamlRoot.ContentIsland;
			var origin = h.Window.AppWindow.Position;
			double scale = island.RasterizationScale;
			var converter = ContentCoordinateConverter.CreateForWindowId(h.Window.AppWindow.Id);

			var screen = converter.ConvertLocalToScreen(new Point(10, 20));
			Assert.Equal(origin.X + (int)Math.Round(10 * scale), screen.X);
			Assert.Equal(origin.Y + (int)Math.Round(20 * scale), screen.Y);
			var back = island.CoordinateConverter.ConvertScreenToLocal(screen);
			Assert.Equal(10, back.X, 0.6);
			Assert.Equal(20, back.Y, 0.6);

			var points = converter.ConvertLocalToScreen(new[] { new Point(0, 0), new Point(2.4, 2.4) });
			Assert.Equal(origin.X, points[0].X);
			var floor = converter.ConvertLocalToScreen(new[] { new Point(1.5, 1.5) }, ContentCoordinateRoundingMode.Floor)[0];
			var ceiling = converter.ConvertLocalToScreen(new[] { new Point(1.5, 1.5) }, ContentCoordinateRoundingMode.Ceiling)[0];
			Assert.True(ceiling.X - floor.X == (1.5 * scale == Math.Floor(1.5 * scale) ? 0 : 1));
			var round = converter.ConvertLocalToScreen(new[] { new Point(1.5, 1.5) }, ContentCoordinateRoundingMode.Round)[0];
			Assert.InRange(round.X, floor.X, ceiling.X);

			var rect = converter.ConvertLocalToScreen(new Rect(1.25, 2.25, 10.5, 4.5));
			Assert.True(rect.X <= origin.X + 1.25 * scale && rect.X + rect.Width >= origin.X + 11.75 * scale - 1e-6);
			Assert.True(rect.Y <= origin.Y + 2.25 * scale && rect.Y + rect.Height >= origin.Y + 6.75 * scale - 1e-6);
			var local = converter.ConvertScreenToLocal(new RectInt32(origin.X + 40, origin.Y + 60, 80, 30));
			Assert.Equal(40 / scale, local.X, 3);
			Assert.Equal(60 / scale, local.Y, 3);
			Assert.Equal(80 / scale, local.Width, 3);
			Assert.Equal(30 / scale, local.Height, 3);
			var many = converter.ConvertScreenToLocal(new[] { new PointInt32(origin.X, origin.Y) });
			Assert.Equal(0, many[0].X, 3);

			Assert.Throws<ArgumentException>(() => ContentCoordinateConverter.CreateForWindowId(new WindowId(42)));
			Assert.Throws<ArgumentNullException>(() => converter.ConvertLocalToScreen((Point[])null!));
		});
	}

	[Fact]
	public void The_converter_of_a_child_island_applies_its_transform()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var parent = h.XamlRoot.ContentIsland;
			var compositor = h.Window.Compositor;
			var link = ChildSiteLink.Create(parent, compositor.CreateContainerVisual());
			var child = ContentIsland.Create(compositor.CreateContainerVisual());
			Assert.Throws<InvalidOperationException>(() => child.CoordinateConverter.ConvertLocalToScreen(new Point(1, 1)));
			link.Connect(child);
			link.LocalToParentTransformMatrix = Matrix4x4.CreateTranslation(30, 40, 0);
			var origin = h.Window.AppWindow.Position;
			double scale = parent.RasterizationScale;
			var screen = child.CoordinateConverter.ConvertLocalToScreen(new Point(0, 0));
			Assert.Equal(origin.X + (int)Math.Round(30 * scale), screen.X);
			Assert.Equal(origin.Y + (int)Math.Round(40 * scale), screen.Y);
			var viaSite = link.SiteView.CoordinateConverter.ConvertLocalToScreen(new Point(0, 0));
			Assert.Equal(screen, viaSite);
			var local = child.CoordinateConverter.ConvertScreenToLocal(screen);
			Assert.Equal(0, local.X, 0.6);
			Assert.Equal(0, local.Y, 0.6);
		});
	}
}
