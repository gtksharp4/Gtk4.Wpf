using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Gtk4.MarkupCompiler.WinUI
{
	/// <summary>Turns an attribute string into a C# expression of a property's type.</summary>
	static class WinUIValues
	{

		internal static string Literal(string s)
		{
			var sb = new StringBuilder("\"");
			foreach (char c in s)
			{
				switch (c)
				{
					case '\\': sb.Append("\\\\"); break;
					case '"': sb.Append("\\\""); break;
					case '\r': sb.Append("\\r"); break;
					case '\n': sb.Append("\\n"); break;
					case '\t': sb.Append("\\t"); break;
					case '\0': sb.Append("\\0"); break;
					default:
						if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
						else sb.Append(c);
						break;
				}
			}
			return sb.Append('"').ToString();
		}

		internal static string Global(Type t)
		{
			string name = (t.FullName ?? t.Name).Replace('+', '.');
			if (!t.IsGenericType) return "global::" + name;
			string[] args = Array.ConvertAll(t.GetGenericArguments(), Global);
			return "global::" + name.Substring(0, name.IndexOf('`')) + "<" + string.Join(", ", args) + ">";
		}

		internal static Type Unwrap(Type t)
			=> t != null && t.IsGenericType && t.GetGenericTypeDefinition().FullName == "System.Nullable`1"
				? t.GetGenericArguments()[0] : t;

		static string Number(string text, bool isFloat, Func<string, Exception> error)
		{
			string t = text.Trim();
			if (t.Equals("Auto", StringComparison.OrdinalIgnoreCase) || t.Equals("NaN", StringComparison.OrdinalIgnoreCase))
				return isFloat ? "float.NaN" : "double.NaN";
			if (t.Equals("Infinity", StringComparison.OrdinalIgnoreCase))
				return isFloat ? "float.PositiveInfinity" : "double.PositiveInfinity";
			if (t.Equals("-Infinity", StringComparison.OrdinalIgnoreCase))
				return isFloat ? "float.NegativeInfinity" : "double.NegativeInfinity";
			if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
				throw error("'" + text + "' is not a number.");
			string formatted = d.ToString("R", CultureInfo.InvariantCulture);
			// An integer literal converts to double implicitly; only a fractional float literal needs its F.
			return isFloat && (formatted.Contains(".") || formatted.Contains("E")) ? formatted + "F" : formatted;
		}

		static string[] Parts(string text) => text.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);

		/// <summary>
		/// The expression for <paramref name="text"/> as a <paramref name="type"/> value; a null type means
		/// <c>object</c>. Types without a literal form go through <c>XamlBindingHelper.ConvertValue</c>.
		/// </summary>
		internal static string Convert(string text, Type type, DpSymbolResolver resolver, Func<string, Exception> error)
		{
			string xaml = "global::" + resolver.Ui + ".";
			type = Unwrap(type);
			string full = type?.FullName;
			if (full == null || full == "System.Object" || full == "System.String") return Literal(text);

			switch (full)
			{
				case "System.Boolean":
					string b = text.Trim();
					if (b.Equals("true", StringComparison.OrdinalIgnoreCase)) return "true";
					if (b.Equals("false", StringComparison.OrdinalIgnoreCase)) return "false";
					throw error("'" + text + "' is not a boolean.");
				case "System.Double": return Number(text, false, error);
				case "System.Single": return Number(text, true, error);
				case "System.Int16":
				case "System.Int32":
				case "System.Int64":
				case "System.Byte":
				case "System.UInt16":
				case "System.UInt32":
				case "System.UInt64":
					if (!long.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long l))
						throw error("'" + text + "' is not an integer.");
					return l.ToString(CultureInfo.InvariantCulture);
				case "Microsoft.UI.Xaml.Thickness":
				case "Windows.UI.Xaml.Thickness":
					return Four(xaml, "Thickness", text, error);
				case "Microsoft.UI.Xaml.CornerRadius":
				case "Windows.UI.Xaml.CornerRadius":
					return Four(xaml, "CornerRadius", text, error, twoAllowed: false);
				case "Microsoft.UI.Xaml.GridLength":
				case "Windows.UI.Xaml.GridLength":
					return GridLength(xaml, text, error);
			}

			if (type.IsEnum)
			{
				string[] members = resolver.GetEnumMemberNames(full) ?? new string[0];
				string g = Global(type);
				var picked = Parts(text.Replace(",", " ")).Select(tok =>
				{
					string m = members.FirstOrDefault(x => string.Equals(x, tok, StringComparison.OrdinalIgnoreCase));
					if (m == null)
						throw error("'" + tok + "' is not a member of " + full + ".");
					return g + "." + m;
				}).ToArray();
				if (picked.Length == 0) throw error("An empty value is not a " + full + ".");
				return picked.Length == 1 ? picked[0] : "(" + string.Join(" | ", picked) + ")";
			}

			string gt = Global(type);
			return "(" + gt + ")" + xaml + "Markup.XamlBindingHelper.ConvertValue(typeof(" + gt + "), "
				+ Literal(text) + ")";
		}

		static string Four(string xaml, string type, string text, Func<string, Exception> error,
			bool twoAllowed = true)
		{
			string[] p = Parts(text);
			string[] n = new string[p.Length];
			for (int i = 0; i < p.Length; i++) n[i] = Number(p[i], false, error);
			string args;
			if (n.Length == 1) args = n[0];
			else if (n.Length == 2 && twoAllowed) args = n[0] + ", " + n[1] + ", " + n[0] + ", " + n[1];
			else if (n.Length == 4) args = string.Join(", ", n);
			else throw error("'" + text + "' is not a valid " + type + ".");
			return "new " + xaml + type + "(" + args + ")";
		}

		static string GridLength(string xaml, string text, Func<string, Exception> error)
		{
			string t = text.Trim();
			if (t.Equals("Auto", StringComparison.OrdinalIgnoreCase)) return xaml + "GridLength.Auto";
			if (t.EndsWith("*", StringComparison.Ordinal))
			{
				string factor = t.Length == 1 ? "1" : Number(t.Substring(0, t.Length - 1), false, error);
				return "new " + xaml + "GridLength(" + factor + ", " + xaml + "GridUnitType.Star)";
			}
			return "new " + xaml + "GridLength(" + Number(t, false, error) + ")";
		}
	}
}
