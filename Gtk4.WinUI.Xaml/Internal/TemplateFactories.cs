using System;

namespace Microsoft.UI.Xaml.Internal;

/// <summary>
/// The hook between compiled markup and templates. Generated code lives in the user's assembly, which cannot see
/// internals, and the real public surface has no way to attach a factory, so the generated helper reaches
/// <see cref="Set"/> by reflection: <c>typeof(FrameworkTemplate).Assembly.GetType("Microsoft.UI.Xaml.Internal.TemplateFactories")</c>,
/// method <c>Set(FrameworkTemplate, Func&lt;DependencyObject&gt;)</c>. The factory contract (kept small on purpose, so the
/// styling lane can rebase it onto the final FrameworkTemplate): it returns a fresh element tree on every call, the
/// tree owns its names and bindings, and the caller sets the DataContext on the returned root.
/// </summary>
static class TemplateFactories
{
	public static void Set(FrameworkTemplate template, Func<DependencyObject?> factory)
	{
		if (template == null) throw new ArgumentNullException(nameof(template));
		template.Factory = factory;
	}
}
