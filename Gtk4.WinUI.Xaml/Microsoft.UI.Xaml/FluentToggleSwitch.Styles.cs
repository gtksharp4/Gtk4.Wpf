// The default style and control template of the ToggleSwitch, in the shape of the WinUI 2.7.0 generic.xaml
// (Microsoft.WindowsAppSDK.WinUI, MIT, Copyright (c) Microsoft Corporation): the part names (OuterBorder,
// SwitchKnobBounds, SwitchKnob, SwitchKnobOn, SwitchKnobOff, SwitchAreaGrid, the content presenters), the state groups
// and the resource keys are those of the real template; its state values are generated into FluentButtons.Data.cs.
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;

namespace Microsoft.UI.Xaml;

static partial class FluentButtonsStyles
{
	static Style ToggleSwitchStyle()
	{
		var template = GtkTemplateRuntime.CreateControlTemplate(typeof(ToggleSwitch), owner =>
		{
			var root = new Grid { Name = "LayoutRoot" };
			root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

			var header = new ContentPresenter
			{
				Name = "HeaderContentPresenter", Margin = new Thickness(0, 0, 0, 6), Visibility = Visibility.Collapsed,
			};
			Bind(header, ContentPresenter.ContentProperty, "Header");
			Bind(header, ContentPresenter.ContentTemplateProperty, "HeaderTemplate");
			ThemeBind(header, ContentPresenter.ForegroundProperty, "ToggleSwitchHeaderForeground");
			root.Children.Add(header);

			// The switch: a 40x20 track and the knob, in a row at least 40 high (the real control is 40 high).
			var area = new Grid { Name = "SwitchAreaGrid", MinHeight = 40 };
			Grid.SetRow(area, 1);
			var track = new Grid
			{
				Width = 40, Height = 20, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false,
			};
			track.Children.Add(new Rectangle
			{
				Name = "OuterBorder", Width = 40, Height = 20, RadiusX = 10, RadiusY = 10, StrokeThickness = 1,
			});
			track.Children.Add(new Rectangle
			{
				Name = "SwitchKnobBounds", Width = 40, Height = 20, RadiusX = 10, RadiusY = 10, StrokeThickness = 1,
				Opacity = 0,
			});
			var outer = (Rectangle)track.Children[0];
			var bounds = (Rectangle)track.Children[1];
			ThemeBind(outer, Shape.StrokeProperty, "ToggleSwitchStrokeOff");
			ThemeBind(outer, Shape.FillProperty, "ToggleSwitchFillOff");
			ThemeBind(bounds, Shape.StrokeProperty, "ToggleSwitchStrokeOn");
			ThemeBind(bounds, Shape.FillProperty, "ToggleSwitchFillOn");
			var knob = new Grid { Name = "SwitchKnob", Width = 20, Height = 20, HorizontalAlignment = HorizontalAlignment.Left };
			var knobOn = new Border
			{
				Name = "SwitchKnobOn", Width = 12, Height = 12, CornerRadius = new CornerRadius(7), Opacity = 0,
				HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
			};
			var knobOff = new Ellipse
			{
				Name = "SwitchKnobOff", Width = 12, Height = 12, HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
			};
			ThemeBind(knobOn, Border.BackgroundProperty, "ToggleSwitchKnobFillOn");
			ThemeBind(knobOff, Shape.FillProperty, "ToggleSwitchKnobFillOff");
			knob.Children.Add(knobOn);
			knob.Children.Add(knobOff);
			track.Children.Add(knob);
			area.Children.Add(track);

			foreach (var (name, path) in new[] { ("OffContentPresenter", "OffContent"), ("OnContentPresenter", "OnContent") })
			{
				var content = new ContentPresenter
				{
					Name = name, Opacity = 0, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center,
					HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(52, 0, 0, 0),
				};
				Bind(content, ContentPresenter.ContentProperty, path);
				Bind(content, ContentPresenter.ContentTemplateProperty, path + "Template");
				Bind(content, ContentPresenter.ForegroundProperty, "Foreground");
				area.Children.Add(content);
			}

			root.Children.Add(area);
			AddFocusVisuals(root, root);
			// The knob's TranslateTransform is a margin here; the lines that only repeat a storyboard target are dropped.
			AddGroups(root, FluentButtonsData.ToggleSwitchStates
				.Where(line => line.Split('|')[2] != ".")
				.Select(line => line.Replace("KnobTranslateTransform.X|20", "SwitchKnob.Margin|20,0,0,0"))
				.Concat(new[]
				{
					"CommonStates|Disabled|OuterBorder.Stroke|@ToggleSwitchStrokeOffDisabled",
					"CommonStates|Disabled|OuterBorder.Fill|@ToggleSwitchFillOffDisabled",
				}));
			return root;
		});
		return MakeStyle(typeof(ToggleSwitch),
			FluentButtonsData.ToggleSwitchSetters.Where(line => !line.StartsWith("MinWidth|")).ToArray(), template);
	}
}
