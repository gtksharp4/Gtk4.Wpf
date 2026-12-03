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
		}
	}
}
