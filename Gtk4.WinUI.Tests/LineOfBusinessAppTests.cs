using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Behaviour a WinUI 3 line-of-business app relies on (found running a ported CRM sample): real window handles and
/// sizes, UserControl layout, implicit ContentPresenter content, the generic.xaml default style keys and null text.
/// </summary>
public class LineOfBusinessAppTests : GtkTestBase
{
	[DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);

	[Fact]
	public void WindowNative_handle_is_the_real_HWND_on_Windows() => Run(() =>
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "HWNDs exist on Windows only.");
		var window = new Window();
		try { Assert.True(IsWindow(WindowNative.GetWindowHandle(window)), "Win32 accepts the handle"); }
		finally { window.Close(); }
	});

	[Fact]
	public void A_resize_before_Activate_gives_the_window_that_outer_size() => Run(() =>
	{
		// The handle is realized in the constructor, so the resize lands on an existing window: it must still apply.
		var window = new Window { Content = new Grid() };
		try
		{
			window.AppWindow.Resize(new SizeInt32(900, 500));
			window.Activate();
			var native = (Gtk.Window)window.Peer.Widget;
			Pump(() => native.Width == 884, 3000);
			Assert.Equal((900, 500), (window.AppWindow.Size.Width, window.AppWindow.Size.Height));
			// As in WinUI at 96 dpi, the client is the outer size less the 8 px frame on the sides and the bottom.
			Assert.Equal((884, 492), (native.Width, native.Height));
		}
		finally { window.Close(); }
	});

	[Fact]
	public void UserControl_content_fills_the_control_without_a_template() => Run(() =>
	{
		var grid = new Grid();
		var control = new UserControl { Content = grid };
		var window = new Window { Content = new Page { Content = control } };
		try
		{
			window.Activate();
			Pump(() => grid.ActualHeight > 0 && control.ActualHeight > 0);
			Assert.Equal(control.ActualWidth, grid.ActualWidth);
			Assert.Equal(control.ActualHeight, grid.ActualHeight);
		}
		finally { window.Close(); }
	});

	const string PageCode = @"
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public partial class Sample : Page
	{
		public Sample() { InitializeComponent(); }
	}
}";

	[Fact]
	public void A_ContentPresenter_without_Content_presents_the_templated_buttons_content()
	{
		// Built before Run: the generator reads the test context, which does not flow to the GTK thread.
		var type = GeneratedPage.Build(GeneratedPage.Xaml(@"
<Page.Resources>
  <Style TargetType=""Button"">
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""Button"">
          <Border Background=""Black""><ContentPresenter HorizontalAlignment=""Center""/></Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</Page.Resources>
<Grid><Button x:Name=""B"" Content=""Hi""/></Grid>"), PageCode);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var window = new Window { Content = page };
			try
			{
				window.Activate();
				var button = (Button)page.FindName("B");
				var presenter = ((Border)button.TemplateRoot!).Child as ContentPresenter;
				Pump(() => Equals(presenter?.Content, "Hi"), 2000);
				Assert.Equal("Hi", presenter!.Content);
				button.Content = "Bye";
				Assert.Equal("Bye", presenter.Content);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_generic_xaml_default_style_keys_resolve() => Run(() =>
	{
		// What {StaticResource DefaultTextBoxStyle} falls back to once the application resources miss the key.
		foreach (var key in new[] { "DefaultButtonStyle", "DefaultTextBoxStyle", "DefaultComboBoxStyle", "DefaultListViewItemStyle" })
		{
			Assert.True(FluentResources.TryGet(key, ElementTheme.Light, out var value), key);
			var style = Assert.IsType<Style>(value);
			Assert.Equal(key.Substring("Default".Length, key.Length - "DefaultStyle".Length), style.TargetType.Name);
		}
	});

	sealed class Source { public string? Name => null; }

	[Fact]
	public void A_TextBlock_bound_to_a_null_string_shows_no_text() => Run(() =>
	{
		var text = new TextBlock { Text = "before" };
		var host = new UserControl { DataContext = new Source() };
		text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
		host.Content = text;
		Assert.Equal(string.Empty, text.Text);
		Assert.Empty(text.Inlines);
	});

	[Fact]
	public void RenderTransformOrigin_reaches_the_peer() => Run(() =>
	{
		var element = new Border { RenderTransformOrigin = new Windows.Foundation.Point(0.25, 0.75) };
		Assert.Equal(new System.Windows.Point(0.25, 0.75), element.Peer.RenderTransformOrigin);
	});

	static IEnumerable<DependencyObject> Descendants(DependencyObject element)
	{
		if (element is not UIElement ui) yield break;
		foreach (var child in ui.LogicalChildren)
		{
			yield return child;
			foreach (var below in Descendants(child))
				yield return below;
		}
	}

	[Fact]
	public void An_implicit_Button_style_does_not_restyle_the_CalendarDatePicker_field() => Run(() =>
	{
		// WinUI's CalendarDatePicker template draws its field without a Button.
		var style = new Style(typeof(Button));
		style.Setters.Add(new Setter(FrameworkElement.WidthProperty, 33.0));
		var picker = new CalendarDatePicker();
		var button = new Button();
		var grid = new Grid { Children = { picker, button } };
		grid.Resources[typeof(Button)] = style;
		var window = new Window { Content = grid };
		try
		{
			window.Activate();
			Pump(() => button.Width == 33.0, 2000);
			Assert.Equal(33.0, button.Width);
			var field = Descendants(picker).OfType<Button>().First(); // the field; the calendar header buttons follow
			Assert.NotEqual(33.0, field.Width);
		}
		finally { window.Close(); }
	});
}
