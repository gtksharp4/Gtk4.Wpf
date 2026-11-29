using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Links in a FlowDocument shown by the scroll viewer and the reader reach the Hyperlink; Hyperlink.Command.</summary>
public class FlowDocumentLinkRoutingGtkTests : WpfGtkTestBase
{
	sealed class Probe : ICommand
	{
		public bool Can = true;
		public List<string> Log = new();
		public event EventHandler? CanExecuteChanged { add { } remove { } }
		public bool CanExecute(object? parameter) => Can;
		public void Execute(object? parameter) => Log.Add("cmd:" + parameter);
	}

	static Hyperlink Link(string text, string? uri = null)
	{
		var link = new Hyperlink { NavigateUri = uri == null ? null : new Uri(uri) };
		link.Inlines.Add(new Run(text));
		return link;
	}

	static (FlowDocument doc, Hyperlink nav, Hyperlink clickOnly, Hyperlink dup) Document(List<string> log)
	{
		var nav = Link("a", "http://example.org/a");
		var clickOnly = Link("b");
		var dup = Link("c", "http://example.org/a");
		foreach (var (name, link) in new[] { ("nav", nav), ("click", clickOnly), ("dup", dup) })
		{
			var n = name;
			link.Click += (_, _) => log.Add(n + ":click");
			link.RequestNavigate += (_, e) => { log.Add(n + ":nav"); e.Handled = true; };
		}
		var p = new Paragraph();
		p.Inlines.Add(nav);
		p.Inlines.Add(clickOnly);
		p.Inlines.Add(dup);
		var doc = new FlowDocument();
		doc.Blocks.Add(p);
		return (doc, nav, clickOnly, dup);
	}

	static Gtk.Label? FindLabel(Gtk.Widget w)
	{
		if (w is Gtk.Label l && l.UseMarkup) return l;
		for (var c = w.FirstChild; c != null; c = c.NextSibling)
			if (FindLabel(c) is { } found) return found;
		return null;
	}

	static bool Activate(Gtk.Label label, string href) => GLib.Signal.Emit(label, "activate-link", href) is true;

	static string[] Hrefs(string markup) =>
		System.Text.RegularExpressions.Regex.Matches(markup, "<a href=\"([^\"]*)\"").Select(m => m.Groups[1].Value)
			.ToArray();

	[Fact]
	public void Viewer_links_route_to_the_Hyperlink_and_claim_the_signal() => Run(() =>
	{
		var log = new List<string>();
		var (doc, _, _, _) = Document(log);
		var viewer = new FlowDocumentScrollViewer { Document = doc };
		var label = FindLabel(viewer.Widget)!;
		var hrefs = Hrefs(doc.BuildViewMarkup());
		Assert.Equal(3, hrefs.Length);
		Assert.True(Activate(label, hrefs[0]));
		Assert.True(Activate(label, hrefs[1]));
		Assert.True(Activate(label, hrefs[2]));
		Assert.Equal(new[] { "nav:nav", "nav:click", "click:click", "dup:nav", "dup:click" }, log);
	});

	[Fact]
	public void Reader_links_route_and_survive_a_document_swap() => Run(() =>
	{
		var log = new List<string>();
		var (first, _, _, _) = Document(log);
		var reader = new FlowDocumentReader { Document = first };
		var label = FindLabel(reader.Widget)!;
		var (second, _, _, _) = Document(log);
		reader.Document = second;
		log.Clear();
		var hrefs = Hrefs(second.BuildViewMarkup());
		Assert.True(Activate(label, hrefs[1]));
		Assert.Equal(new[] { "click:click" }, log);
	});

	[Fact]
	public void Paged_markup_still_has_no_anchor_for_Pango() => Run(() =>
	{
		var (doc, _, _, _) = Document(new List<string>());
		Assert.Contains("<a href", doc.BuildViewMarkup());
		Assert.All(FlowBox.Build(doc, 16), b => Assert.DoesNotContain("<a ", b.Markup));
		Assert.Contains("<u>", FlowBox.Build(doc, 16)[0].Markup);
	});

