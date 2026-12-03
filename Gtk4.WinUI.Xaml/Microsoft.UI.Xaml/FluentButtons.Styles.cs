// The default styles and control templates of the button family, in the shape of the WinUI 2.7.0 generic.xaml
// (Microsoft.WindowsAppSDK.WinUI, MIT, Copyright (c) Microsoft Corporation): the part names, the visual state group
// and state names and the resource keys are those of the real templates, whose setters and state values are
// generated into FluentButtons.Data.cs. The element trees are written in code: the layer's markup compiler turns a
// consumer's XAML into code against this assembly and cannot compile this assembly's own XAML.
using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Microsoft.UI.Xaml;

[GenericStyleProvider]
static class FluentButtonsStyles
{
	public static void Register()
	{
		GenericStyles.Register(typeof(Button), () => ChromeStyle(
			typeof(Button), FluentButtonsData.ButtonSetters, FluentButtonsData.ButtonStates));
		GenericStyles.Register(typeof(RepeatButton), () => ChromeStyle(
			typeof(RepeatButton), FluentButtonsData.RepeatButtonSetters, FluentButtonsData.RepeatButtonStates));
		GenericStyles.Register(typeof(HyperlinkButton), () => ChromeStyle(
			typeof(HyperlinkButton), FluentButtonsData.HyperlinkButtonSetters, FluentButtonsData.HyperlinkButtonStates));
		GenericStyles.Register(typeof(ToggleButton), () => ChromeStyle(
			typeof(ToggleButton), FluentButtonsData.ToggleButtonSetters, FluentButtonsData.ToggleButtonStates));
		// A Button subclass that builds its own look keeps it until it has a template of its own.
		GenericStyles.Register(typeof(AppBarButton), () => new Style(typeof(AppBarButton)));
		GenericStyles.Register(typeof(CheckBox), CheckBoxStyle);
		GenericStyles.Register(typeof(RadioButton), RadioButtonStyle);
	}

	// ---- the building kit ----

	static Binding TemplateBinding(string path) => new Binding
	{
		Path = new PropertyPath(path),
		RelativeSource = new RelativeSource { Mode = RelativeSourceMode.TemplatedParent },
		Mode = BindingMode.OneWay,
	};

	static T Bind<T>(T element, DependencyProperty dp, string path) where T : FrameworkElement
	{
		BindingOperations.SetBinding(element, dp, TemplateBinding(path));
		return element;
	}

	/// <summary>Sets <paramref name="dp"/> to the theme resource <paramref name="key"/> and keeps it in step with the theme.</summary>
	static T ThemeBind<T>(T element, DependencyProperty dp, string key) where T : FrameworkElement
	{
		void Apply(FrameworkElement e) => e.SetValue(dp, FluentControlResources.Resolve(key, e)!);
		Apply(element);
		element.ActualThemeChanged += (s, _) => Apply(s);
		return element;
	}

	static Style MakeStyle(Type target, string[] setters, ControlTemplate template)
	{
		var style = new Style(target);
		foreach (var line in setters)
		{
			int bar = line.IndexOf('|');
			var dp = GenericStyles.FindProperty(target, line.Substring(0, bar));
			if (dp == null)
				continue;
			string raw = line.Substring(bar + 1);
			style.Setters.Add(new Setter(dp, raw.StartsWith("@") ? new ThemeRef(raw.Substring(1)) : (object)raw));
		}
		style.Setters.Add(new Setter(Control.TemplateProperty, template));
		return style;
	}

	static void AddGroup(FrameworkElement root, VisualStateGroup group) =>
		VisualStateManager.GetVisualStateGroups(root).Add(group);

