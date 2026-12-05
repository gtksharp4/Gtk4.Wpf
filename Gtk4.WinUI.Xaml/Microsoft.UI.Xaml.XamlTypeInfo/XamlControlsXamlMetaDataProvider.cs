using System;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml.XamlTypeInfo;

/// <summary>
/// The type information of the layer's own XAML types (<c>Microsoft.UI.Xaml*</c>), answered by reflection. An
/// application adds it to its <see cref="IXamlMetadataProvider"/> chain the way it would add the WinUI controls
/// provider. Types of other namespaces are not described (<see cref="GetXamlType(Type)"/> returns null for them).
/// </summary>
public sealed class XamlControlsXamlMetaDataProvider : IXamlMetadataProvider
{
	public XamlControlsXamlMetaDataProvider()
	{
	}

	/// <summary>Nothing to prepare: types are described on demand.</summary>
	public static void Initialize()
	{
	}

	public IXamlType GetXamlType(Type type)
	{
		if (type == null) throw new ArgumentNullException(nameof(type));
		return Owns(type) ? new ReflectionXamlType(type) : null!;
	}

	public IXamlType GetXamlType(string fullName)
	{
		if (fullName == null) throw new ArgumentNullException(nameof(fullName));
		var type = XamlTypeCatalog.FindByFullName(fullName, true);
		return type != null && Owns(type) ? new ReflectionXamlType(type) : null!;
	}

	/// <summary>The default XAML namespace, mapped to the control namespace of the layer.</summary>
	public XmlnsDefinition[] GetXmlnsDefinitions() => new[]
	{
		new XmlnsDefinition(XamlTypeCatalog.PresentationNs, "Microsoft.UI.Xaml.Controls"),
	};

	static bool Owns(Type type) =>
		type.Namespace != null && type.Namespace.StartsWith("Microsoft.UI.Xaml", StringComparison.Ordinal)
		&& (type.Assembly == typeof(XamlTypeCatalog).Assembly || type.Assembly == typeof(DependencyObject).Assembly);
}
