using System.ComponentModel;
using System.Globalization;
using System.Windows.Documents;

namespace System.Windows.Controls;

internal static partial class ContentResolution
{
	static UIElement FromInline(Inline inline)
	{
		var block = new TextBlock();
		block.Inlines.Add(inline);
		return block;
	}

	static UIElement FromText(
		object content, string? stringFormat, bool recognizesAccessKey, FrameworkElement? scope)
	{
		var text = ToText(content, stringFormat, scope);
		if (recognizesAccessKey && content is string && text.IndexOf('_') >= 0)
			return new AccessText { Text = text };
		return new TextBlock { Text = text };
	}

	/// <summary>The text WPF shows for <paramref name="content"/>: format, converter, ToString; all in the Language culture.</summary>
	internal static string ToText(object? content, string? stringFormat, DependencyObject? scope = null)
	{
		if (content == null) return string.Empty;
		var culture = (scope as FrameworkElement)?.Language.GetSpecificCulture()
			?? System.Windows.Data.BindingEngine.ResolveCulture(null);
		// WPF shows an XmlNode as its text (default template XPath=".").
		if (content is System.Xml.XmlNode xml) content = xml.InnerText;
		if (!string.IsNullOrEmpty(stringFormat))
		{
			var fmt = stringFormat!.IndexOf('{') >= 0 ? stringFormat : "{0:" + stringFormat + "}";
			return string.Format(culture, fmt, content);
		}
		if (content is string s) return s;
		var converter = TypeDescriptor.GetConverter(content.GetType());
		if (converter.GetType() != typeof(TypeConverter) && converter.CanConvertTo(typeof(string)))
			return converter.ConvertToString(null, culture, content) ?? string.Empty;
		return content.ToString() ?? string.Empty;
	}
}
