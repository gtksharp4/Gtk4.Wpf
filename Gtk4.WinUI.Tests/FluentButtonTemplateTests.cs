using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>The Fluent default templates of the button family: parts, visual states, colours per theme.</summary>
public class FluentButtonTemplateTests : GtkTestBase
{
	static Windows.UI.Color ColorOf(Brush brush) => ((SolidColorBrush)brush).Color;

	static string State(Control control, string group)
	{
		var groups = VisualStateManager.GetVisualStateGroups(control.TemplateRoot!);
		return groups.First(g => g.Name == group).CurrentState?.Name ?? "";
	}

	static T Part<T>(Control control, string name) where T : class =>
		(T)(object)((FrameworkElement)control.TemplateRoot!).FindName(name);

	static Windows.UI.Color Resource(string key, ElementTheme theme) =>
		ColorOf((Brush)FluentControlResources.Resolve(key, theme)!);

	static StackPanel Host(params UIElement[] children)
	{
		var host = new StackPanel();
		foreach (var child in children)
			host.Children.Add(child);
		return host;
	}

	[Fact]
	public void A_button_in_a_tree_gets_the_default_template_with_its_parts()
	{
		Run(() =>
		{
			var button = new Button { Content = "go" };
			Host(button);
			Assert.NotNull(button.Template);
			Assert.NotNull(button.TemplateRoot);
			var presenter = Part<ContentPresenter>(button, "ContentPresenter");
			var chrome = Part<Border>(button, "Chrome");
			Assert.NotNull(presenter);
			Assert.Equal("go", presenter.Content);
			Assert.Equal(new CornerRadius(4), chrome.CornerRadius);
			Assert.Equal(new Thickness(1), chrome.BorderThickness);
			Assert.Equal(new Thickness(11, 5, 11, 6), presenter.Padding);
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Light), ColorOf(chrome.Background));
		});
	}
}
