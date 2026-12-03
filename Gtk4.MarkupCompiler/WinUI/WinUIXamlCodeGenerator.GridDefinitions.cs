using System;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		sealed partial class Session
		{
			// WinUI 3 (Windows App SDK 1.6+) lets Grid take its definitions as attributes: RowDefinitions="Auto,*,2*" and
			// ColumnDefinitions="100,*". The properties are read-only collections; the XAML parser fills them.
			bool TryEmitGridDefinitions(XElement e, string v, string fq, string prop, string text)
			{
				if (fq != Ui + ".Controls.Grid" || (prop != "RowDefinitions" && prop != "ColumnDefinitions"))
					return false;
				bool rows = prop == "RowDefinitions";
				string definition = rows ? "RowDefinition" : "ColumnDefinition";
				string size = rows ? "Height" : "Width";
				Type lengthType = _r.FindPropertyType(Ui + ".Controls." + definition, size);
				foreach (string part in text.Split(','))
				{
					string length = WinUIValues.Convert(part.Trim().Length == 0 ? "*" : part, lengthType, _r, ErrFor(e));
					Emit(v + "." + prop + ".Add(new " + WinUIValues.Xaml + "Controls." + definition + " { " + size + " = "
						+ length + " });");
				}
				return true;
			}
		}
	}
}
