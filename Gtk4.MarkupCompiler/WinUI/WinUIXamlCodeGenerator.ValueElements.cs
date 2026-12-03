using System.Linq;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		sealed partial class Session
		{
			// XAML allows an enum as an object element whose text is the member name, typically as the Tag of a radio
			// button or an item: <ElementTheme>Light</ElementTheme>. It has no constructor; the text is the value.
			bool TryEmitEnumElement(XElement e, string fq, out string expression)
			{
				expression = null;
				System.Type enumType = _r.FindEnumType(fq);
				if (enumType == null) return false;
				if (e.HasAttributes && e.Attributes().Any(a => !a.IsNamespaceDeclaration && a.Name.NamespaceName != XamlNs))
					throw Err(e, "The enum '" + fq + "' takes its value as text content, not as attributes.");
				expression = WinUIValues.Convert(e.Value.Trim(), enumType, _r, ErrFor(e));
				return true;
			}

			// A value type written with its value as text, such as a resource <Color x:Key="Accent">#FF371C1E</Color>
			// or <Thickness>4,2</Thickness>: converted as the same text in an attribute would be.
			bool TryEmitValueTextElement(XElement e, string fq, out string expression)
			{
				expression = null;
				if (e.HasElements || string.IsNullOrWhiteSpace(e.Value)) return false;
				if (e.Attributes().Any(a => !a.IsNamespaceDeclaration && a.Name.NamespaceName != XamlNs)) return false;
				System.Type valueType = _r.FindValueType(fq);
				if (valueType == null) return false;
				expression = WinUIValues.Convert(e.Value.Trim(), valueType, _r, ErrFor(e));
				return true;
			}
		}
	}
}
