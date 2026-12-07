using System;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		sealed partial class Session
		{
			/// <summary>
			/// UWP <c>x:DeferLoadStrategy="Lazy"</c> and <c>x:Load="False"</c> (the same thing). They are accepted, and the
			/// element is created eagerly: the layer has no deferred realization (<c>FindName</c> /
			/// <c>UnloadObject</c>), so a deferred element exists from the start and the named field is not null. Apps
			/// that defer an element hide it with <c>Visibility</c> as well, which still holds. A note says so at build time.
			/// </summary>
			bool TryAcceptDeferredLoad(XElement e, string local, string value)
			{
				string text = value.Trim();
				if (local == "DeferLoadStrategy")
				{
					if (!text.Equals("Lazy", StringComparison.OrdinalIgnoreCase))
						throw Err(e, "x:DeferLoadStrategy accepts only \"Lazy\", not \"" + value + "\".");
					NoteDeferred(e, "x:DeferLoadStrategy=\"Lazy\"");
					return true;
				}
				if (text.Equals("True", StringComparison.OrdinalIgnoreCase)) return true;
				if (text.Equals("False", StringComparison.OrdinalIgnoreCase))
				{
					NoteDeferred(e, "x:Load=\"False\"");
					return true;
				}
				return false;
			}

			void NoteDeferred(XElement e, string what)
			{
				var li = (System.Xml.IXmlLineInfo)e;
				string where = li != null && li.HasLineInfo() ? " (line " + li.LineNumber + ")" : "";
				_g._messages.Add(what + " on <" + e.Name.LocalName + ">" + where + " is created eagerly; the element is "
					+ "not deferred.");
			}
		}
	}
}
