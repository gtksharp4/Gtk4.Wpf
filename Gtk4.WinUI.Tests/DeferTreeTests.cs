using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary><see cref="FrameworkElement.DeferTree"/>: a named element is replaced by a placeholder.</summary>
public class DeferTreeTests : GtkTestBase
{
	static StackPanel Panel(out Border target, out TextBlock inner)
	{
		inner = new TextBlock { Name = "Inner", Text = "inner" };
		target = new Border { Name = "Target", Child = inner };
		return new StackPanel
		{
			Children = { new TextBlock { Name = "First" }, target, new TextBlock { Name = "Last" } },
		};
	}

	[Fact]
	public void The_element_leaves_the_tree_and_a_collapsed_placeholder_keeps_its_slot()
	{
		Run(() =>
		{
			var panel = Panel(out var target, out _);
			FrameworkElement.DeferTree(target);
			Assert.Equal(3, panel.Children.Count);
			Assert.DoesNotContain(target, panel.Children);
			var placeholder = Assert.IsType<Border>(panel.Children[1]);
			Assert.Equal("Target", placeholder.Name);
			Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
			Assert.Null(target.Parent);
		});
	}

	[Fact]
	public void FindName_realizes_the_same_element_in_its_slot_and_UnloadObject_defers_it_again()
	{
		Run(() =>
		{
			var panel = Panel(out var target, out var inner);
			FrameworkElement.DeferTree(target);
			Assert.Same(target, panel.FindName("Target"));
			Assert.Same(target, panel.Children[1]);
			Assert.Same(inner, target.Child);
			Assert.Equal(3, panel.Children.Count);

			XamlMarkupHelper.UnloadObject(target);
			Assert.NotSame(target, panel.Children[1]);
			Assert.Equal(Visibility.Collapsed, panel.Children[1].Visibility);
			Assert.Same(target, panel.FindName("Target"));
		});
	}

	[Fact]
	public void A_second_call_and_an_element_that_cannot_be_found_again_are_left_alone()
	{
		Run(() =>
		{
			var panel = Panel(out var target, out var inner);
			FrameworkElement.DeferTree(target);
			var placeholder = panel.Children[1];
			FrameworkElement.DeferTree(placeholder);
			Assert.Same(placeholder, panel.Children[1]);

			var unnamed = new Border();
			var host = new StackPanel { Children = { unnamed } };
			FrameworkElement.DeferTree(unnamed);
			Assert.Same(unnamed, host.Children[0]);

			var outside = new Border { Name = "Outside" };
			FrameworkElement.DeferTree(outside);
			Assert.Null(outside.Parent);
			Assert.Equal(3, panel.Children.Count);
			Assert.Same(inner, target.Child);
		});
	}

	[Fact]
	public void Deferring_a_realized_element_again_reuses_its_placeholder()
	{
		Run(() =>
		{
			var panel = Panel(out var target, out _);
			FrameworkElement.DeferTree(target);
			var first = panel.Children[1];
			Assert.Same(target, panel.FindName("Target"));
			FrameworkElement.DeferTree(target);
			Assert.Same(first, panel.Children[1]);
			Assert.Equal(3, panel.Children.Count);
			Assert.Same(target, panel.FindName("Target"));
			Assert.Same(target, panel.Children[1]);
		});
	}

	[Fact]
	public void It_checks_its_argument()
	{
		Run(() =>
		{
			Assert.Throws<ArgumentNullException>(() => FrameworkElement.DeferTree(null!));
			Assert.Throws<ArgumentException>(() => FrameworkElement.DeferTree(new global::Microsoft.UI.Xaml.Media.SolidColorBrush()));
		});
	}

	[Fact]
	public void Image_GetAsCastingSource_has_no_receiver_to_offer()
	{
		Run(() => Assert.Null(new Image().GetAsCastingSource()));
	}
}
