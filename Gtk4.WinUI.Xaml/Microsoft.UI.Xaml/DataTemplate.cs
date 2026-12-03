namespace Microsoft.UI.Xaml;

/// <summary>
/// Describes how an item is shown. The content comes from a factory that builds a fresh tree (with its own names and
/// compiled bindings) on every <see cref="LoadContent"/> call; see <c>Internal/TemplateFactories.cs</c>.
/// </summary>
public class DataTemplate : FrameworkTemplate
{
	public DataTemplate()
	{
	}

	/// <summary>A new instance of the template content, or null when the template has none.</summary>
	public DependencyObject LoadContent() => Factory?.Invoke()!;
}