	/// <summary>
	/// The visual state groups of generated "Group|State|Target.Property|Value" lines. <paramref name="expand"/> turns a
	/// target property into the property or properties it stands for (null: itself).
	/// </summary>
	static void AddGroups(FrameworkElement root, IEnumerable<string> lines,
		Func<string, string, string, IEnumerable<(string Target, string Property)>>? expand = null)
	{
		var groups = new Dictionary<string, VisualStateGroup>();
		var states = new Dictionary<string, VisualState>();
		foreach (var line in lines)
		{
			var part = line.Split('|');
			if (!groups.TryGetValue(part[0], out var group))
			{
				group = new VisualStateGroup();
				GtkTemplateRuntime.SetName(group, part[0]);
				groups[part[0]] = group;
				AddGroup(root, group);
			}
			string stateKey = part[0] + "|" + part[1];
			if (!states.TryGetValue(stateKey, out var state))
			{
				state = new VisualState();
				GtkTemplateRuntime.SetName(state, part[1]);
				states[stateKey] = state;
				group.States.Add(state);
			}
			if (part[2].Length == 0)
				continue;
			int dot = part[2].IndexOf('.');
			string target = part[2].Substring(0, dot), property = part[2].Substring(dot + 1);
			object value = part[3].StartsWith("@") ? new ThemeRef(part[3].Substring(1)) : (object)part[3];
			foreach (var (t, p) in expand?.Invoke(part[1], target, property) ?? new[] { (target, property) })
				state.Setters.Add(new Setter
				{
					Target = new TargetPropertyPath { Path = new PropertyPath(t + "." + p) },
					Value = value,
				});
		}
	}

	/// <summary>The FocusStates group of the templates: the 2 px Fluent focus visual shows on keyboard focus.</summary>
	static void AddFocusStates(FrameworkElement root)
	{
		var group = new VisualStateGroup();
		GtkTemplateRuntime.SetName(group, "FocusStates");
		var focused = new VisualState();
		GtkTemplateRuntime.SetName(focused, "Focused");
		foreach (var name in new[] { "FocusVisualPrimary", "FocusVisualSecondary" })
			focused.Setters.Add(new Setter
			{
				Target = new TargetPropertyPath { Path = new PropertyPath(name + ".Visibility") },
				Value = Visibility.Visible,
			});
		group.States.Add(focused);
		foreach (var name in new[] { "Unfocused", "PointerFocused" })
		{
			var state = new VisualState();
			GtkTemplateRuntime.SetName(state, name);
			group.States.Add(state);
		}
		AddGroup(root, group);
	}

