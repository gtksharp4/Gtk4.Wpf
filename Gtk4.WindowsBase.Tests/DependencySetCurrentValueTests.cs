using System.Windows;
using Xunit;

namespace Gtk4.WindowsBase.Tests;

/// <summary>SetCurrentValue keeps the base value source: it is not a local value and a base change discards it.</summary>
public class DependencySetCurrentValueTests
{
	class Node : DependencyObject
	{
		public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
			"Color", typeof(string), typeof(Node),
			new FrameworkPropertyMetadata("none", FrameworkPropertyMetadataOptions.Inherits));

		public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
			"Size", typeof(int), typeof(Node), new PropertyMetadata(1, null, (d, v) => System.Math.Min((int)v!, 10)));

		public int ColorChanges;

		public DependencyObject? Parent
		{
			get => InheritanceParent;
			set => InheritanceParent = value;
		}

		protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
		{
			base.OnPropertyChanged(e);
			if (e.Property == ColorProperty) ColorChanges++;
		}
	}

	[Fact]
	public void It_changes_the_value_but_not_the_local_value()
	{
		var node = new Node();
		node.SetCurrentValue(Node.ColorProperty, "current");

		Assert.Equal("current", node.GetValue(Node.ColorProperty));
		Assert.Same(DependencyProperty.UnsetValue, node.ReadLocalValue(Node.ColorProperty));
		Assert.Equal(0, node.LocalValueCount());
	}

	[Fact]
	public void It_replaces_the_value_over_a_local_value_and_keeps_the_local_value()
	{
		var node = new Node();
		node.SetValue(Node.ColorProperty, "local");
		node.SetCurrentValue(Node.ColorProperty, "current");

		Assert.Equal("current", node.GetValue(Node.ColorProperty));
		Assert.Equal("local", node.ReadLocalValue(Node.ColorProperty));
		node.SetValue(Node.ColorProperty, "next");
		Assert.Equal("next", node.GetValue(Node.ColorProperty));
	}

	[Fact]
	public void A_style_base_is_discarded_by_a_trigger_change()
	{
		var node = new Node();
		node.SetStyleValue(Node.ColorProperty, "style");
		node.SetCurrentValue(Node.ColorProperty, "current");
		Assert.Equal("current", node.GetValue(Node.ColorProperty));

		var trigger = new object();
		node.SetTriggerValue(Node.ColorProperty, trigger, "trigger");
		Assert.Equal("trigger", node.GetValue(Node.ColorProperty));

		node.ClearTriggerValue(Node.ColorProperty, trigger);
		Assert.Equal("style", node.GetValue(Node.ColorProperty));
	}

	[Fact]
	public void A_change_to_a_layer_below_the_base_keeps_the_current_value()
	{
		var node = new Node();
		node.SetValue(Node.ColorProperty, "local");
		node.SetCurrentValue(Node.ColorProperty, "current");

		node.SetStyleValue(Node.ColorProperty, "style");
		node.SetTriggerValue(Node.ColorProperty, new object(), "trigger");

		Assert.Equal("current", node.GetValue(Node.ColorProperty));
	}

	[Fact]
	public void A_style_change_discards_a_current_value_on_a_style_base()
	{
		var node = new Node();
		node.SetStyleValue(Node.ColorProperty, "style");
		node.SetCurrentValue(Node.ColorProperty, "current");

		node.SetStyleValue(Node.ColorProperty, "style2");

		Assert.Equal("style2", node.GetValue(Node.ColorProperty));
	}

	[Fact]
	public void An_inherited_base_change_discards_the_current_value_and_raises_the_change()
	{
		var parent = new Node();
		var child = new Node { Parent = parent };
		child.SetCurrentValue(Node.ColorProperty, "current");
		child.ColorChanges = 0;

		parent.SetValue(Node.ColorProperty, "red");

		Assert.Equal("red", child.GetValue(Node.ColorProperty));
		Assert.Equal(1, child.ColorChanges);
	}

	[Fact]
	public void Reparenting_discards_an_inherited_base_current_value()
	{
		var parent = new Node();
		parent.SetValue(Node.ColorProperty, "red");
		var child = new Node();
		child.SetCurrentValue(Node.ColorProperty, "current");

		child.Parent = parent;

		Assert.Equal("red", child.GetValue(Node.ColorProperty));
	}

	[Fact]
	public void ClearValue_removes_the_current_value()
	{
		var node = new Node();
		node.SetStyleValue(Node.ColorProperty, "style");
		node.SetCurrentValue(Node.ColorProperty, "current");

		node.ClearValue(Node.ColorProperty);

		Assert.Equal("style", node.GetValue(Node.ColorProperty));
	}

	[Fact]
	public void A_local_set_replaces_the_current_value()
	{
		var node = new Node();
		node.SetCurrentValue(Node.ColorProperty, "current");
		node.SetValue(Node.ColorProperty, "local");
		node.ClearValue(Node.ColorProperty);

		Assert.Equal("none", node.GetValue(Node.ColorProperty));
	}

	[Fact]
	public void The_current_value_is_coerced_and_validated()
	{
		var node = new Node();
		node.SetCurrentValue(Node.SizeProperty, 50);

		Assert.Equal(10, node.GetValue(Node.SizeProperty));
		Assert.Throws<System.ArgumentException>(() => node.SetCurrentValue(Node.SizeProperty, "text"));
	}
}

static class LocalCount
{
	internal static int LocalValueCount(this DependencyObject d)
	{
		int n = 0;
		var e = d.GetLocalValueEnumerator();
		while (e.MoveNext()) n++;
		return n;
	}
}
