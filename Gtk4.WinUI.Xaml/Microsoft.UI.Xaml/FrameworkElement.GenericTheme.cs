using Microsoft.UI.Xaml.Data;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement
{
	/// <summary>Resolves the <see cref="ThemeRef"/> values of the applied style setters for the current theme.</summary>
	internal void ReapplyThemedStyleValues()
	{
		if (_appliedSetters == null)
			return;
		foreach (var pair in _appliedSetters)
			if (pair.Value.Value is ThemeRef themed)
				SetStyleValue(pair.Key, BindingPath.Coerce(pair.Key.PropertyType, themed.Resolve(this)));
	}
}
