using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public class DependencyPropertyTests
{
	sealed class Probe : DependencyObject
	{
		public static DependencyProperty NumberProperty { get; } = DependencyProperty.Register(
			nameof(Number), typeof(int), typeof(Probe), new PropertyMetadata(7, OnNumberChanged));

		public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
			nameof(Text), typeof(string), typeof(Probe), new PropertyMetadata("start"));

		public static DependencyProperty ListProperty { get; } = DependencyProperty.Register(
			nameof(List), typeof(List<int>), typeof(Probe), PropertyMetadata.Create(() => new List<int>()));

		public static DependencyProperty ZeroProperty { get; } = DependencyProperty.Register(
			nameof(Zero), typeof(double), typeof(Probe), new PropertyMetadata(null!));

		public static DependencyProperty AttachedProperty { get; } = DependencyProperty.RegisterAttached(
			"Attached", typeof(string), typeof(Probe), new PropertyMetadata("none", OnAttachedChanged));

		public List<(object Old, object New)> Changes { get; } = new List<(object, object)>();

		public int Number
		{
			get => (int)GetValue(NumberProperty);
			set => SetValue(NumberProperty, value);
		}

		public string Text
		{
			get => (string)GetValue(TextProperty);
			set => SetValue(TextProperty, value);
		}

		public List<int> List => (List<int>)GetValue(ListProperty);

		public double Zero => (double)GetValue(ZeroProperty);

		static void OnNumberChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
			((Probe)d).Changes.Add((e.OldValue, e.NewValue));

		static void OnAttachedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
			((Probe)d).Changes.Add((e.OldValue, e.NewValue));
	}

	[Fact]
	public void The_default_value_is_returned_until_a_value_is_set()
	{
		var probe = new Probe();
		Assert.Equal(7, probe.Number);
		Assert.Equal("start", probe.Text);
		Assert.Same(DependencyProperty.UnsetValue, probe.ReadLocalValue(Probe.NumberProperty));
	}

	[Fact]
	public void A_null_default_on_a_value_type_property_is_the_type_default()
	{
		Assert.Equal(0.0, new Probe().Zero);
	}

	[Fact]
	public void CreateDefaultValueCallback_makes_one_value_per_instance_and_keeps_it()
	{
		var a = new Probe();
		var b = new Probe();
		Assert.Same(a.List, a.List);
		Assert.NotSame(a.List, b.List);
	}

	[Fact]
	public void A_local_value_wins_and_ReadLocalValue_returns_it()
	{
		var probe = new Probe { Number = 3 };
		Assert.Equal(3, probe.Number);
		Assert.Equal(3, probe.ReadLocalValue(Probe.NumberProperty));
	}

	[Fact]
	public void ClearValue_restores_the_default_and_reports_the_change()
	{
		var probe = new Probe { Number = 3 };
		probe.Changes.Clear();
		probe.ClearValue(Probe.NumberProperty);
		Assert.Equal(7, probe.Number);
		Assert.Same(DependencyProperty.UnsetValue, probe.ReadLocalValue(Probe.NumberProperty));
		Assert.Equal(new (object, object)[] { (3, 7) }, probe.Changes);
	}

	[Fact]
	public void Setting_UnsetValue_clears_the_local_value()
	{
		var probe = new Probe { Number = 3 };
		probe.SetValue(Probe.NumberProperty, DependencyProperty.UnsetValue);
		Assert.Equal(7, probe.Number);
	}

	[Fact]
	public void The_callback_fires_only_when_the_value_really_changes()
	{
		var probe = new Probe();
		probe.Number = 7;
		Assert.Empty(probe.Changes);
		probe.Number = 8;
		probe.Number = 8;
		Assert.Equal(new (object, object)[] { (7, 8) }, probe.Changes);
	}

	[Fact]
	public void Clearing_an_unset_property_does_not_fire_the_callback()
	{
		var probe = new Probe();
		probe.ClearValue(Probe.NumberProperty);
		Assert.Empty(probe.Changes);
	}

	[Fact]
	public void A_value_of_the_wrong_type_is_rejected()
	{
		var probe = new Probe();
		Assert.Throws<ArgumentException>(() => probe.SetValue(Probe.NumberProperty, "text"));
		Assert.Throws<ArgumentException>(() => probe.SetValue(Probe.NumberProperty, null!));
		Assert.Equal(7, probe.Number);
	}

	[Fact]
	public void Null_is_valid_for_a_reference_type_property()
	{
		var probe = new Probe { Text = null! };
		Assert.Null(probe.Text);
	}

	[Fact]
	public void RegisterPropertyChangedCallback_reports_changes_until_it_is_unregistered()
	{
		var probe = new Probe();
		var seen = new List<DependencyProperty>();
		long token = probe.RegisterPropertyChangedCallback(Probe.NumberProperty, (o, dp) => seen.Add(dp));
		probe.Number = 1;
		probe.Text = "other";
		probe.Number = 2;
		Assert.Equal(new[] { Probe.NumberProperty, Probe.NumberProperty }, seen);
		probe.UnregisterPropertyChangedCallback(Probe.NumberProperty, token);
		probe.Number = 3;
		Assert.Equal(2, seen.Count);
	}

	[Fact]
	public void Tokens_are_unique_per_registration()
	{
		var probe = new Probe();
		long a = probe.RegisterPropertyChangedCallback(Probe.NumberProperty, (o, dp) => { });
		long b = probe.RegisterPropertyChangedCallback(Probe.NumberProperty, (o, dp) => { });
		Assert.NotEqual(a, b);
	}

	[Fact]
	public void An_attached_property_works_on_any_object_and_fires_its_callback()
	{
		var probe = new Probe();
		probe.SetValue(Probe.AttachedProperty, "x");
		Assert.Equal("x", probe.GetValue(Probe.AttachedProperty));
		Assert.Equal(new (object, object)[] { ("none", "x") }, probe.Changes);
	}

	[Fact]
	public void Registering_a_name_twice_for_an_owner_gives_a_new_property_and_keeps_the_first_usable()
	{
		// The Xaml Controls Gallery registers "Substitutions" for ControlExample from two classes.
		var first = Probe.NumberProperty;
		var second = DependencyProperty.Register("Number", typeof(int), typeof(Probe), new PropertyMetadata(0));
		Assert.NotSame(first, second);
		Assert.Equal("Number", second.Name);
	}

	[Fact]
	public void GetMetadata_returns_the_registered_metadata()
	{
		Assert.Equal(7, Probe.NumberProperty.GetMetadata(typeof(Probe)).DefaultValue);
		Assert.NotNull(Probe.ListProperty.GetMetadata(typeof(Probe)).CreateDefaultValueCallback);
	}

	[Fact]
	public void GetAnimationBaseValue_is_the_current_value()
	{
		var probe = new Probe { Number = 4 };
		Assert.Equal(4, probe.GetAnimationBaseValue(Probe.NumberProperty));
	}

	[Fact]
	public void Null_arguments_are_rejected()
	{
		var probe = new Probe();
		Assert.Throws<ArgumentNullException>(() => probe.GetValue(null!));
		Assert.Throws<ArgumentNullException>(() => probe.SetValue(null!, 1));
		Assert.Throws<ArgumentNullException>(() => probe.ClearValue(null!));
	}
}
