using System.Collections.Generic;
using System.Windows.Controls;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>A child inserted into a StackPanel takes its place among the others, not the end of the GTK box.</summary>
public class StackPanelInsertTests : WpfGtkTestBase
{
	static List<Gtk.Widget> Siblings(StackPanel panel)
	{
		var widgets = new List<Gtk.Widget>();
		for (var w = ((Gtk.Widget)panel.Widget).FirstChild; w != null; w = w.NextSibling)
			widgets.Add(w);
		return widgets;
	}

	[Fact]
	public void Insert_in_the_middle_puts_the_widget_between_its_neighbours() => Run(() =>
	{
		var panel = new StackPanel { Orientation = Orientation.Horizontal };
		var a = new TextBlock { Text = "a" };
		var b = new TextBlock { Text = "b" };
		var c = new TextBlock { Text = "c" };
		panel.Children.Add(a);
		panel.Children.Add(c);
		_ = panel.Widget;
		panel.Children.Insert(1, b);
		Assert.Equal(new[] { a.Widget, b.Widget, c.Widget }, Siblings(panel));
	});

	[Fact]
	public void Insert_at_the_start_puts_the_widget_first() => Run(() =>
	{
		var panel = new StackPanel();
		var a = new TextBlock { Text = "a" };
		var z = new TextBlock { Text = "z" };
		panel.Children.Add(a);
		_ = panel.Widget;
		panel.Children.Insert(0, z);
		Assert.Equal(new[] { z.Widget, a.Widget }, Siblings(panel));
	});

	[Fact]
	public void Children_added_before_the_widget_exists_keep_their_order() => Run(() =>
	{
		var panel = new StackPanel();
		var a = new TextBlock { Text = "a" };
		var b = new TextBlock { Text = "b" };
		panel.Children.Add(b);
		panel.Children.Insert(0, a);
		Assert.Equal(new[] { a.Widget, b.Widget }, Siblings(panel));
	});
}
