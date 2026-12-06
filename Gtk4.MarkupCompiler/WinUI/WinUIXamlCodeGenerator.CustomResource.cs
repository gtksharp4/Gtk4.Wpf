using System;
using System.Linq;
using System.Text;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		sealed partial class Session
		{
			bool _usesCustomResource;

			// {CustomResource key}: resolved at run time by CustomXamlResourceLoader.Current, which gets the key, the
			// type name of the object, the property and the property type. The result is converted to the property type.
			string CustomResourceExpr(WinUIMarkupExtension me, Type type, System.Xml.Linq.XElement ctx)
			{
				string key = me.Positional.Count > 0 ? me.Positional[0]
					: me.Named.Where(n => n.Key == "ResourceKey").Select(n => n.Value).FirstOrDefault();
				if (key == null) throw Err(ctx, "{CustomResource} needs a resource key.");
				_usesCustomResource = true;
				Type unwrapped = WinUIValues.Unwrap(type);
				string typeArg = unwrapped == null ? "object" : WinUIValues.Global(unwrapped);
				string objectType = _extensionTarget?.DeclaringFq ?? string.Empty;
				string property = _extensionTarget?.Property ?? string.Empty;
				return "__GFCustomResource<" + typeArg + ">(" + WinUIValues.Literal(key) + ", " + WinUIValues.Literal(objectType)
					+ ", " + WinUIValues.Literal(property) + ")";
			}

			static void AppendCustomResourceHelper(StringBuilder sb, string ind)
			{
				string[] lines =
				{
					"static T __GFCustomResource<T>(string key, string objectType, string property)",
					"{",
					"\tglobal::Microsoft.UI.Xaml.Resources.CustomXamlResourceLoader loader = global::Microsoft.UI.Xaml.Resources.CustomXamlResourceLoader.Current;",
					"\tif (loader == null) throw new global::Microsoft.UI.Xaml.Markup.XamlParseException(\"{CustomResource \" + key + \"} needs CustomXamlResourceLoader.Current to be set.\");",
					"\tglobal::System.Reflection.MethodInfo get = typeof(global::Microsoft.UI.Xaml.Resources.CustomXamlResourceLoader).GetMethod(\"GetResource\", global::System.Reflection.BindingFlags.Instance | global::System.Reflection.BindingFlags.Public | global::System.Reflection.BindingFlags.NonPublic);",
					"\tobject value;",
					"\ttry { value = get.Invoke(loader, new object[] { key, objectType, property, typeof(T).FullName }); }",
					"\tcatch (global::System.Reflection.TargetInvocationException e) when (e.InnerException != null) { global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw(); throw; }",
					"\tif (value == null || value is T) return (T)value;",
					"\treturn (T)global::Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(typeof(T), value);",
					"}",
				};
				foreach (string l in lines) sb.Append(ind).Append('\t').Append(l).Append('\n');
			}
		}
	}
}
