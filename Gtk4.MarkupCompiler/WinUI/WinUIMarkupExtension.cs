using System;
using System.Collections.Generic;
using System.Text;

namespace Gtk4.MarkupCompiler.WinUI
{
	/// <summary>A parsed <c>{Name positional, key=value}</c> markup extension.</summary>
	sealed class WinUIMarkupExtension
	{
		internal string Name;
		internal List<string> Positional = new List<string>();
		internal List<KeyValuePair<string, string>> Named = new List<KeyValuePair<string, string>>();

		/// <summary>True for a value that starts a markup extension; <c>{}</c> escapes a literal brace.</summary>
		internal static bool IsExtension(string text)
			=> text.Length >= 2 && text[0] == '{' && text[text.Length - 1] == '}'
				&& !text.StartsWith("{}", StringComparison.Ordinal);

		/// <summary>Parses <paramref name="text"/> (which satisfies <see cref="IsExtension"/>).</summary>
		internal static WinUIMarkupExtension Parse(string text)
		{
			string inner = text.Substring(1, text.Length - 2).Trim();
			int space = 0;
			while (space < inner.Length && !char.IsWhiteSpace(inner[space])) space++;
			var me = new WinUIMarkupExtension { Name = inner.Substring(0, space) };
			foreach (string part in SplitTop(inner.Substring(space)))
			{
				string p = part.Trim();
				if (p.Length == 0) continue;
				int eq = TopLevelEquals(p);
				if (eq < 0) me.Positional.Add(Unquote(p));
				else me.Named.Add(new KeyValuePair<string, string>(
					p.Substring(0, eq).Trim(), Unquote(p.Substring(eq + 1).Trim())));
			}
			return me;
		}

		static string Unquote(string s)
			=> s.Length >= 2 && s[0] == '\'' && s[s.Length - 1] == '\'' ? s.Substring(1, s.Length - 2) : s;

		static int TopLevelEquals(string s)
		{
			int depth = 0;
			bool quoted = false;
			for (int i = 0; i < s.Length; i++)
			{
				char c = s[i];
				if (c == '\'') quoted = !quoted;
				else if (quoted) continue;
				else if (c == '{') depth++;
				else if (c == '}') depth--;
				else if (c == '=' && depth == 0) return i;
			}
			return -1;
		}

		static List<string> SplitTop(string s)
		{
			var parts = new List<string>();
			var sb = new StringBuilder();
			int depth = 0;
			bool quoted = false;
			foreach (char c in s)
			{
				if (c == '\'') quoted = !quoted;
				else if (!quoted && c == '{') depth++;
				else if (!quoted && c == '}') depth--;
				if (c == ',' && depth == 0 && !quoted)
				{
					parts.Add(sb.ToString());
					sb.Clear();
				}
				else sb.Append(c);
			}
			parts.Add(sb.ToString());
			return parts;
		}
	}
}
