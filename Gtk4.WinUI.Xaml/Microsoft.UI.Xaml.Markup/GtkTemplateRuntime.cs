using System;
using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>
/// The entry points of the generated styling code. Not part of the WinUI API (hidden, and exempt from the
/// conformance test through <see cref="GtkGeneratedHookAttribute"/>): the real projection has no factory on a template
/// and no setter for the name of a visual state, because XAML is loaded by the framework itself.
/// </summary>
[GtkGeneratedHook]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class GtkTemplateRuntime
{
	/// <summary>A control template whose content is built by <paramref name="factory"/> for each templated parent.</summary>
	public static ControlTemplate CreateControlTemplate(Type targetType, Func<DependencyObject?, FrameworkElement> factory)
	{
		if (factory == null) throw new ArgumentNullException(nameof(factory));
		return new ControlTemplate { TargetType = targetType, TreeFactory = factory };
	}

	/// <summary>Sets the x:Name of an object that has no writable Name (visual states and groups).</summary>
	public static void SetName(DependencyObject target, string name)
	{
		switch (target)
		{
			case FrameworkElement element: element.Name = name; break;
			case VisualState state: state.NameCore = name; break;
			case VisualStateGroup group: group.NameCore = name; break;
		}
	}
}

/// <summary>Marks a public member that exists for generated code only, so the conformance test skips it.</summary>
[AttributeUsage(AttributeTargets.All)]
sealed class GtkGeneratedHookAttribute : Attribute
{
}
