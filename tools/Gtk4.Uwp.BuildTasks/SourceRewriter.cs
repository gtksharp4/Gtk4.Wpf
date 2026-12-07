using System;
using System.Collections.Generic;
using System.Text;

namespace Gtk4.Uwp.BuildTasks
{
	/// <summary>
	/// Rewrites one C# source file through a <see cref="NamespaceMap"/>. It is a small lexer, not a text replace: dotted
	/// names are rewritten in code (namespace declarations, usings, aliases, fully qualified and global:: names,
	/// nameof/typeof operands) and inside string literals (type-name tables, "using:" references), and never inside
	/// comments. Line count is preserved, so a #line directive at the top keeps every diagnostic on the original line.
	/// </summary>
	public sealed class SourceRewriter
	{
		readonly NamespaceMap _map;

		public SourceRewriter(NamespaceMap map)
		{
			_map = map;
		}

		/// <summary>The number of names rewritten by the last call.</summary>
		public int Rewrites { get; private set; }

		public string Rewrite(string source, string originalPath)
		{
			Rewrites = 0;
			var sb = new StringBuilder(source.Length + 64);
			sb.Append("#line 1 \"").Append(originalPath.Replace("\"", "")).Append("\"\n");
			string lastWord = "";
			List<string>? pendingUsings = null;
			int i = 0;
			int n = source.Length;
			while (i < n)
			{
				char c = source[i];
				if (c == '/' && i + 1 < n && source[i + 1] == '/')
				{
					int end = source.IndexOf('\n', i);
					if (end < 0)
						end = n;
					sb.Append(source, i, end - i);
					i = end;
				}
				else if (c == '/' && i + 1 < n && source[i + 1] == '*')
				{
					int end = source.IndexOf("*/", i + 2, StringComparison.Ordinal);
					end = end < 0 ? n : end + 2;
					sb.Append(source, i, end - i);
					i = end;
				}
				else if (c == '"' || ((c == '@' || c == '$') && IsStringStart(source, i)))
				{
					i = CopyString(source, i, sb);
					lastWord = "";
				}
				else if (c == '\'')
				{
					int end = i + 1;
					while (end < n && source[end] != '\'')
					{
						if (source[end] == (char)92)
							end++;
						end++;
					}
					end = Math.Min(end + 1, n);
					sb.Append(source, i, end - i);
					i = end;
					lastWord = "";
				}
				else if (IsIdentStart(c) && (i == 0 || (!IsIdentPart(source[i - 1]) && source[i - 1] != '.' && source[i - 1] != '@')))
				{
					i = ReadChain(source, i, sb, ref lastWord, ref pendingUsings);
				}
				else
				{
					if (c == ';' && pendingUsings != null)
					{
						sb.Append(';');
						foreach (var extra in pendingUsings)
							sb.Append(" using ").Append(extra).Append(';');
						pendingUsings = null;
						i++;
						continue;
					}
					sb.Append(c);
					i++;
				}
			}
			return sb.ToString();
		}

		int ReadChain(string s, int start, StringBuilder sb, ref string lastWord, ref List<string>? pendingUsings)
		{
			int i = start;
			string prefix = "";
			if (string.CompareOrdinal(s, i, "global::", 0, 8) == 0)
			{
				prefix = "global::";
				i += 8;
			}
			int nameStart = i;
			int end = i;
			while (true)
			{
				while (end < s.Length && IsIdentPart(s[end]))
					end++;
				if (end + 1 < s.Length && s[end] == '.' && IsIdentStart(s[end + 1]))
					end++;
				else
					break;
			}
			string chain = s.Substring(nameStart, end - nameStart);
			if (end == nameStart)
			{
				// "global::" followed by something that is not a name: copy it unchanged.
				sb.Append(prefix);
				return i;
			}
			string? mapped = prefix.Length == 0 && chain.IndexOf('.') < 0 ? null : _map.MapName(chain);
			if (mapped != null)
			{
				Rewrites++;
				sb.Append(prefix).Append(mapped);
				if (lastWord == "using" && NextIsSemicolon(s, end))
				{
					var extras = _map.ExtraUsings(chain);
					if (extras.Count > 0 && _map.IsNamespace(chain))
						pendingUsings = new List<string>(extras);
				}
			}
			else
			{
				sb.Append(prefix).Append(chain);
			}
			lastWord = chain.IndexOf('.') < 0 ? chain : "";
			return end;
		}

		static bool NextIsSemicolon(string s, int pos)
		{
			while (pos < s.Length && (s[pos] == ' ' || s[pos] == '\t'))
				pos++;
			return pos < s.Length && s[pos] == ';';
		}

		static bool IsStringStart(string s, int i)
		{
			// @"..", $"..", $@"..", @$".."
			int j = i;
			while (j < s.Length && (s[j] == '@' || s[j] == '$'))
				j++;
			return j < s.Length && s[j] == '"';
		}

		/// <summary>Copies a string literal, rewriting the names inside it. Returns the index after it.</summary>
		int CopyString(string s, int start, StringBuilder sb)
		{
			int i = start;
			bool verbatim = false;
			while (s[i] != '"')
			{
				if (s[i] == '@')
					verbatim = true;
				i++;
			}
			int quotes = 0;
			while (i + quotes < s.Length && s[i + quotes] == '"')
				quotes++;
			sb.Append(s, start, i - start);
			int bodyStart;
			int bodyEnd;
			int after;
			if (quotes >= 3)
			{
				string close = new string('"', quotes);
				bodyStart = i + quotes;
				int e = s.IndexOf(close, bodyStart, StringComparison.Ordinal);
				bodyEnd = e < 0 ? s.Length : e;
				after = e < 0 ? s.Length : e + quotes;
				sb.Append(close);
			}
			else
			{
				bodyStart = i + 1;
				int e = bodyStart;
				while (e < s.Length)
				{
					if (verbatim)
					{
						if (s[e] == (char)92)
						{
							if (e + 1 < s.Length && s[e + 1] == '"')
							{
								e += 2;
								continue;
							}
							break;
						}
					}
					else
					{
						if (s[e] == (char)92)
						{
							e += 2;
							continue;
						}
						if (s[e] == (char)92)
							break;
					}
					e++;
				}
				bodyEnd = Math.Min(e, s.Length);
				after = Math.Min(e + 1, s.Length);
				sb.Append('"');
			}
			RewriteText(s, bodyStart, bodyEnd, sb);
			if (after > bodyEnd)
				sb.Append(s, bodyEnd, after - bodyEnd);
			return after;
		}

		/// <summary>Rewrites every dotted name in a text span (a string literal body).</summary>
		void RewriteText(string s, int from, int to, StringBuilder sb)
		{
			int i = from;
			while (i < to)
			{
				char c = s[i];
				if (IsIdentStart(c) && (i == from || (!IsIdentPart(s[i - 1]) && s[i - 1] != '.')))
				{
					int end = i;
					while (true)
					{
						while (end < to && IsIdentPart(s[end]))
							end++;
						if (end + 1 < to && s[end] == '.' && IsIdentStart(s[end + 1]))
							end++;
						else
							break;
					}
					string chain = s.Substring(i, end - i);
					string? mapped = chain.IndexOf('.') < 0 ? null : _map.MapName(chain);
					if (mapped != null)
						Rewrites++;
					sb.Append(mapped ?? chain);
					i = end;
				}
				else
				{
					sb.Append(c);
					i++;
				}
			}
		}

		static bool IsIdentStart(char c) => c == '_' || char.IsLetter(c);

		static bool IsIdentPart(char c) => c == '_' || char.IsLetterOrDigit(c);
	}
}
