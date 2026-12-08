using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;
using Gtk4.WinUI.Tests;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>The runtime half of x:DeferLoadStrategy in the UWP layer, driven the way the generated code drives it.</summary>
public sealed class DeferredLoadTests : GtkTestBase
{
	[Fact]
	public void FindName_realizes_a_placeholder_in_its_slot_and_UnloadObject_restores_it()
	{
		Run(() =>
		{
			TextBlock? field = null;
			var panel = new StackPanel();
			panel.Children.Add(new Button { Name = "Before" });
			panel.Children.Add(GtkDeferredRuntime.CreatePlaceholder("Lazy",
				() => field = new TextBlock { Name = "Lazy", Text = "made" }, () => field = null, null));
			panel.Children.Add(new Button { Name = "After" });
			var page = new Page { Content = panel };

			Assert.Null(field);
			Assert.Equal(3, panel.Children.Count);

			var lazy = Assert.IsType<TextBlock>(page.FindName("Lazy"));
			Assert.Same(lazy, field);
			Assert.Same(lazy, panel.Children[1]);
			Assert.Equal(3, panel.Children.Count);

			XamlMarkupHelper.UnloadObject(lazy);
			Assert.Null(field);
			Assert.Equal(3, panel.Children.Count);
			Assert.IsType<Windows.UI.Xaml.Controls.Border>(panel.Children[1]);

			var again = Assert.IsType<TextBlock>(page.FindName("Lazy"));
			Assert.NotSame(lazy, again);
			Assert.Same(again, panel.Children[1]);
		});
	}

	[Fact]
	public void A_bound_x_Load_cycle_releases_the_entries_and_the_fields_of_the_unloaded_subtree()
	{
		Run(() =>
		{
			var page = new Xaml.DeferredPage();
			int baseline = page.EntryCount;

			for (int i = 0; i < 4; i++)
			{
				page.Vm.Show = true;
				Assert.True(page.PanelAssigned);
				Assert.True(page.InnerAssigned);
				page.FindName("Nested");
				Assert.True(page.NestedAssigned);
				Assert.True(page.EntryCount > baseline);

				page.Vm.Show = false;
				Assert.False(page.PanelAssigned);
				Assert.False(page.InnerAssigned);
				Assert.False(page.NestedAssigned);
				Assert.Equal(baseline, page.EntryCount);
			}
		});
	}

	[Fact]
	public void Realizing_applies_the_bindings_of_the_new_subtree_only()
	{
		Run(() =>
		{
			var page = new Xaml.DeferredPage();
			var always = Assert.IsType<TextBlock>(page.FindName("Always"));
			var once = Assert.IsType<TextBlock>(page.FindName("OnceOnly"));
			page.Vm.Caption = "two";
			Assert.Equal("two", always.Text);
			Assert.Equal("one", once.Text);

			page.Vm.Show = true;

			var inner = Assert.IsType<TextBlock>(page.FindName("Inner"));
			Assert.Equal("two", inner.Text);
			Assert.Equal("one", once.Text);
		});
	}

	[Fact]
	public void An_ElementName_binding_follows_the_element_realized_later()
	{
		Run(() =>
		{
			var page = new Xaml.DeferredPage();
			var mirror = Assert.IsType<TextBlock>(page.FindName("Mirror"));
			var innerMirror = Assert.IsType<TextBlock>(page.FindName("InnerMirror"));

			var lazy = Assert.IsType<TextBlock>(page.FindName("Lazy"));
			Assert.Equal("lazy", lazy.Text);
			Assert.Equal("lazy", mirror.Text);

			page.Vm.Show = true;
			Assert.Equal("one", innerMirror.Text);
		});
	}

	[Fact]
	public void UnloadObject_on_an_unrealized_placeholder_keeps_FindName_working()
	{
		Run(() =>
		{
			var page = new Xaml.DeferredPage();
			var stack = Assert.IsType<StackPanel>(page.Content);
			var placeholder = stack.Children[3];

			XamlMarkupHelper.UnloadObject(placeholder);

			Assert.Same(placeholder, stack.Children[3]);
			var lazy = Assert.IsType<TextBlock>(page.FindName("Lazy"));
			Assert.Same(lazy, stack.Children[3]);
		});
	}
}
