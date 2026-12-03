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
			// The handler reassigns only while the property still holds what it assigned last: a value set later in
			// code replaces the reference, as in WinUI.
			void EmitPropertyAssignment(XElement e, string v, string fq, string prop, System.Type pt, string text)
			{
				string expr = ValueExpr(text, pt, e);
				if (!IsThemeResource(text, e) || !_r.DerivesFrom(fq, Ui + ".FrameworkElement"))
				{
					Emit(v + "." + prop + " = " + expr + ";");
					return;
				}
				string t = "__t" + (++_counter);
				Emit("var " + t + " = " + expr + ";");
				Emit(v + "." + prop + " = " + t + ";");
				Emit(v + ".ActualThemeChanged += (__s, __a) => { var __o = (" + G(fq) + ")__s; if (object.Equals(__o."
					+ prop + ", " + t + ")) { " + t + " = " + expr + "; __o." + prop + " = " + t + "; } };");
			}

			static bool IsRequestedTheme(XAttribute a)
				=> a.Name.NamespaceName.Length == 0 && a.Name.LocalName == "RequestedTheme";

			bool IsThemeResource(string text, XElement ctx)
			{
				string trimmed = text.Trim();
				if (!WinUIMarkupExtension.IsExtension(trimmed)) return false;
				return LocalName(WinUIMarkupExtension.Parse(trimmed).Name, ctx) == "ThemeResource";
			}
		}
	}
}
