using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Hub and HubSection: layout, scrolling, sections in view, header clicks and headers.</summary>
public class HubTests : GtkTestBase
{
	static DataTemplate Body(double width, double height = 120, string? name = null) =>
		GtkTemplateRuntime.CreateDataTemplate(owner => new Border { Width = width, Height = height, Name = name! });

	static HubSection Section(string header, double width, bool interactive = false) =>
		new HubSection { Header = header, ContentTemplate = Body(width), IsHeaderInteractive = interactive, Width = width };

	static Hub NewHub(int sections, double width = 300)
	{
		var hub = new Hub { Header = "Hub" };
		for (int i = 0; i < sections; i++)
			hub.Sections.Add(Section("Section " + i, width));
		return hub;
	}

	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	[Fact]
	public void The_sections_are_laid_out_in_a_row_in_order_under_the_header()
	{
		Run(() =>
		{
			var hub = NewHub(3);
			using var h = new LayoutHarness(hub, 700, 300);
			Assert.True(LayoutHarness.Pump(() => hub.Sections.All(s => s.Peer.Widget.IsMapped && s.ActualWidth > 0)));
			var rects = hub.Sections.Select(s => h.Allocation(s)).ToList();
			Assert.True(rects[1].X >= rects[0].Right - 1.5, $"{rects[1]} follows {rects[0]}");
			Assert.True(rects[2].X >= rects[1].Right - 1.5, $"{rects[2]} follows {rects[1]}");
			Assert.Equal(rects[0].Y, rects[1].Y, 1.5);
			Assert.True(rects[0].Y > 20, "the sections are under the hub header");
			Assert.InRange(hub.Sections[0].ActualWidth, 299, 301);
			Assert.All(hub.Sections, s => Assert.Same(hub, s.Owner));
		});
	}

	[Fact]
	public void A_vertical_hub_stacks_the_sections()
	{
		Run(() =>
		{
			var hub = NewHub(2);
			hub.Orientation = Orientation.Vertical;
			using var h = new LayoutHarness(hub, 500, 700);
			Assert.True(LayoutHarness.Pump(() => hub.Sections.All(s => s.Peer.Widget.IsMapped && s.ActualHeight > 0)));
			var one = h.Allocation(hub.Sections[0]);
			var two = h.Allocation(hub.Sections[1]);
			Assert.True(two.Y >= one.Bottom - 1.5, $"{two} is below {one}");
			Assert.Equal(one.X, two.X, 1.5);
		});
	}

	[Fact]
	public void A_section_shows_its_header_and_the_tree_its_ContentTemplate_builds()
	{
		Run(() =>
		{
			var section = Section("Hello", 200);
			Assert.IsType<Border>(section.BodyRoot);
			Assert.Equal(200, ((Border)section.BodyRoot!).Width);
			var hub = new Hub();
			hub.Sections.Add(section);
			using var h = new LayoutHarness(hub, 400, 300);
			Assert.True(LayoutHarness.Pump(() => section.BodyRoot!.Peer.Widget.IsMapped));
			Assert.Equal(200, h.Allocation(section.BodyRoot!).Width, 1.5);
			section.ContentTemplate = null!;
			Assert.Null(section.BodyRoot);
		});
	}

	[Fact]
	public void Tapping_an_interactive_header_raises_SectionHeaderClick_with_the_section()
	{
		Run(() =>
		{
			var hub = new Hub();
			var plain = Section("Plain", 100);
			var live = Section("Live", 100, interactive: true);
			hub.Sections.Add(plain);
			hub.Sections.Add(live);
			var clicked = new List<HubSection>();
			hub.SectionHeaderClick += (s, e) =>
			{
				Assert.Same(hub, s);
				clicked.Add(e.Section);
			};
			using var h = new LayoutHarness(hub, 500, 300);
			Assert.True(LayoutHarness.Pump(() => live.HeaderRow.Peer.Widget.IsMapped && plain.HeaderRow.Peer.Widget.IsMapped));
			Tap(plain.HeaderRow);
			Assert.Empty(clicked);
			Tap(live.HeaderRow);
			Assert.Same(live, Assert.Single(clicked));
		});
	}

	[Fact]
	public void ScrollToSection_brings_the_section_to_the_leading_edge_and_SectionsInView_follows()
	{
		Run(() =>
		{
			var hub = NewHub(5, 300);
			var changes = new List<(string[] Added, string[] Removed)>();
			hub.SectionsInViewChanged += (s, e) => changes.Add((
				e.AddedSections.Select(x => (string)x.Header).ToArray(),
				e.RemovedSections.Select(x => (string)x.Header).ToArray()));
			using var h = new LayoutHarness(hub, 700, 300);
			Assert.True(LayoutHarness.Pump(() => hub.Sections.All(s => s.ActualWidth > 0) && hub.SectionsInView.Count > 0));
			Assert.Equal(new[] { "Section 0", "Section 1", "Section 2" }, hub.SectionsInView.Select(s => (string)s.Header));

			hub.ScrollToSection(hub.Sections[2]);
			Assert.True(LayoutHarness.Pump(() => hub.SectionsInView.Select(s => (string)s.Header)
				.SequenceEqual(new[] { "Section 2", "Section 3", "Section 4" })));
			Assert.InRange(hub.Scroller.HorizontalOffset, 599, 601);
			Assert.Contains(changes, c => c.Added.Contains("Section 3") || c.Added.Contains("Section 4"));
			Assert.Contains(changes, c => c.Removed.Contains("Section 0"));
		});
	}

