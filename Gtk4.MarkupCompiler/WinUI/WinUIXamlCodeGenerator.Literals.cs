using System.Linq;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		/// <summary>
		/// An attribute value that starts with white space is text, never a markup extension, even when it goes on with a
		/// brace (<c>Text=' { "a": 1 } '</c>): it is escaped with the <c>{}</c> prefix so no later step reads it as one.
		/// </summary>
		static void EscapeLeadingSpaceBraces(XElement root)
		{
			foreach (XElement e in root.DescendantsAndSelf())
				foreach (XAttribute a in e.Attributes().Where(a => !a.IsNamespaceDeclaration && a.Value.Length > 0
					&& char.IsWhiteSpace(a.Value[0]) && a.Value.TrimStart().StartsWith("{", System.StringComparison.Ordinal)).ToList())
					a.Value = "{}" + a.Value;
		}
	}
}
