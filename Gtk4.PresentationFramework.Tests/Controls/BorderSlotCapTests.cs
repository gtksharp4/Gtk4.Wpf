using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// WPF measures a Border's child inside the Border's explicit size less its border and padding, so text wider than
/// the Border is clipped instead of widening it. GTK treats a size request as a minimum, so without the slot cap the
/// child's natural width grew the Border (seen with a fallback icon font on Linux). The comparisons are against the
/// same Border with a one-letter child, so they do not depend on the font or on the frame's own chrome.
/// </summary>
public class BorderSlotCapTests : WpfGtkTestBase
{
	static (WpfWindow Win, Border Border) Shown(Border border)
	{
		var host = new StackPanel { Orientation = Orientation.Horizontal };
		host.Children.Add(border);
		var win = new WpfWindow { Content = host, Width = 600, Height = 200 };
		win.Show();
		Assert.True(GtkPump.Until(() => border.Widget.IsMapped && border.Widget.Width > 0), "never laid out");
		GtkPump.For(100);
		return (win, border);
	}

	static Border WithText(string text, double width, Thickness border = default, Thickness padding = default) => new Border
	{
		Width = width,
		BorderThickness = border,
		Padding = padding,
		Child = new TextBlock { Text = text, FontSize = 20 },
	};

	static int WidthOf(Border border)
	{
		var (win, shown) = Shown(border);
		try { return shown.Widget.Width; }
		finally { win.Close(); }
	}

	static string Wide => new string('W', 40);

	// The GTK frame still draws about 8 px of its own chrome around a child (a known gap: WPF adds none, and Padding
	// is not applied as CSS), so the bound allows that; without the cap the 40 Ws made the Border hundreds of px wide.
	const int FrameChrome = 12;

	[Fact]
	public void Text_wider_than_a_fixed_Border_does_not_widen_it() => Run(() =>
	{
		int narrow = WidthOf(WithText("W", 40));
		int wide = WidthOf(WithText(Wide, 40));
		Assert.True(wide <= narrow + FrameChrome, $"narrow {narrow}, wide {wide}");
	});

	[Fact]
	public void Widening_the_Border_later_lets_the_child_grow_with_it() => Run(() =>
	{
		var (win, border) = Shown(WithText(Wide, 40));
		try
		{
			var text = (TextBlock)border.Child!;
			int before = text.Widget.Width;
			Assert.True(before <= 40, $"child is {before} px wide");
			border.Width = 160;
			Assert.True(GtkPump.Until(() => text.Widget.Width > before + 60), $"child stayed {text.Widget.Width} px wide");
		}
		finally { win.Close(); }
	});
}
