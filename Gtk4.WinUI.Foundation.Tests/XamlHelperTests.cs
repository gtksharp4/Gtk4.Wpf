using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

[TemplatePart(Name = "PART_Root", Type = typeof(object))]
[TemplatePart(Name = "PART_Button", Type = typeof(string))]
[TemplateVisualState(Name = "Normal", GroupName = "CommonStates")]
[StyleTypedProperty(Property = "ItemStyle", StyleTargetType = typeof(int))]
[Bindable]
class AttributedControl
{
}

/// <summary>The WinRT value helpers, the template attributes and the other framework-free XAML types.</summary>
public class XamlHelperTests
{
	[Fact]
	public void PointHelper_and_SizeHelper_construct_and_test_values()
	{
		Assert.Equal(new Point(1.5, 2), PointHelper.FromCoordinates(1.5f, 2f));
		Assert.Equal(new Size(3, 4), SizeHelper.FromDimensions(3f, 4f));
		Assert.True(SizeHelper.Empty.IsEmpty);
		Assert.True(SizeHelper.GetIsEmpty(SizeHelper.Empty));
		Assert.False(SizeHelper.GetIsEmpty(SizeHelper.FromDimensions(0f, 0f)));
	}

	[Fact]
	public void RectHelper_builds_rectangles_in_each_way()
	{
		var rect = RectHelper.FromCoordinatesAndDimensions(1f, 2f, 10f, 20f);
		Assert.Equal(new Rect(1, 2, 10, 20), rect);
		Assert.Equal(new Rect(1, 2, 10, 20), RectHelper.FromLocationAndSize(new Point(1, 2), new Size(10, 20)));
		Assert.Equal(new Rect(1, 2, 4, 6), RectHelper.FromPoints(new Point(5, 8), new Point(1, 2)));
		Assert.True(RectHelper.Empty.IsEmpty);
		Assert.True(RectHelper.GetIsEmpty(RectHelper.Empty));
		Assert.False(RectHelper.GetIsEmpty(rect));
	}

	[Fact]
	public void RectHelper_edges_are_floats_of_the_rectangle()
	{
		var rect = new Rect(1, 2, 10, 20);
		Assert.Equal(1f, RectHelper.GetLeft(rect));
		Assert.Equal(2f, RectHelper.GetTop(rect));
		Assert.Equal(11f, RectHelper.GetRight(rect));
		Assert.Equal(22f, RectHelper.GetBottom(rect));
	}

	[Fact]
	public void RectHelper_Contains_Intersect_and_Union_return_new_rectangles_and_leave_the_target_alone()
	{
		var target = new Rect(0, 0, 10, 10);
		Assert.True(RectHelper.Contains(target, new Point(10, 10)));
		Assert.False(RectHelper.Contains(target, new Point(10.5, 5)));
		Assert.False(RectHelper.Contains(RectHelper.Empty, new Point(0, 0)));

		Assert.Equal(new Rect(5, 5, 5, 5), RectHelper.Intersect(target, new Rect(5, 5, 20, 20)));
		Assert.True(RectHelper.Intersect(target, new Rect(50, 50, 1, 1)).IsEmpty);
		Assert.Equal(new Rect(0, 0, 25, 25), RectHelper.Union(target, new Rect(5, 5, 20, 20)));
		Assert.Equal(new Rect(0, 0, 30, 10), RectHelper.Union(target, new Point(30, 5)));
		Assert.Equal(new Rect(0, 0, 10, 10), target);
	}

	[Fact]
	public void The_template_attributes_carry_their_arguments_and_allow_several_per_class()
	{
		var parts = typeof(AttributedControl).GetCustomAttributes(typeof(TemplatePartAttribute), false)
			.Cast<TemplatePartAttribute>().OrderBy(p => p.Name).ToList();
		Assert.Equal(new[] { "PART_Button", "PART_Root" }, parts.Select(p => p.Name));
		Assert.Equal(typeof(string), parts[0].Type);
		var state = (TemplateVisualStateAttribute)typeof(AttributedControl)
			.GetCustomAttributes(typeof(TemplateVisualStateAttribute), false).Single();
		Assert.Equal("Normal", state.Name);
		Assert.Equal("CommonStates", state.GroupName);
		var typed = (StyleTypedPropertyAttribute)typeof(AttributedControl)
			.GetCustomAttributes(typeof(StyleTypedPropertyAttribute), false).Single();
		Assert.Equal("ItemStyle", typed.Property);
		Assert.Equal(typeof(int), typed.StyleTargetType);
		Assert.Single(typeof(AttributedControl).GetCustomAttributes(typeof(BindableAttribute), false));
		Assert.False(((AttributeUsageAttribute)typeof(BindableAttribute)
			.GetCustomAttributes(typeof(AttributeUsageAttribute), false).Single()).AllowMultiple);
	}

	[Fact]
	public void DataTemplateKey_equals_a_key_of_the_same_data_type()
	{
		var key = new DataTemplateKey(typeof(string));
		Assert.Equal(typeof(string), key.DataType);
		Assert.Equal(key, new DataTemplateKey(typeof(string)));
		Assert.NotEqual(key, new DataTemplateKey(typeof(int)));
		Assert.NotEqual<object>(key, typeof(string));
		var lookup = new Dictionary<object, string> { [key] = "template" };
		Assert.Equal("template", lookup[new DataTemplateKey { DataType = typeof(string) }]);
		Assert.Null(new DataTemplateKey().DataType);
	}

	[Fact]
	public void ItemIndexRange_reports_first_last_and_length()
	{
		var range = new ItemIndexRange(5, 3);
		Assert.Equal(5, range.FirstIndex);
		Assert.Equal(3u, range.Length);
		Assert.Equal(7, range.LastIndex);
		Assert.Equal(0, new ItemIndexRange(0, 1).LastIndex);
	}

	[Fact]
	public void LayoutCycleException_is_an_exception_with_the_three_constructors()
	{
		var inner = new InvalidOperationException("inner");
		Assert.IsAssignableFrom<Exception>(new LayoutCycleException());
		Assert.Equal("cycle", new LayoutCycleException("cycle").Message);
		Assert.Same(inner, new LayoutCycleException("cycle", inner).InnerException);
	}
}
