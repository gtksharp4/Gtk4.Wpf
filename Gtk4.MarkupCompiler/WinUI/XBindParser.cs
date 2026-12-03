using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Gtk4.MarkupCompiler.WinUI
{
	/// <summary>The parts of a <c>{x:Bind ...}</c> extension: the path text and the named options.</summary>
	sealed class XBindExtension
	{
		internal string Path;
		internal List<KeyValuePair<string, string>> Named = new List<KeyValuePair<string, string>>();

		/// <summary>Splits at top-level commas, outside quotes, parentheses, brackets and braces.</summary>
		internal static XBindExtension Parse(string text)
		{
			string inner = text.Substring(1, text.Length - 2).Trim();
			int space = 0;
			while (space < inner.Length && !char.IsWhiteSpace(inner[space])) space++;
			var result = new XBindExtension();
			foreach (string part in SplitTop(inner.Substring(space), ','))
			{
				string p = part.Trim();
				if (p.Length == 0) continue;
				int eq = TopLevelEquals(p);
				if (eq < 0)
				{
					if (result.Path != null)
						throw new XamlCodeGeneratorException("{x:Bind} has more than one path: '" + p + "'.");
					result.Path = p;
					continue;
				}
				string key = p.Substring(0, eq).Trim();
				string value = p.Substring(eq + 1).Trim();
				if (key == "Path") result.Path = value;
				else result.Named.Add(new KeyValuePair<string, string>(key, Unquote(value)));
			}
			return result;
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
				else if (c == '{' || c == '(' || c == '[') depth++;
				else if (c == '}' || c == ')' || c == ']') depth--;
				else if (c == '=' && depth == 0) return i;
			}
			return -1;
		}

		internal static List<string> SplitTop(string s, char separator)
		{
			var parts = new List<string>();
			var sb = new StringBuilder();
			int depth = 0;
			bool quoted = false;
			foreach (char c in s)
			{
				if (c == '\'') quoted = !quoted;
				else if (!quoted && (c == '{' || c == '(' || c == '[')) depth++;
				else if (!quoted && (c == '}' || c == ')' || c == ']')) depth--;
				if (c == separator && depth == 0 && !quoted)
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

	/// <summary>
	/// Translates an <c>{x:Bind}</c> path (member chains, indexers, casts, static members, function calls) into a C#
	/// expression over the page, and records the property accesses a OneWay binding has to track.
	/// </summary>
	sealed class XBindPathTranslator
	{
		readonly Func<string, string> _typeOf;
		readonly Func<string, Exception> _error;

		internal XBindPathTranslator(Func<string, string> typeOf, Func<string, Exception> error)
		{
			_typeOf = typeOf;
			_error = error;
		}

		/// <summary>The C# expression the path starts from: the page, or the data item inside a data template.</summary>
		internal string Root { get; set; } = "this";

		/// <summary>The property accesses along the path: the C# owner expression and the property name.</summary>
		internal List<KeyValuePair<string, string>> Steps { get; } = new List<KeyValuePair<string, string>>();

		string _s;
		int _i;

		/// <summary>The C# expression for <paramref name="path"/>; an empty path is the page itself.</summary>
		internal string Translate(string path)
		{
			string saved = _s;
			int savedAt = _i;
			_s = path.Trim();
			_i = 0;
			try
			{
				if (_s.Length == 0 || _s == ".") return Root;
				string expr = Chain();
				Skip();
				if (_i < _s.Length) throw _error("Unexpected '" + _s.Substring(_i) + "' in the binding path '" + path + "'.");
				return expr;
			}
			finally
			{
				_s = saved;
				_i = savedAt;
			}
		}

		void Skip()
		{
			while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
		}

		static bool IdentStart(char c) => char.IsLetter(c) || c == '_';

		static bool IdentPart(char c) => char.IsLetterOrDigit(c) || c == '_';

		string Ident(bool allowColon)
		{
			int start = _i;
			while (_i < _s.Length && (IdentPart(_s[_i]) || (allowColon && _s[_i] == ':'))) _i++;
			if (_i == start) throw _error("Expected a name in the binding path '" + _s + "'.");
			return _s.Substring(start, _i - start);
		}

		int Match(int open)
		{
			char o = _s[open];
			char c = o == '(' ? ')' : o == '[' ? ']' : '}';
			int depth = 0;
			bool quoted = false;
			for (int i = open; i < _s.Length; i++)
			{
				if (_s[i] == '\'') quoted = !quoted;
				if (quoted) continue;
				if (_s[i] == o) depth++;
				else if (_s[i] == c && --depth == 0) return i;
			}
			throw _error("Unbalanced '" + o + "' in the binding path '" + _s + "'.");
		}

		string Chain()
		{
			Skip();
			string cur;
			bool isType = false;
			if (_i < _s.Length && _s[_i] == '.') _i++;
			Skip();
			if (_i < _s.Length && _s[_i] == '(')
			{
				int close = Match(_i);
				string inner = _s.Substring(_i + 1, close - _i - 1).Trim();
				int after = close + 1;
				while (after < _s.Length && char.IsWhiteSpace(_s[after])) after++;
				bool castable = inner.Length > 0 && after < _s.Length && (IdentStart(_s[after]) || _s[after] == '(')
					&& LooksLikeType(inner);
				if (castable)
				{
					string type = _typeOf(inner);
					_i = after;
					string operand = Chain();
					return "((" + type + ")(" + operand + "))";
				}
				cur = "(" + Argument(inner) + ")";
				_i = close + 1;
			}
			else
			{
				string first = Ident(true);
				if (first.IndexOf(':') >= 0)
				{
					cur = _typeOf(first);
					isType = true;
				}
				else if (_i < _s.Length && _s[_i] == '(')
				{
					cur = Root + "." + first + Call();
				}
				else
				{
					Steps.Add(new KeyValuePair<string, string>(Root, first));
					cur = Root + "." + first;
				}
			}
			while (true)
			{
				Skip();
				if (_i >= _s.Length) break;
				char c = _s[_i];
				if (c == '.')
				{
					_i++;
					Skip();
					string name = Ident(false);
					if (_i < _s.Length && _s[_i] == '(')
					{
						cur += "." + name + Call();
					}
					else
					{
						if (!isType) Steps.Add(new KeyValuePair<string, string>(cur, name));
						cur += "." + name;
					}
					isType = false;
				}
				else if (c == '[')
				{
					int close = Match(_i);
					cur += "[" + Argument(_s.Substring(_i + 1, close - _i - 1)) + "]";
					_i = close + 1;
				}
				else break;
			}
			return cur;
		}

		// A cast names a type: an optionally prefixed identifier or a dotted CLR name, never an expression.
		static bool LooksLikeType(string s)
		{
			foreach (char c in s)
				if (!IdentPart(c) && c != ':' && c != '.') return false;
			return s.Length > 0;
		}

		string Call()
		{
			int close = Match(_i);
			string args = _s.Substring(_i + 1, close - _i - 1);
			_i = close + 1;
			var converted = new List<string>();
			if (args.Trim().Length > 0)
				foreach (string a in XBindExtension.SplitTop(args, ','))
					converted.Add(Argument(a));
			return "(" + string.Join(", ", converted) + ")";
		}

		string Argument(string text)
		{
			string t = text.Trim();
			if (t.Length >= 2 && t[0] == '\'' && t[t.Length - 1] == '\'')
				return WinUIValues.Literal(t.Substring(1, t.Length - 2));
			switch (t)
			{
				case "true": case "True": case "x:True": return "true";
				case "false": case "False": case "x:False": return "false";
				case "null": case "x:Null": return "null";
			}
			if (t.Length > 0 && (char.IsDigit(t[0]) || ((t[0] == '-' || t[0] == '+') && t.Length > 1 && char.IsDigit(t[1]))))
			{
				if (long.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l))
					return l.ToString(CultureInfo.InvariantCulture);
				if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
					return d.ToString("R", CultureInfo.InvariantCulture);
			}
			var nested = new XBindPathTranslator(_typeOf, _error) { Root = Root };
			string expr = nested.Translate(t);
			Steps.AddRange(nested.Steps);
			return expr;
		}
	}
}