	/// <summary>The two focus rectangles (outer 2 px, inner 1 px) laid over the chrome of a templated control.</summary>
	static void AddFocusVisuals(Grid root, FrameworkElement host, int columnSpan = 1)
	{
		var primary = new Border
		{
			Name = "FocusVisualPrimary", BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(4),
			IsHitTestVisible = false, Visibility = Visibility.Collapsed,
		};
		var secondary = new Border
		{
			Name = "FocusVisualSecondary", BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2),
			Margin = new Thickness(2), IsHitTestVisible = false, Visibility = Visibility.Collapsed,
		};
		ThemeBind(primary, Border.BorderBrushProperty, "FocusStrokeColorOuterBrush");
		ThemeBind(secondary, Border.BorderBrushProperty, "FocusStrokeColorInnerBrush");
		Bind(primary, Border.CornerRadiusProperty, "CornerRadius");
		foreach (var border in new[] { primary, secondary })
		{
			if (columnSpan > 1)
				Grid.SetColumnSpan(border, columnSpan);
			root.Children.Add(border);
		}
		AddFocusStates(host);
	}

	/// <summary>The border a template root uses where the real one is a Grid with a border (this Grid has none).</summary>
	static Border Frame(Grid content)
	{
		var frame = new Border { Name = "RootGrid", Child = content };
		Bind(frame, Border.BackgroundProperty, "Background");
		Bind(frame, Border.BorderBrushProperty, "BorderBrush");
		Bind(frame, Border.BorderThicknessProperty, "BorderThickness");
		Bind(frame, Border.CornerRadiusProperty, "CornerRadius");
		return frame;
	}

	static ContentPresenter ContentPresenterOf(bool chrome)
	{
		var presenter = new ContentPresenter { Name = "ContentPresenter" };
		Bind(presenter, ContentPresenter.ContentProperty, "Content");
		Bind(presenter, ContentPresenter.ContentTemplateProperty, "ContentTemplate");
		Bind(presenter, ContentPresenter.ForegroundProperty, "Foreground");
		Bind(presenter, ContentPresenter.HorizontalContentAlignmentProperty, "HorizontalContentAlignment");
		Bind(presenter, ContentPresenter.VerticalContentAlignmentProperty, "VerticalContentAlignment");
		if (chrome)
		{
			Bind(presenter, ContentPresenter.BackgroundProperty, "Background");
			Bind(presenter, ContentPresenter.BorderBrushProperty, "BorderBrush");
			Bind(presenter, ContentPresenter.BorderThicknessProperty, "BorderThickness");
			Bind(presenter, ContentPresenter.CornerRadiusProperty, "CornerRadius");
			Bind(presenter, ContentPresenter.PaddingProperty, "Padding");
		}
		return presenter;
	}

	// ---- Button, RepeatButton, HyperlinkButton, ToggleButton: a ContentPresenter that is the chrome ----

	static Style ChromeStyle(Type target, string[] setters, string[] states)
	{
		var template = GtkTemplateRuntime.CreateControlTemplate(target, owner =>
		{
			var root = new Grid { Name = "LayoutRoot" };
			// The border, background and padding of the real ContentPresenter sit on a Border around it: this layer's
			// ContentPresenter cannot round its corners. The state values for those properties are redirected.
			var label = ContentPresenterOf(chrome: false);
			Bind(label, ContentPresenter.PaddingProperty, "Padding");
			var chrome = new Border { Name = "Chrome", Child = label };
			Bind(chrome, Border.BackgroundProperty, "Background");
			Bind(chrome, Border.BorderBrushProperty, "BorderBrush");
			Bind(chrome, Border.BorderThicknessProperty, "BorderThickness");
			Bind(chrome, Border.CornerRadiusProperty, "CornerRadius");
			root.Children.Add(chrome);
			AddFocusVisuals(root, root);
			AddGroups(root, states, (state, target, property) =>
				target == "ContentPresenter" && property != "Foreground"
					? new[] { ("Chrome", property) }
					: new[] { (target, property) });
			return root;
		});
		return MakeStyle(target, setters, template);
	}

	// ---- CheckBox ----

	static readonly string[] CheckStateNames =
	{
		"UncheckedNormal", "UncheckedPointerOver", "UncheckedPressed", "UncheckedDisabled",
		"CheckedNormal", "CheckedPointerOver", "CheckedPressed", "CheckedDisabled",
		"IndeterminateNormal", "IndeterminatePointerOver", "IndeterminatePressed", "IndeterminateDisabled",
	};

	static Style CheckBoxStyle()
	{
		var template = GtkTemplateRuntime.CreateControlTemplate(typeof(CheckBox), owner =>
		{
			var root = new Grid { Name = "ContentGrid" };
			var frame = Frame(root);
			root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			root.ColumnDefinitions.Add(new ColumnDefinition());

			var box = new Grid { VerticalAlignment = VerticalAlignment.Center, Width = 20, Height = 20 };
			var rectangle = new Rectangle
			{
				Name = "NormalRectangle", Width = 20, Height = 20, RadiusX = 4, RadiusY = 4, StrokeThickness = 1,
			};
			ThemeBind(rectangle, Shape.FillProperty, "CheckBoxCheckBackgroundFillUnchecked");
			ThemeBind(rectangle, Shape.StrokeProperty, "CheckBoxCheckBackgroundStrokeUnchecked");
			// The glyph is drawn: the Segoe Fluent Icons font of the real glyph is not on every platform.
			var check = new Polyline
			{
				Name = "CheckGlyph", StrokeThickness = 1.6, Opacity = 0, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
			};
			check.Points.Add(new global::Windows.Foundation.Point(5.5, 10.5));
			check.Points.Add(new global::Windows.Foundation.Point(8.5, 13.5));
			check.Points.Add(new global::Windows.Foundation.Point(14.5, 6.5));
			var dash = new Polyline
			{
				Name = "IndeterminateGlyph", StrokeThickness = 2, Opacity = 0, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
			};
			dash.Points.Add(new global::Windows.Foundation.Point(5.5, 10));
			dash.Points.Add(new global::Windows.Foundation.Point(14.5, 10));
			ThemeBind(check, Shape.StrokeProperty, "CheckBoxCheckGlyphForegroundUnchecked");
			ThemeBind(dash, Shape.StrokeProperty, "CheckBoxCheckGlyphForegroundUnchecked");
			box.Children.Add(rectangle);
			box.Children.Add(check);
			box.Children.Add(dash);
			root.Children.Add(box);

			var presenter = ContentPresenterOf(chrome: false);
			Grid.SetColumn(presenter, 1);
			Bind(presenter, ContentPresenter.MarginProperty, "Padding");
			Bind(presenter, ContentPresenter.HorizontalAlignmentProperty, "HorizontalContentAlignment");
			Bind(presenter, ContentPresenter.VerticalAlignmentProperty, "VerticalContentAlignment");
			root.Children.Add(presenter);
			AddFocusVisuals(root, frame, 2);

			var lines = new List<string>(FluentButtonsData.CheckBoxStates);
			// What the AnimatedIcon state of the real template shows: nothing, the check or the dash.
			foreach (var name in CheckStateNames)
			{
				bool on = name.StartsWith("Checked"), indeterminate = name.StartsWith("Indeterminate");
				lines.Add("CombinedStates|" + name + "|CheckGlyph.Opacity|" + (on ? "1" : "0"));
				lines.Add("CombinedStates|" + name + "|IndeterminateGlyph.Opacity|" + (indeterminate ? "1" : "0"));
			}
			AddGroups(frame, lines, (state, target, property) =>
				target == "CheckGlyph" && property == "Foreground"
					? new[] { ("CheckGlyph", "Stroke"), ("IndeterminateGlyph", "Stroke") }
					: new[] { (target, property) });
			return frame;
		});
		return MakeStyle(typeof(CheckBox), FluentButtonsData.CheckBoxSetters, template);
	}

	// ---- RadioButton ----

	static Style RadioButtonStyle()
	{
		var template = GtkTemplateRuntime.CreateControlTemplate(typeof(RadioButton), owner =>
		{
			var root = new Grid { Name = "ContentGrid" };
			var frame = Frame(root);
			root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
			root.ColumnDefinitions.Add(new ColumnDefinition());

			var host = new Grid { VerticalAlignment = VerticalAlignment.Top, Height = 32 };
			var outer = new Ellipse { Name = "OuterEllipse", Width = 20, Height = 20, StrokeThickness = 1 };
			ThemeBind(outer, Shape.StrokeProperty, "RadioButtonOuterEllipseStroke");
			ThemeBind(outer, Shape.FillProperty, "RadioButtonOuterEllipseFill");
			var checkedOuter = new Ellipse { Name = "CheckOuterEllipse", Width = 20, Height = 20, StrokeThickness = 1, Opacity = 0 };
			ThemeBind(checkedOuter, Shape.StrokeProperty, "RadioButtonOuterEllipseCheckedStroke");
			ThemeBind(checkedOuter, Shape.FillProperty, "RadioButtonOuterEllipseCheckedFill");
			var glyph = new Ellipse { Name = "CheckGlyph", Width = 12, Height = 12, Opacity = 0 };
			ThemeBind(glyph, Shape.FillProperty, "RadioButtonCheckGlyphFill");
			ThemeBind(glyph, Shape.StrokeProperty, "RadioButtonCheckGlyphStroke");
			var pressedGlyph = new Border
			{
				Name = "PressedCheckGlyph", Width = 4, Height = 4, CornerRadius = new CornerRadius(6), Opacity = 0,
			};
			ThemeBind(pressedGlyph, Border.BackgroundProperty, "RadioButtonCheckGlyphFill");
			ThemeBind(pressedGlyph, Border.BorderBrushProperty, "RadioButtonCheckGlyphStroke");
			host.Children.Add(outer);
			host.Children.Add(checkedOuter);
			host.Children.Add(glyph);
			host.Children.Add(pressedGlyph);
			root.Children.Add(host);

			var presenter = ContentPresenterOf(chrome: false);
			Grid.SetColumn(presenter, 1);
			Bind(presenter, ContentPresenter.MarginProperty, "Padding");
			Bind(presenter, ContentPresenter.HorizontalAlignmentProperty, "HorizontalContentAlignment");
			Bind(presenter, ContentPresenter.VerticalAlignmentProperty, "VerticalContentAlignment");
			root.Children.Add(presenter);
			AddFocusVisuals(root, frame, 2);
			AddGroups(frame, FluentButtonsData.RadioButtonStates);
			return frame;
		});
		return MakeStyle(typeof(RadioButton), FluentButtonsData.RadioButtonSetters, template);
	}
}
