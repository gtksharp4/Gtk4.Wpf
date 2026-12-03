using System;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The base of every template. TEMPORARY (wave 2, items lane): the styling lane owns the real FrameworkTemplate, with
/// the same <see cref="Factory"/> and <see cref="Instantiate"/> contract (plus templated-parent stamping); on merge
/// keep theirs and delete this file.
/// </summary>
public class FrameworkTemplate : DependencyObject
{
	protected FrameworkTemplate()
	{
	}

	/// <summary>Builds the tree for the given templated parent (null for data templates and items panels).</summary>
	internal Func<DependencyObject?, FrameworkElement>? Factory { get; set; }

	/// <summary>Builds one instance of the template for <paramref name="templatedParent"/>; null when empty.</summary>
	internal FrameworkElement? Instantiate(DependencyObject? templatedParent) => Factory?.Invoke(templatedParent);
}
