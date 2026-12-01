using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// Text content is placed by HorizontalContentAlignment, as in WPF. CRM's labels: the Cockpit's master data
/// (a style sets Center) and the search box's "Cid" label (MinWidth 100, Right, at a negative left margin, so only
/// right-aligned text is on screen).
/// </summary>
public class ContentAlignmentTextTests : WpfGtkTestBase
{
	static Gtk.Label TextOf(Label label) => (Gtk.Label)label.AccessibleTarget;

	public ContentAlignmentTextTests() => System.Windows.Themes.Generic.Reset();

	static void Shown(WpfWindow win, FrameworkElement probe)
	{
		win.Show();
		Assert.True(GtkPump.Until(() => probe.Widget.IsMapped && probe.ActualWidth > 0), "never laid out");
		GtkPump.Until(() => false, 200);
	}

	[Theory]
	[InlineData(HorizontalAlignment.Left, 0f)]
	[InlineData(HorizontalAlignment.Stretch, 0f)]
	[InlineData(HorizontalAlignment.Center, 0.5f)]
	[InlineData(HorizontalAlignment.Right, 1f)]
	public void A_Label_aligns_its_text_across_its_whole_width(HorizontalAlignment alignment, float xalign) => Run(() =>
	{
		var label = new Label { Content = "Cid", Width = 200, HorizontalContentAlignment = alignment };
		var panel = new StackPanel();
		panel.Children.Add(label);
		var win = new WpfWindow { Width = 400, Height = 200, Content = panel };
		try
		{
			Shown(win, label);
			var text = TextOf(label);
			Assert.Equal(xalign, text.Xalign);
			Assert.True(text.ComputeBounds(label.Widget, out var b));
			Assert.Equal(label.ActualWidth - 10, b.Width, 1); // minus the default Padding 5
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_style_setter_and_a_later_change_both_apply() => Run(() =>
	{
		var style = new Style(typeof(Label));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
		var label = new Label { Content = "3", Style = style };
		_ = label.Widget;

		Assert.Equal(0.5f, TextOf(label).Xalign);
		label.HorizontalContentAlignment = HorizontalAlignment.Right;
		Assert.Equal(1f, TextOf(label).Xalign);
	});

	[Fact]
	public void Plain_ContentControl_text_starts_at_the_left_as_in_WPF() => Run(() =>
	{
		var host = new ContentControl { Content = "text" };
		var panel = new StackPanel();
		panel.Children.Add(host);
		var win = new WpfWindow { Width = 400, Height = 200, Content = panel };
		try
		{
			Shown(win, host);
			var label = FindLabel(host.Widget);
			Assert.NotNull(label);
			Assert.Equal(0f, label!.Xalign);
		}
		finally { win.Close(); }
	});

	static Gtk.Label? FindLabel(Gtk.Widget root)
	{
		if (root is Gtk.Label l) return l;
		for (var child = root.FirstChild; child != null; child = child.NextSibling)
			if (FindLabel(child) is { } found) return found;
		return null;
	}
}
