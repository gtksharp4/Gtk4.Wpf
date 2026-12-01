using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// CRM's start window: a Page holding a UserControl whose Grid fills the window, Buttons drawn by an application
/// ControlTemplate, and labels bound to <c>Strings[Key]</c> of a ResourceDictionary.
/// </summary>
public class CrmStartWindowFidelityTests : WpfGtkTestBase
{
	static void Shown(WpfWindow win, FrameworkElement probe)
	{
		win.Show();
		Assert.True(GtkPump.Until(() => probe.Widget.IsMapped && probe.ActualHeight > 0), "never laid out");
		GtkPump.Until(() => false, 200);
	}

	[Fact]
	public void A_UserControl_in_a_Page_fills_the_window_with_no_empty_label_above_its_content() => Run(() =>
	{
		var grid = new Grid();
		grid.Children.Add(new Button { Content = "x", VerticalAlignment = VerticalAlignment.Top });
		var view = new UserControl { Content = grid };
		var page = new Page { Content = view };
		var win = new WpfWindow { Width = 400, Height = 300, Content = page };
		try
		{
			Shown(win, grid);
			Assert.True(page.ActualHeight > 150, $"page {page.ActualHeight}");
			Assert.Equal(page.ActualHeight, view.ActualHeight, 1);
			Assert.Equal(view.ActualHeight, grid.ActualHeight, 1);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_ContentControl_with_top_content_alignment_keeps_its_content_at_natural_height() => Run(() =>
	{
		var grid = new Grid();
		grid.Children.Add(new Button { Content = "x" });
		var host = new ContentControl { Content = grid };
		var win = new WpfWindow { Width = 400, Height = 300, Content = host };
		try
		{
			Shown(win, grid);
			Assert.True(grid.ActualHeight < host.ActualHeight / 2, $"grid {grid.ActualHeight} of {host.ActualHeight}");
		}
		finally { win.Close(); }
	});

	static ControlTemplate BorderTemplate() => new ControlTemplate(typeof(Button))
	{
		Factory = () => new Border { Child = new ContentPresenter() },
	};

	[Fact]
	public void An_application_template_is_drawn_inside_the_native_button_and_sizes_it() => Run(() =>
	{
		var button = new Button { Content = "Cockpit", Height = 20, Width = 75, Template = BorderTemplate() };
		var panel = new StackPanel();
		panel.Children.Add(button);
		var win = new WpfWindow { Width = 300, Height = 200, Content = panel };
		try
		{
			Shown(win, button);
			var gtk = (Gtk.Button)button.Widget;
			var root = Assert.IsType<Border>(button.TemplateRootInternal);
			Assert.Same(root.Widget, gtk.Child);
			Assert.True(gtk.HasCssClass("wpf-templated"));
			Assert.Equal(20, button.ActualHeight, 1);

			button.Content = "Customers";
			Assert.Same(root.Widget, gtk.Child);

			button.Template = null;
			Assert.False(gtk.HasCssClass("wpf-templated"));
			Assert.Equal("Customers", gtk.Label);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_theme_template_keeps_the_native_button_look() => Run(() =>
	{
		var template = BorderTemplate();
		template.IsThemeTemplate = true;
		var button = new Button { Content = "x", Template = template };
		var win = new WpfWindow { Width = 300, Height = 200, Content = button };
		try
		{
			Shown(win, button);
			var gtk = (Gtk.Button)button.Widget;
			Assert.False(gtk.HasCssClass("wpf-templated"));
			Assert.Equal("x", gtk.Label);
		}
		finally { win.Close(); }
	});

	sealed class Vm : INotifyPropertyChanged
	{
		ResourceDictionary _strings = new ResourceDictionary { ["Cockpit"] = "Cockpit" };

		public ResourceDictionary Strings
		{
			get => _strings;
			set
			{
				_strings = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Strings)));
			}
		}

		public ObservableCollection<string> Items { get; } = new ObservableCollection<string> { "a", "b" };

		public Dictionary<string, int> Counts { get; } = new Dictionary<string, int> { ["x"] = 3 };

		public int[,] Grid { get; } = { { 1, 2 }, { 3, 4 } };

		public event PropertyChangedEventHandler? PropertyChanged;
	}

	static TextBlock Bound(object source, string path)
	{
		var text = new TextBlock { DataContext = source };
		text.SetBinding(TextBlock.TextProperty, new Binding(path) { FallbackValue = "fallback" });
		return text;
	}

	[Fact]
	public void An_indexed_path_reads_a_ResourceDictionary_a_list_a_dictionary_and_an_array() => Run(() =>
	{
		var vm = new Vm();
		Assert.Equal("Cockpit", Bound(vm, "Strings[Cockpit]").Text);
		Assert.Equal("b", Bound(vm, "Items[1]").Text);
		Assert.Equal("3", Bound(vm, "Counts[x]").Text);
		Assert.Equal("3", Bound(vm, "Grid[1,0]").Text);
		Assert.Equal("a", Bound(vm.Items, "[0]").Text);
		Assert.Equal("1", Bound(vm, "Items[1].Length").Text);
	});

	[Fact]
	public void A_missing_key_or_index_falls_back_instead_of_throwing() => Run(() =>
	{
		var vm = new Vm();
		Assert.Equal("fallback", Bound(vm, "Counts[nope]").Text);
		Assert.Equal("fallback", Bound(vm, "Items[7]").Text);
		Assert.Equal("fallback", Bound(vm, "Items[x]").Text);
	});

	[Fact]
	public void An_indexed_binding_follows_a_change_of_the_indexed_property() => Run(() =>
	{
		var vm = new Vm();
		var strings = Bound(vm, "Strings[Cockpit]");

		vm.Strings = new ResourceDictionary { ["Cockpit"] = "Cabina" };

		Assert.Equal("Cabina", strings.Text);
	});
}
