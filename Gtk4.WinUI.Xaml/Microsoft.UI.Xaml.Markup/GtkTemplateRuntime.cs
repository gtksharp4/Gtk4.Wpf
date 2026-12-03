using System;
using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>
/// The entry points of generated template code. Not part of the WinUI API (hidden, and exempt from the conformance
/// test through <see cref="GtkGeneratedHookAttribute"/>). TEMPORARY (wave 2, items lane): the styling lane owns this
/// class and its attribute; on merge keep theirs and add the two members below.
/// </summary>
[GtkGeneratedHook]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class GtkTemplateRuntime
{
	/// <summary>A data template whose content is built by <paramref name="factory"/> for every item.</summary>
	public static DataTemplate CreateDataTemplate(Func<DependencyObject?, FrameworkElement> factory)
	{
		if (factory == null) throw new ArgumentNullException(nameof(factory));
		return new DataTemplate { Factory = factory };
	}

	/// <summary>An items panel template whose panel is built by <paramref name="factory"/>.</summary>
	public static ItemsPanelTemplate CreateItemsPanelTemplate(Func<DependencyObject?, FrameworkElement> factory)
	{
		if (factory == null) throw new ArgumentNullException(nameof(factory));
		return new ItemsPanelTemplate { Factory = factory };
	}
}

/// <summary>Marks a public member that exists for generated code only, so the conformance test skips it.</summary>
[AttributeUsage(AttributeTargets.All)]
sealed class GtkGeneratedHookAttribute : Attribute
{
}