	[Fact]
	public void ScrollToSection_rejects_a_section_of_another_hub_and_null()
	{
		Run(() =>
		{
			var hub = NewHub(1);
			Assert.Throws<ArgumentNullException>(() => hub.ScrollToSection(null!));
			Assert.Throws<ArgumentException>(() => hub.ScrollToSection(Section("x", 10)));
		});
	}

	[Fact]
	public void DefaultSectionIndex_scrolls_to_that_section_once_the_hub_is_laid_out()
	{
		Run(() =>
		{
			var hub = NewHub(5, 300);
			hub.DefaultSectionIndex = 4;
			using var h = new LayoutHarness(hub, 700, 300);
			Assert.True(LayoutHarness.Pump(() => hub.Scroller.HorizontalOffset > 0),
				"the hub did not scroll to its default section");
			Assert.Contains(hub.Sections[4], hub.SectionsInView);
		});
	}

	[Fact]
	public void SectionHeaders_follow_the_sections_and_report_changes()
	{
		Run(() =>
		{
			var hub = new Hub();
			var log = new List<string>();
			hub.SectionHeaders.VectorChanged += (s, e) => log.Add(e.CollectionChange + ":" + e.Index);
			var a = Section("A", 10);
			var b = Section("B", 10);
			hub.Sections.Add(a);
			hub.Sections.Insert(0, b);
			Assert.Equal(new object[] { "B", "A" }, hub.SectionHeaders.ToArray());

			a.Header = "A2";
			Assert.Equal("A2", hub.SectionHeaders[1]);
			hub.Sections.Remove(b);
			Assert.Equal(new object[] { "A2" }, hub.SectionHeaders.ToArray());
			Assert.Equal(
				new[]
				{
					nameof(CollectionChange.ItemInserted) + ":0", nameof(CollectionChange.ItemInserted) + ":0",
					nameof(CollectionChange.ItemChanged) + ":1", nameof(CollectionChange.ItemRemoved) + ":0",
				}, log);
			Assert.Throws<NotSupportedException>(() => hub.SectionHeaders.Add("x"));
			Assert.Null(b.Owner);
		});
	}

	[Fact]
	public void A_section_belongs_to_one_hub_and_the_collection_is_a_list()
	{
		Run(() =>
		{
			var hub = new Hub();
			var other = new Hub();
			var section = Section("S", 10);
			hub.Sections.Add(section);
			Assert.Throws<ArgumentException>(() => other.Sections.Add(section));
			Assert.Throws<ArgumentNullException>(() => hub.Sections.Add(null!));
			Assert.True(hub.Sections.Contains(section));
			Assert.Equal(0, hub.Sections.IndexOf(section));
			Assert.False(hub.Sections.Remove(Section("T", 1)));
			var copy = new HubSection[1];
			hub.Sections.CopyTo(copy, 0);
			Assert.Same(section, copy[0]);
			hub.Sections.Clear();
			Assert.Empty(hub.Sections);
			Assert.IsType<HubSectionCollection>(hub.Sections);
		});
	}

	[Fact]
	public void As_a_semantic_zoom_view_MakeVisible_scrolls_to_the_section()
	{
		Run(() =>
		{
			var hub = NewHub(5, 300);
			using var h = new LayoutHarness(hub, 700, 300);
			Assert.True(LayoutHarness.Pump(() => hub.Sections.All(s => s.ActualWidth > 0)));
			Assert.False(hub.IsActiveView);
			Assert.True(hub.IsZoomedInView);
			hub.MakeVisible(new SemanticZoomLocation { Item = hub.Sections[4] });
			Assert.True(LayoutHarness.Pump(() => hub.Scroller.HorizontalOffset > 0));
			hub.ScrollToSection(hub.Sections[0]);
			Assert.True(LayoutHarness.Pump(() => hub.Scroller.HorizontalOffset < 1));
			hub.MakeVisible(new SemanticZoomLocation { Item = "Section 4" });
			Assert.True(LayoutHarness.Pump(() => hub.Scroller.HorizontalOffset > 0));
			Assert.True(LayoutHarness.Pump(() => hub.SectionsInView.Contains(hub.Sections[4])));
		});
	}
}
