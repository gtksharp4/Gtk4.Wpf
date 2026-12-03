using System;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The base of every template. TEMPORARY (wave 2, items lane): the styling lane owns the real FrameworkTemplate; on
/// merge keep theirs and delete this file. The only member the items lane needs is the internal
/// <see cref="Factory"/>, which should move onto the surviving type unchanged.
/// </summary>
public class FrameworkTemplate : DependencyObject
{
	protected FrameworkTemplate()
	{
	}

	/// <summary>
	/// Builds one fresh element tree per call. Set by the markup compiler through
	/// <c>Microsoft.UI.Xaml.Internal.TemplateFactories.Set</c>, or by the runtime for programmatic templates.
	/// </summary>
	internal Func<DependencyObject?>? Factory { get; set; }
}