	[Fact]
	public void Command_runs_after_navigation_and_Click_with_the_parameter() => Run(() =>
	{
		var log = new List<string>();
		var (doc, nav, _, _) = Document(log);
		var probe = new Probe { Log = log };
		nav.Command = probe;
		nav.CommandParameter = "p";
		var viewer = new FlowDocumentScrollViewer { Document = doc };
		var label = FindLabel(viewer.Widget)!;
		Assert.True(Activate(label, Hrefs(doc.BuildViewMarkup())[0]));
		Assert.Equal(new[] { "nav:nav", "nav:click", "cmd:p" }, log);
	});

	[Fact]
	public void A_command_that_cannot_execute_blocks_activation() => Run(() =>
	{
		var log = new List<string>();
		var (doc, nav, _, _) = Document(log);
		nav.Command = new Probe { Can = false, Log = log };
		var viewer = new FlowDocumentScrollViewer { Document = doc };
		var label = FindLabel(viewer.Widget)!;
		Assert.True(Activate(label, Hrefs(doc.BuildViewMarkup())[0]));
		Assert.Empty(log);
	});

	[Fact]
	public void A_RoutedCommand_is_routed_to_CommandTarget() => Run(() =>
	{
		var command = new RoutedCommand("t", typeof(FlowDocumentLinkRoutingGtkTests));
		var target = new Border();
		object? received = null;
		target.CommandBindings.Add(new CommandBinding(command, (s, e) => received = e.Parameter));
		var link = Link("x");
		link.Command = command;
		link.CommandParameter = 7;
		link.CommandTarget = target;
		var tb = new TextBlock();
		tb.Inlines.Add(link);
		link.OnClick();
		Assert.Equal(7, received);
	});

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void A_RoutedCommand_without_CommandTarget_reaches_an_ancestor_CommandBinding_from_a_TextBlock(bool can) =>
		Run(() =>
		{
			var command = new RoutedCommand("t2", typeof(FlowDocumentLinkRoutingGtkTests));
			var log = new List<string>();
			var host = new StackPanel();
			host.CommandBindings.Add(new CommandBinding(command, (s, e) => log.Add("exec:" + e.Parameter),
				(s, e) => e.CanExecute = can));
			var link = Link("x", "http://example.org/x");
			link.Command = command;
			link.CommandParameter = "p";
			link.Click += (_, _) => log.Add("click");
			link.RequestNavigate += (_, e) => { log.Add("nav"); e.Handled = true; };
			var tb = new TextBlock();
			tb.Inlines.Add(link);
			host.Children.Add(tb);
			var label = FindLabel(tb.Widget)!;
			Assert.True(Activate(label, link.Href));
			Assert.Equal(can ? new[] { "nav", "click", "exec:p" } : Array.Empty<string>(), log);
		});

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void A_RoutedCommand_without_CommandTarget_reaches_the_viewer_CommandBinding(bool can) => Run(() =>
	{
		var command = new RoutedCommand("t3", typeof(FlowDocumentLinkRoutingGtkTests));
		var log = new List<string>();
		var (doc, nav, _, _) = Document(log);
		nav.Command = command;
		nav.CommandParameter = "p";
		var viewer = new FlowDocumentScrollViewer { Document = doc };
		viewer.CommandBindings.Add(new CommandBinding(command, (s, e) => log.Add("exec:" + e.Parameter),
			(s, e) => e.CanExecute = can));
		var label = FindLabel(viewer.Widget)!;
		Assert.True(Activate(label, Hrefs(doc.BuildViewMarkup())[0]));
		Assert.Equal(can ? new[] { "nav:nav", "nav:click", "exec:p" } : Array.Empty<string>(), log);
	});
}
