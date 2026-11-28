using System.Windows.Controls;

namespace System.Windows;

// WPF FrameworkElement.FindImplicitStyleResource / UpdateStyleProperty: a key-less <Style TargetType="T"> is
// filed under typeof(T) and applies to every T whose Style has no explicit value.
public abstract partial class FrameworkElement
{
	// The style this element currently holds because of the implicit lookup (null when Style is explicit or empty).
	Style? _implicitStyle;
	bool _settingImplicitStyle;
	bool _defaultStyleApplied;

	/// <summary>True when Style carries a local value that did not come from the implicit lookup.</summary>
	internal bool HasExplicitLocalStyle =>
		_implicitStyle == null && !ReferenceEquals(ReadLocalValue(StyleProperty), DependencyProperty.UnsetValue);

	/// <summary>Re-resolves the implicit style of this element: applies, replaces or removes it.</summary>
	internal void UpdateImplicitStyle()
	{
		if (_implicitStyle == null && Style != null) return;	// explicit, from any source
		var found = FindImplicitStyle();
		if (ReferenceEquals(found, _implicitStyle)) return;
		_settingImplicitStyle = true;
		try
		{
			_implicitStyle = found;
			if (found == null) ClearValue(StyleProperty);
			else Style = found;
		}
		finally
		{
			_settingImplicitStyle = false;
		}
	}

	// The template tree is not a lifecycle child, so the subtree pass reaches it through here.
	internal void UpdateImplicitStyleAndTemplate()
	{
		UpdateImplicitStyle();
		(TemplateRootInternal as FrameworkElement)?.RefreshImplicitStylesInSubtree();
	}

	internal void RefreshImplicitStylesInSubtree()
	{
		UpdateImplicitStyle();
		(TemplateRootInternal as FrameworkElement)?.RefreshImplicitStylesInSubtree();
		foreach (var child in LifecycleChildren)
			(child as FrameworkElement)?.RefreshImplicitStylesInSubtree();
	}

	// Called from OnStyleChanged: any change that is not ours makes the Style explicit.
	void NoteStyleChanged(Style? newValue)
	{
		if (_settingImplicitStyle) return;
		_implicitStyle = null;
		if (newValue == null) UpdateImplicitStyle();	// clearing the explicit Style falls back to the implicit one
	}

	// The theme default style stays beneath an implicit style: it is wiped with the old style's values.
	void ReapplyDefaultStyleBeneathImplicit()
	{
		if (!_settingImplicitStyle || !_defaultStyleApplied || OverridesDefaultStyle) return;
		Themes.ThemeManager.FindDefaultStyle(DefaultStyleKey ?? GetType())?.Apply(this);
	}

	Style? FindImplicitStyle()
	{
		var key = GetType();
		// WPF: an element of a template that is not a Control does not see the templated parent's tree.
		var stop = this is Control ? null : TemplatedParent;
		DependencyObject? current = this;
		for (int steps = 0; current != null && steps < 1000; steps++)
		{
			if (stop != null && ReferenceEquals(current, stop)) break;
			if (current is FrameworkElement fe && fe._resources != null && fe._resources.TryGetValue(key, out var v))
				return v as Style;
			current = (current as UIElement)?.LogicalParent ?? current.InheritanceParent
				?? (current as FrameworkElement)?.TemplatedParent;
		}
		if (Application.Current?.Resources.TryGetValue(key, out var av) == true) return av as Style;
		return null;
	}
}
