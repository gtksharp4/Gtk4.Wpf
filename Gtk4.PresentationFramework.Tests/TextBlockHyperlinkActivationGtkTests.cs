using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>A Hyperlink inside any TextBlock raises Click (and RequestNavigate) like WPF.</summary>
public class TextBlockHyperlinkActivationGtkTests : WpfGtkTestBase
{
	const string Uri1 = "http://example.org/a";

	static Hyperlink Link(string text, string? uri = null)
	{
		var link = new Hyperlink { NavigateUri = uri == null ? null : new Uri(uri) };
		link.Inlines.Add(new Run(text));
		return link;
	}

	static List<Gtk.Label> Labels(Gtk.Widget root)
	{
		var all = new List<Gtk.Label>();
		void Walk(Gtk.Widget w)
		{
			if (w is Gtk.Label l) all.Add(l);
			for (var c = w.FirstChild; c != null; c = c.NextSibling) Walk(c);
		}
		Walk(root);
		return all;
	}

	static Gtk.Label InnerLabel(TextBlock block) => Labels(block.Widget).First(l => l.UseMarkup);

	static bool Activate(Gtk.Label label, string href)
	{
		var result = GLib.Signal.Emit(label, "activate-link", href);
		return result is true;
	}

	[Fact]
	public void A_NavigateUri_link_raises_Click_and_RequestNavigate_once_and_claims_the_signal() => Run(() =>
	{
		var link = Link("Go", Uri1);
		var block = new TextBlock();
		block.Inlines.Add(link);
		int clicks = 0, navs = 0;
		Uri? uri = null;
		link.Click += (_, _) => clicks++;
		link.RequestNavigate += (s, e) =>
		{
			navs++;
			uri = e.Uri;
			e.Handled = true;
		};
		_ = block.Widget;
		Assert.True(Activate(InnerLabel(block), link.NavigateUri!.ToString()));
		Assert.Equal(1, clicks);
		Assert.Equal(1, navs);
		Assert.Equal(link.NavigateUri, uri);
	});

	[Fact]
	public void A_link_in_a_TextBlock_with_an_InlineUIContainer_activates_too() => Run(() =>
	{
		var link = Link("Go", Uri1);
		var block = new TextBlock();
		block.Inlines.Add(link);
		block.Inlines.Add(new InlineUIContainer(new Button { Content = "B" }));
		int clicks = 0;
		link.Click += (_, _) => clicks++;
		link.RequestNavigate += (s, e) => e.Handled = true;
		_ = block.Widget;
		Assert.IsType<Gtk.Overlay>(block.Widget);
		Assert.True(Activate(InnerLabel(block), link.NavigateUri!.ToString()));
		Assert.Equal(1, clicks);
	});

	[Fact]
	public void A_Click_only_link_is_drawn_as_a_link_and_raises_only_Click() => Run(() =>
	{
		var link = Link("Go");
		var block = new TextBlock();
		block.Inlines.Add(link);
		int clicks = 0, navs = 0;
		link.Click += (_, _) => clicks++;
		link.RequestNavigate += (s, e) => navs++;
		_ = block.Widget;
		var label = InnerLabel(block);
		Assert.Contains("<a href=", block.BuildMarkup());
		Assert.True(Activate(label, link.SyntheticHref));
		Assert.Equal(1, clicks);
		Assert.Equal(0, navs);
	});

	[Fact]
	public void Two_Click_only_links_raise_only_their_own_Click() => Run(() =>
	{
		var a = Link("A");
		var b = Link("B");
		var block = new TextBlock();
		block.Inlines.Add(a);
		block.Inlines.Add(new Run(" "));
		block.Inlines.Add(b);
		int ca = 0, cb = 0;
		a.Click += (_, _) => ca++;
		b.Click += (_, _) => cb++;
		_ = block.Widget;
		var label = InnerLabel(block);
		Activate(label, b.SyntheticHref);
		Assert.Equal((0, 1), (ca, cb));
		Activate(label, a.SyntheticHref);
		Assert.Equal((1, 1), (ca, cb));
	});

	[Fact]
	public void A_Click_only_link_inside_a_Span_activates() => Run(() =>
	{
		var link = Link("Go");
		var span = new Span();
		span.Inlines.Add(link);
		var block = new TextBlock();
		block.Inlines.Add(span);
		int clicks = 0;
		link.Click += (_, _) => clicks++;
		_ = block.Widget;
		Activate(InnerLabel(block), link.SyntheticHref);
		Assert.Equal(1, clicks);
	});

	[Fact]
	public void Click_bubbles_to_the_TextBlock_and_StackPanel_with_the_Hyperlink_as_source() => Run(() =>
	{
		var link = Link("Go");
		var block = new TextBlock();
		block.Inlines.Add(link);
		var panel = new StackPanel { Children = { block } };
		object? onBlock = null, onPanel = null;
		block.AddHandler(Hyperlink.ClickEvent, new RoutedEventHandler((s, e) => onBlock = e.Source));
		panel.AddHandler(Hyperlink.ClickEvent, new RoutedEventHandler((s, e) => onPanel = e.Source));
		link.OnClick();
		Assert.Same(link, onBlock);
		Assert.Same(link, onPanel);
	});

