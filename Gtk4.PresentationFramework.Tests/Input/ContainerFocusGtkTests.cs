using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Input;

/// <summary>
/// GTK 4 <c>can-focus = false</c> blocks focus for a widget's whole subtree, while WPF
/// <see cref="UIElement.Focusable"/>/<see cref="UIElement.IsTabStop"/> are element-only. Elements that host other
/// elements must therefore leave <c>CanFocus</c> true and use <c>Focusable</c> for their own focus.
/// </summary>
public class ContainerFocusGtkTests : WpfGtkTestBase
{
	[Fact]
	public void UserControl_keeps_CanFocus_and_clears_only_its_own_Focusable() => Run(() =>
	{
		var tb = new TextBox();
		var uc = new UserControl { Content = tb };
		_ = uc.Widget;
		_ = tb.Widget;

		Assert.True(uc.Widget.CanFocus);
		Assert.False(uc.Widget.Focusable);
		for (var w = tb.FocusWidget; w != null && !ReferenceEquals(w, uc.Widget); w = w.Parent)
			Assert.True(w.CanFocus, w.GetType().Name);
	});

	[Fact]
	public void TextBox_in_a_UserControl_takes_GTK_focus_in_a_shown_window() => Run(() =>
	{
		var tb = new TextBox();
		var win = new WpfWindow { Content = new UserControl { Content = tb }, Width = 300, Height = 200 };
		win.Show();
		try
		{
			Assert.True(GtkPump.Until(() => tb.FocusWidget.IsMapped), "never mapped");
			Assert.True(tb.FocusWidget.GrabFocus());
			Assert.True(GtkPump.Until(() => tb.IsKeyboardFocused), "never focused");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Grid_with_Focusable_false_keeps_CanFocus() => Run(() =>
	{
		var grid = new Grid { Focusable = false };
		grid.Children.Add(new TextBox());
		_ = grid.Widget;

		Assert.True(grid.Widget.CanFocus);
		Assert.False(grid.Widget.Focusable);
	});

	[Fact]
	public void StackPanel_with_IsTabStop_false_keeps_CanFocus() => Run(() =>
	{
		var panel = new StackPanel { IsTabStop = false };
		panel.Children.Add(new TextBox());
		_ = panel.Widget;

		Assert.True(panel.Widget.CanFocus);
		Assert.False(panel.Widget.Focusable);
	});

	[Fact]
	public void Button_IsTabStop_toggles_widget_Focusable_and_restores_the_GTK_default() => Run(() =>
	{
		var button = new Button { IsTabStop = false };
		_ = button.Widget;
		Assert.True(button.Widget.CanFocus);
		Assert.False(button.Widget.Focusable);

		button.IsTabStop = true;
		Assert.True(button.Widget.Focusable);
	});

	[Fact]
	public void Collapsed_UserControl_still_has_CanFocus_false() => Run(() =>
	{
		var uc = new UserControl { Content = new TextBox(), Visibility = Visibility.Collapsed };
		_ = uc.Widget;

		Assert.False(uc.Widget.CanFocus);
	});
}
