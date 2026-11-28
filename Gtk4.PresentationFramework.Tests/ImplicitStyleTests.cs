using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>WPF FindImplicitStyleResource: a key-less Style registered under typeof(T) applies to every T.</summary>
public class ImplicitStyleTests : WpfGtkTestBase, System.IDisposable
{
	public void Dispose() => Application.ResetCurrentForTests();

	sealed class Chip : Control
	{
	}

	static Style TagStyle(System.Type type, string tag)
	{
		var s = new Style(type);
		s.Setters.Add(new Setter(FrameworkElement.TagProperty, tag));
		return s;
	}

	[Fact]
	public void A_Window_level_style_applies_to_a_Button_added_before_and_after_the_Window_is_shown() => Run(() =>
	{
		var w = new Window { Width = 300, Height = 200 };
		w.Resources[typeof(Button)] = TagStyle(typeof(Button), "implicit");
		var before = new Button();
		var panel = new StackPanel();
		panel.Children.Add(before);
		w.Content = panel;
		w.Show();
		var after = new Button();
		panel.Children.Add(after);
		try
		{
			Assert.Equal("implicit", before.Tag);
			Assert.Equal("implicit", after.Tag);
		}
		finally { w.Close(); }
	});

	[Fact]
	public void A_style_added_to_the_resources_after_the_element_joined_applies() => Run(() =>
	{
		var panel = new StackPanel();
		var b = new Button();
		panel.Children.Add(b);
		Assert.Null(b.Tag);
		panel.Resources[typeof(Button)] = TagStyle(typeof(Button), "late");
		Assert.Equal("late", b.Tag);
	});

	[Fact]
	public void An_explicit_Style_beats_the_implicit_one_and_clearing_it_falls_back()
		=> Run(() =>
	{
		var panel = new StackPanel();
		panel.Resources[typeof(Button)] = TagStyle(typeof(Button), "implicit");
		var b = new Button { Style = TagStyle(typeof(Button), "explicit") };
		panel.Children.Add(b);
		Assert.Equal("explicit", b.Tag);

		b.ClearValue(FrameworkElement.StyleProperty);
		Assert.Equal("implicit", b.Tag);
	});

	[Fact]
	public void An_implicit_style_beats_the_theme_default_style_and_OverridesDefaultStyle_does_not_block_it()
		=> Run(() =>
	{
		var panel = new StackPanel();
		var s = new Style(typeof(Button));
		s.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(37)));
		panel.Resources[typeof(Button)] = s;
		var plain = new Button();
		var overriding = new Button { OverridesDefaultStyle = true };
		panel.Children.Add(plain);
		panel.Children.Add(overriding);
		Assert.Equal(new Thickness(37), plain.Padding);
		Assert.Equal(new Thickness(37), overriding.Padding);
	});

	[Fact]
	public void Moving_an_element_removes_the_old_subtrees_style_and_applies_the_new_ones() => Run(() =>
	{
		var a = new StackPanel();
		var b = new StackPanel();
		var none = new StackPanel();
		a.Resources[typeof(Button)] = TagStyle(typeof(Button), "a");
		b.Resources[typeof(Button)] = TagStyle(typeof(Button), "b");
		var btn = new Button();
		a.Children.Add(btn);
		Assert.Equal("a", btn.Tag);

		a.Children.Remove(btn);
		Assert.Null(btn.Tag);

		a.Children.Add(btn);
		a.Children.Remove(btn);
		none.Children.Add(btn);
		Assert.Null(btn.Tag);

		none.Children.Remove(btn);
		b.Children.Add(btn);
		Assert.Equal("b", btn.Tag);
		b.Children.Remove(btn);
		a.Children.Add(btn);
		Assert.Equal("a", btn.Tag);
	});

	static ControlTemplate ChipTemplate() => new ControlTemplate
	{
		Factory = () => new Border { Child = new TextBlock { Name = "Part", Text = "x" } },
	};

	[Fact]
	public void A_custom_Control_gets_its_template_from_a_key_less_style_in_Application_Resources() => Run(() =>
	{
		var app = new Application();
		var style = new Style(typeof(Chip));
		style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate
		{
			Factory = () => new Border { Height = 24, Width = 50, Child = new TextBlock { Text = "part" } },
		}));
		app.Resources[typeof(Chip)] = style;
		var chip = new Chip();
		var w = new Window { Content = chip, Width = 300, Height = 200 };
		w.Show();
		try
		{
			Assert.NotNull(chip.Template);
			Assert.True(GtkPump.Until(() => chip.ActualHeight > 0));
		}
		finally { w.Close(); }
	});

	[Fact]
	public void A_non_Control_template_element_skips_the_Window_style_but_sees_the_Application_one() => Run(() =>
	{
		var app = new Application();
		app.Resources[typeof(TextBlock)] = TagStyle(typeof(TextBlock), "app");
		var w = new Window { Width = 300, Height = 200 };
		w.Resources[typeof(TextBlock)] = TagStyle(typeof(TextBlock), "window");
		w.Resources[typeof(Chip)] = TagStyle(typeof(Chip), "window-chip");
		TextBlock? tb = null;
		Chip? inner = null;
		var chip = new Chip
		{
			Template = new ControlTemplate
			{
				Factory = () =>
				{
					tb = new TextBlock { Text = "t" };
					inner = new Chip();
					return new StackPanel { Children = { tb, inner } };
				},
			},
		};
		w.Content = chip;
		w.Show();
		try
		{
			Assert.Equal("app", tb!.Tag);
			Assert.Equal("window-chip", inner!.Tag);
		}
		finally { w.Close(); }
	});
}
