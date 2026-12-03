using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;

namespace Microsoft.UI.Xaml;

/// <summary>
/// <see cref="Style"/>: an element takes the setters of its local Style, else of the implicit style (a style with
/// the element's exact type as its key) found in the resources of its ancestors and then of the application. The
/// setters live in the style layer of the property store, below local values.
/// </summary>
public partial class FrameworkElement
{
	Style? _appliedStyle;
	Style? _appliedDefault;
	Dictionary<DependencyProperty, Setter>? _appliedSetters;

	public static DependencyProperty StyleProperty { get; } = DependencyProperty.Register(
		nameof(Style), typeof(Style), typeof(FrameworkElement), new PropertyMetadata(null!));

	public Style Style
	{
		get => (Style)GetValue(StyleProperty);
		set => SetValue(StyleProperty, value);
	}

	/// <summary>The template instance that created this element, when it is part of one.</summary>
	internal DependencyObject? TemplatedParentCore { get; set; }

	/// <summary>Called once the control's template tree is in place; templated controls look up their parts here.</summary>
	protected virtual void OnApplyTemplate()
	{
	}

	protected virtual bool GoToElementStateCore(string stateName, bool useTransitions) => false;

	internal bool GoToElementState(string stateName, bool useTransitions) => GoToElementStateCore(stateName, useTransitions);

	internal void CallOnApplyTemplate() => OnApplyTemplate();

	/// <summary>Re-resolves the style of this element and of everything below it (the tree around it changed).</summary>
	internal void RefreshStylesInSubtree()
	{
		RefreshStyle();
		foreach (var child in LogicalChildren)
			if (child is FrameworkElement fe)
				fe.RefreshStylesInSubtree();
	}

	/// <summary>
	/// Set on an element a control builds in code where WinUI's template has a different element type: an implicit
	/// style for this element's type would reach a part that has no such element in WinUI. The default style still applies.
	/// </summary>
	internal bool IgnoresImplicitStyle { get; set; }

	internal void RefreshStyle() =>
		ApplyStyle(
			HasLocalValue(StyleProperty) ? (Style?)GetValue(StyleProperty) : FindImplicitStyle(),
			GenericStyles.FindFor(this));

	Style? FindImplicitStyle()
	{
		if (IgnoresImplicitStyle)
			return null;
		var type = GetType();
		var keys = new List<object> { type };
		if (this is Control control && control.DefaultStyleKeyCore is { } defaultKey && !Equals(defaultKey, type))
			keys.Add(defaultKey);
		foreach (var key in keys)
		{
			for (var node = this; node != null; node = node.ParentCore as FrameworkElement)
				if (node.ResourcesIfCreated is { } resources && resources.TryGetValue(key, out var found) && found is Style style)
					return style;
			var app = Application.Current;
			if (app != null && app.Resources.TryGetValue(key, out var inApp) && inApp is Style appStyle)
				return appStyle;
		}
		return null;
	}

	// The default (generic) style sits under the user's style: its setters stay for the properties the user's lacks.
	void ApplyStyle(Style? style, Style? defaultStyle = null)
	{
		if (ReferenceEquals(style, _appliedStyle) && ReferenceEquals(defaultStyle, _appliedDefault))
			return;
		_appliedStyle = style;
		_appliedDefault = defaultStyle;
		style?.Seal();
		var next = defaultStyle?.Flatten() ?? new Dictionary<DependencyProperty, Setter>();
		if (style != null)
			foreach (var pair in style.Flatten())
				next[pair.Key] = pair.Value;
		if (_appliedSetters != null)
			foreach (var dp in _appliedSetters.Keys)
				if (!next.ContainsKey(dp))
				{
					BindingOperations.ClearStyleBinding(this, dp);
					ClearStyleValue(dp);
				}
		_appliedSetters = next;
		foreach (var pair in next)
		{
			object value = pair.Value.Value;
			if (value is ThemeRef themed)
				value = themed.Resolve(this)!;
			BindingOperations.ClearStyleBinding(this, pair.Key);
			if (value is Binding binding)
				BindingOperations.SetStyleBinding(this, pair.Key, binding);
			else
				SetStyleValue(pair.Key, BindingPath.Coerce(pair.Key.PropertyType, value));
		}
	}
}
