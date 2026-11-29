using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

public class EasingAndRelativeSourceTests : WpfGtkTestBase
{
	[Fact]
	public void EasingMode_has_the_WPF_order() => Assert.Equal(0, (int)EasingMode.EaseIn);

	[Fact]
	public void CircleEase_matches_the_WPF_formulas()
	{
		var ease = new CircleEase { EasingMode = EasingMode.EaseIn };
		Assert.Equal(1 - Math.Sqrt(0.75), ease.Ease(0.5), 12);
		static double In(double t) => 1 - Math.Sqrt(1 - t * t);
		foreach (double t in new[] { 0, 0.25, 0.5, 0.75, 1 })
		{
			Assert.Equal(In(t), new CircleEase { EasingMode = EasingMode.EaseIn }.Ease(t), 12);
			Assert.Equal(1 - In(1 - t), new CircleEase { EasingMode = EasingMode.EaseOut }.Ease(t), 12);
			double inOut = t < 0.5 ? In(t * 2) / 2 : (1 - In((1 - t) * 2)) / 2 + 0.5;
			Assert.Equal(inOut, new CircleEase { EasingMode = EasingMode.EaseInOut }.Ease(t), 12);
		}
		Assert.Equal(EasingMode.EaseOut, new CircleEase().EasingMode);
	}

	[Fact]
	public void A_DoubleAnimation_accepts_a_CircleEase() => Run(() =>
	{
		var animation = new DoubleAnimation(0, 10, TimeSpan.FromSeconds(1)) { EasingFunction = new CircleEase() };
		Assert.IsType<CircleEase>(animation.EasingFunction);
	});

	[Fact]
	public void The_RelativeSource_default_constructor_finds_ancestors() => Run(() =>
	{
		Assert.Equal(RelativeSourceMode.FindAncestor, new RelativeSource().Mode);
		Assert.Equal(RelativeSourceMode.Self, new RelativeSource(RelativeSourceMode.Self).Mode);
		var rs = new RelativeSource { AncestorType = typeof(ItemsControl) };
		Assert.Equal(RelativeSourceMode.FindAncestor, rs.Mode);
		rs.Mode = RelativeSourceMode.Self;
		Assert.Equal(RelativeSourceMode.Self, rs.Mode);
		Assert.Throws<InvalidOperationException>(() => RelativeSource.Self.Mode = RelativeSourceMode.FindAncestor);
	});

	[Fact]
	public void A_RelativeSource_AncestorType_binding_in_a_style_setter_binds_the_nearest_ItemsControl() => Run(() =>
	{
		var style = (Style)XamlReader.Parse("<Style " + XamlReaderTests.Ns + " TargetType=\"TextBlock\">"
			+ "<Setter Property=\"Tag\" Value=\"{Binding Name, RelativeSource={RelativeSource "
			+ "AncestorType={x:Type ItemsControl}}}\"/></Style>");
		var list = new ListBox { Name = "outer" };
		var text = new TextBlock { Style = style };
		var panel = new StackPanel();
		panel.Children.Add(text);
		list.Items.Add(panel);
		_ = list.Widget;
		Assert.Equal("outer", text.Tag);
	});

	[Fact]
	public void A_DynamicResource_on_a_brush_in_a_setter_resolves_when_applied() => Run(() =>
	{
		var style = (Style)XamlReader.Parse("<Style " + XamlReaderTests.Ns + " TargetType=\"TextBlock\">"
			+ "<Setter Property=\"Foreground\"><Setter.Value><SolidColorBrush Color=\"{DynamicResource K}\"/>"
			+ "</Setter.Value></Setter></Style>");
		var app = new Application();
		try
		{
			app.Resources["K"] = System.Windows.Media.Colors.Red;
			var text = new TextBlock { Style = style };
			var brush = Assert.IsType<System.Windows.Media.SolidColorBrush>(text.Foreground);
			Assert.Equal(System.Windows.Media.Colors.Red, brush.Color);
		}
		finally { Application.ResetCurrentForTests(); }
	});

	[Fact]
	public void An_unresolved_deferred_key_does_not_throw() => Run(() =>
	{
		var style = (Style)XamlReader.Parse("<Style " + XamlReaderTests.Ns + " TargetType=\"TextBlock\">"
			+ "<Setter Property=\"Foreground\"><Setter.Value><SolidColorBrush Color=\"{DynamicResource Nope}\"/>"
			+ "</Setter.Value></Setter></Style>");
		var text = new TextBlock { Style = style };
		Assert.IsType<System.Windows.Media.SolidColorBrush>(text.Foreground);
	});
}