	[Fact]
	public void ClickEvent_is_a_bubbling_routed_event_and_Click_removes_its_handler() => Run(() =>
	{
		Assert.Equal(RoutingStrategy.Bubble, Hyperlink.ClickEvent.RoutingStrategy);
		Assert.Equal("Click", Hyperlink.ClickEvent.Name);
		var link = Link("Go");
		int clicks = 0;
		RoutedEventHandler h = (_, _) => clicks++;
		link.Click += h;
		link.OnClick();
		link.Click -= h;
		link.OnClick();
		Assert.Equal(1, clicks);
	});

	[Fact]
	public void A_Click_only_link_in_a_ListBoxItem_raises_Click_once_per_activation() => Run(() =>
	{
		var link = Link("Go");
		var item = new ListBoxItem { Content = link };
		int clicks = 0;
		link.Click += (_, _) => clicks++;
		_ = item.Widget;
		var label = Labels(item.Widget).First(l => l.UseMarkup);
		Activate(label, link.SyntheticHref);
		Assert.Equal(1, clicks);
	});

	[Fact]
	public void A_real_capture_click_on_a_Click_only_link_raises_Click_once() => Run(() =>
	{
		var link = Link("Go");
		var block = new TextBlock();
		block.Inlines.Add(link);
		var window = new WpfWindow { Content = new StackPanel { Children = { block } }, Width = 300, Height = 200 };
		window.Show();
		Assert.True(GtkPump.Until(() => block.Widget.IsMapped && block.Widget.Width > 0));
		GtkPump.For(200);
		int clicks = 0;
		link.Click += (_, _) => clicks++;
		var label = InnerLabel(block);
		var controllers = label.ObserveControllers();
		Gtk.GestureClick? click = null;
		for (uint i = 0; i < controllers.NItems; i++)
		{
			var controller = controllers.GetObject(i);
			if (controller is Gtk.GestureClick { PropagationPhase: Gtk.PropagationPhase.Capture } gc) click = gc;
			if (controller is Gtk.EventControllerMotion)
				GLib.Signal.Emit(controller, "motion", 4.0, label.Height / 2.0);
		}
		Assert.NotNull(click);
		Assert.Equal(link.SyntheticHref, label.CurrentUri);
		GLib.Signal.Emit(click!, "pressed", 1, 4.0, label.Height / 2.0);
		GLib.Signal.Emit(click!, "released", 1, 4.0, label.Height / 2.0);
		Assert.Equal(1, clicks);
		window.Close();
	});

	[Fact]
	public void A_Click_only_link_in_FlowDocument_markup_stays_underlined_without_an_anchor() => Run(() =>
	{
		var doc = new FlowDocument(new Paragraph(Link("Go")));
		var markup = FlowBox.Build(doc, 16)[0].Markup;
		Assert.Contains("<u>", markup);
		Assert.DoesNotContain("<a", markup);
	});

	[Fact]
	public void A_paged_paragraph_with_a_NavigateUri_link_keeps_its_text() => Run(() =>
	{
		var para = new Paragraph(new Run("before "));
		para.Inlines.Add(Link("linktext", Uri1));
		var box = FlowBox.Build(new FlowDocument(para), 16)[0];
		var layout = new Pango.Layout(GtkFontCatalog.FontMap!.CreateContext());
		layout.SetMarkup(box.Markup);
		Assert.Contains("linktext", layout.Text);
	});

	[Fact]
	public void Hyperlink_ClickEvent_is_ButtonBase_ClickEvent_and_reaches_ancestor_handlers() => Run(() =>
	{
		Assert.Same(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, Hyperlink.ClickEvent);
		var link = Link("Go");
		var block = new TextBlock();
		block.Inlines.Add(link);
		var panel = new StackPanel { Children = { block } };
		object? source = null;
		panel.AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent,
			new RoutedEventHandler((s, e) => source = e.Source));
		link.OnClick();
		Assert.Same(link, source);
	});

	[Fact]
	public void Two_links_to_the_same_uri_raise_only_their_own_events() => Run(() =>
	{
		var a = Link("A", Uri1);
		var b = Link("B", Uri1);
		var block = new TextBlock();
		block.Inlines.Add(a);
		block.Inlines.Add(new Run(" "));
		block.Inlines.Add(b);
		int ca = 0, cb = 0;
		a.Click += (_, _) => ca++;
		b.Click += (_, _) => cb++;
		a.RequestNavigate += (_, e) => e.Handled = true;
		b.RequestNavigate += (_, e) => e.Handled = true;
		_ = block.Widget;
		var label = InnerLabel(block);
		Assert.Contains(b.SyntheticHref, block.BuildMarkup());
		Activate(label, b.SyntheticHref);
		Assert.Equal((0, 1), (ca, cb));
		Activate(label, Uri1);
		Assert.Equal((1, 1), (ca, cb));
	});

	[Fact]
	public void A_synthetic_href_of_a_link_that_gained_a_NavigateUri_is_still_claimed() => Run(() =>
	{
		var link = Link("Go");
		var block = new TextBlock();
		block.Inlines.Add(link);
		_ = block.Widget;
		var label = InnerLabel(block);
		var synthetic = link.SyntheticHref;
		link.NavigateUri = new Uri(Uri1);
		link.RequestNavigate += (_, e) => e.Handled = true;
		Assert.True(Activate(label, synthetic));
	});
}
