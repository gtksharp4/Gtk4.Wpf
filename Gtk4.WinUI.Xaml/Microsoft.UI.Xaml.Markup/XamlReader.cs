using System;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>
/// Loads XAML text at run time into an object tree. The loader is reflection based over the layer's types (no
/// System.Xaml, no code generation at run time). Not supported, and reported as <see cref="XamlParseException"/>:
/// <c>x:Class</c>, event handler attributes (there is no code-behind to resolve them), <c>{x:Bind}</c> and custom
/// markup extensions. <c>x:Load</c> and <c>x:DeferLoadStrategy</c> are ignored: the element is created at once.
/// Types outside the layer resolve through <c>using:</c>/<c>clr-namespace:</c> namespaces in the loaded assemblies and,
/// for custom XML namespaces, through the <see cref="IXamlMetadataProvider"/> the current <see cref="Application"/>
/// implements.
/// </summary>
public sealed class XamlReader
{
	XamlReader()
	{
	}

	/// <summary>Parses <paramref name="xaml"/> and returns the root object.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="xaml"/> is <see langword="null"/>.</exception>
	/// <exception cref="XamlParseException">The text is not valid XAML or names a type or member that is missing.</exception>
	public static object Load(string xaml)
	{
		if (xaml == null) throw new ArgumentNullException(nameof(xaml));
		return XamlLoader.Load(xaml, false);
	}

	/// <summary>
	/// As <see cref="Load"/>, and every template in the markup is also built once at load time, so a template error
	/// is reported here and not when the template is first applied.
	/// </summary>
	public static object LoadWithInitialTemplateValidation(string xaml)
	{
		if (xaml == null) throw new ArgumentNullException(nameof(xaml));
		return XamlLoader.Load(xaml, true);
	}
}
