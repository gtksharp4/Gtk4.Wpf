using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		sealed partial class Session
		{
			// Text-like properties of type object that x:Uid resources may set.
			static readonly HashSet<string> _uidObjectProperties = new HashSet<string>(StringComparer.Ordinal)
			{
				"Content", "Header", "Title", "Description", "Label", "Subtitle", "Tag",
			};

			static readonly HashSet<string> _uidSkipped = new HashSet<string>(StringComparer.Ordinal) { "Name", "Language" };

			bool _usesUid;

			// x:Uid="Hello" sets every string property that has a "Hello.Property" entry in the .resw resources. The
			// candidates are the string properties of the element type and a few text-like object properties.
			void EmitUid(XElement e, string v, string fq)
			{
				string uid = (string)e.Attribute(XName.Get("Uid", XamlNs));
				if (string.IsNullOrWhiteSpace(uid) || IsOpaque(fq)) return;
				uid = uid.Trim();
				foreach (KeyValuePair<string, Type> p in _r.SettableProperties(fq))
				{
					bool text = p.Value.FullName == "System.String" && !_uidSkipped.Contains(p.Key);
					bool obj = p.Value.FullName == "System.Object" && _uidObjectProperties.Contains(p.Key);
					if (!text && !obj) continue;
					_usesUid = true;
					string target = v + "." + p.Key;
					Emit("__GFUid(() => " + target + ", __x => " + target + " = __x, " + WinUIValues.Literal(uid + "." + p.Key)
						+ ");");
				}
			}

			string UidHelper()
				=> "static global::Windows.ApplicationModel.Resources.ResourceLoader __gfResources;\n"
					+ "static void __GFUid<T>(global::System.Func<T> probe, global::System.Action<T> set, string key)\n"
					+ "{\n"
					+ "\tif (__gfResources == null) __gfResources = new global::Windows.ApplicationModel.Resources.ResourceLoader();\n"
					+ "\tstring text = " + WinUIValues.Xaml + "Markup.GtkTemplateRuntime.GetUidString(__gfResources, key);\n"
					+ "\tif (text.Length > 0) set((T)" + WinUIValues.Xaml + "Markup.XamlBindingHelper.ConvertValue(typeof(T), text));\n"
					+ "}";
		}
	}
}
