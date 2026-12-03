using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The keyed default control styles of the Windows App SDK 2.7.0 generic.xaml (DefaultButtonStyle,
/// DefaultTextBoxStyle, ...), so an application style can be BasedOn one. Here a control's look comes from its peer,
/// not from a template, so each is an empty style of its target type: basing on it keeps the default look, as in WinUI.
/// A key whose target type the layer does not implement is left out.
/// </summary>
static class FluentDefaultStyles
{
	[ThreadStatic]
	static Dictionary<string, Style>? _styles;

	// Key suffix (Default{Name}Style) to the namespace of its TargetType, as in generic.xaml.
	static readonly string[] Controls =
	{
		"AppBarButton", "AppBarSeparator", "AppBarToggleButton", "AutoSuggestBox", "BreadcrumbBarItem", "Button",
		"CalendarView", "CheckBox", "ColorPicker", "ComboBox", "CommandBarOverflowPresenter", "CommandBar",
		"ContentDialog", "DatePickerFlyoutPresenter", "DatePicker", "DropDownButton", "Expander", "FlipViewItem",
		"FlipView", "FlyoutPresenter", "GridViewItem", "HyperlinkButton", "ItemsView", "ListBoxItem", "ListBox",
		"ListViewItem", "MediaTransportControls", "MenuBar", "PasswordBox", "PersonPicture", "PivotHeaderItem",
		"PivotItem", "Pivot", "ProgressBar", "RadioButton", "RadioButtons", "RadioMenuFlyoutItem", "RefreshContainer",
		"RepeatButton", "RichEditBox", "ScrollBar", "ScrollView", "ScrollViewer", "SelectorBarItem", "SelectorBar",
		"Slider", "SplitView", "SwipeControl", "TabView", "TeachingTip", "TextBox", "TitleBar", "ToggleButton",
		"ToggleSwitch", "ToolTip", "TreeView", "TwoPaneView",
	};

	static readonly string[] Primitives = { "CommandBarFlyoutCommandBar" };

	/// <summary>The style named <paramref name="key"/>, built once per thread (a dependency object belongs to its thread).</summary>
	public static bool TryGet(string key, out Style style)
	{
		if (_styles == null)
		{
			var styles = new Dictionary<string, Style>(StringComparer.Ordinal);
			Fill(styles, Controls, "Microsoft.UI.Xaml.Controls.");
			Fill(styles, Primitives, "Microsoft.UI.Xaml.Controls.Primitives.");
			_styles = styles;
		}
		return _styles.TryGetValue(key, out style!);
	}

	public static void Populate(ResourceDictionary target)
	{
		TryGet("", out _);
		foreach (var pair in _styles!)
			target[pair.Key] = pair.Value;
	}

	static void Fill(Dictionary<string, Style> target, string[] names, string ns)
	{
		foreach (var name in names)
			if (typeof(FluentDefaultStyles).Assembly.GetType(ns + name) is { } type)
				target["Default" + name + "Style"] = new Style(type);
	}
}
