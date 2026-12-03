using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		sealed partial class Session
		{
			// A property set to a {ThemeResource} is assigned once and again whenever the element's theme changes:
			// FrameworkElement.ActualThemeChanged runs the handler with the new theme as the lookup theme, so the
			// resource lookup (which walks the same scopes as {StaticResource}) picks the matching theme dictionary.
			void EmitPropertyAssignment(XElement e, string v, string fq, string prop, System.Type pt, string text)
			{
				string expr = ValueExpr(text, pt, e);
				Emit(v + "." + prop + " = " + expr + ";");
				if (IsThemeResource(text, e) && _r.DerivesFrom(fq, Ui + ".FrameworkElement"))
					Emit(v + ".ActualThemeChanged += (__s, __a) => ((" + G(fq) + ")__s)." + prop + " = " + expr + ";");
			}

			bool IsThemeResource(string text, XElement ctx)
			{
				string trimmed = text.Trim();
				if (!WinUIMarkupExtension.IsExtension(trimmed)) return false;
				return LocalName(WinUIMarkupExtension.Parse(trimmed).Name, ctx) == "ThemeResource";
			}
		}
	}
}
