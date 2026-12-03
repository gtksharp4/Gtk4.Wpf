using System;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The base of <c>ControlTemplate</c> (and, in the items lane, <c>DataTemplate</c>). A template is a factory that
/// builds a fresh element tree for every application: the generated code hands it a lambda that creates the tree,
/// and <see cref="Instantiate"/> then stamps the templated parent on every element, so each instance has its own
/// names, its own template bindings and its own state. Real WinUI exposes no factory; this one is internal and is
/// reached from generated code through <c>GtkTemplateRuntime</c>.
/// </summary>
public class FrameworkTemplate : DependencyObject
{
	protected FrameworkTemplate()
	{
	}

	/// <summary>Builds the tree for the given templated parent (the control, or the data item holder).</summary>
	internal Func<DependencyObject?, FrameworkElement>? TreeFactory { get; set; }

	/// <summary>
	/// Builds one fresh tree per call without a templated parent (data templates, items panels); Instantiate falls
	/// back to it, for a FrameworkElement result, when no <see cref="TreeFactory"/> is set.
	/// </summary>
	internal Func<DependencyObject?>? Factory { get; set; }

	/// <summary>Builds one instance of the template for <paramref name="templatedParent"/>; null when empty.</summary>
	internal FrameworkElement? Instantiate(DependencyObject? templatedParent)
	{
		var root = TreeFactory != null ? TreeFactory(templatedParent) : Factory?.Invoke() as FrameworkElement;
		if (root == null)
			return null;
		Stamp(root, templatedParent);
		root.RefreshBindings();
		return root;
	}

	// The elements of the tree (not the ones a presenter shows from outside: they are not there yet) know their owner.
	static void Stamp(FrameworkElement element, DependencyObject? templatedParent)
	{
		element.TemplatedParentCore = templatedParent;
		foreach (var child in element.LogicalChildren)
			if (child is FrameworkElement fe)
				Stamp(fe, templatedParent);
	}
}
