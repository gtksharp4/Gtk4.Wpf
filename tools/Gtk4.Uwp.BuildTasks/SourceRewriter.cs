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
			// Top-level tracking, to drop the declarations of types that do not exist in UWP.
			int depth = 0;
			string? fileNamespace = null;
			string? pendingNamespace = null;
			var blockNamespaces = new Stack<KeyValuePair<string, int>>();
			int boundaryOut = sb.Length;
			int boundarySource = 0;
			bool lineStart = true;
			int typeBodyDepth = 0;
			bool inEnum = false;
			string? lastTopKeyword = null;
			bool memberFresh = false;
			int nextMemberAt = 0;
			while (i < n)
			{
				if (nextMemberAt > 0 && i >= nextMemberAt && depth == typeBodyDepth)
				{
					nextMemberAt = 0;
					memberFresh = true;
					boundaryOut = sb.Length;
					boundarySource = i;
				}
				char c = source[i];
				if (c == '\n')
				{
					lineStart = true;
					sb.Append(c);
					i++;
					continue;
				}
				if (lineStart && c == '#')
				{
					int end = source.IndexOf('\n', i);
					if (end < 0)
						end = n;
					sb.Append(source, i, end - i);
					i = end;
					boundaryOut = sb.Length;
					boundarySource = i;
					continue;
				}
				if (c != ' ' && c != '\t' && c != '\r')
					lineStart = false;
				if (memberFresh && typeBodyDepth > 0 && depth == typeBodyDepth && !char.IsWhiteSpace(c) && c != '}'
					&& !(c == '/' && i + 1 < n && (source[i + 1] == '/' || source[i + 1] == '*')))
				{
					memberFresh = false;
					if (!inEnum && _map.DropNames.Count > 0 && TryFindMemberEnd(source, i, out int memberEnd, out int signatureEnd))
					{
						if (MentionsAny(source, i, signatureEnd, _map.DropNames))
						{
							int newlines = 0;
							for (int k = boundarySource; k < memberEnd; k++)
								if (source[k] == '\n')
									newlines++;
							sb.Length = boundaryOut;
							sb.Append('\n', newlines);
							i = memberEnd;
							boundaryOut = sb.Length;
							boundarySource = i;
							memberFresh = true;
							lastWord = "";
							continue;
						}
						nextMemberAt = memberEnd;
					}
				}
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
					int topDepth = blockNamespaces.Count > 0 ? blockNamespaces.Peek().Value : 0;
					if (depth == topDepth && IsTypeKeywordAt(source, i, out string keyword) && !PreviousIs(source, i, ':', ','))
					{
						string ns = fileNamespace ?? (blockNamespaces.Count > 0 ? blockNamespaces.Peek().Key : "");
						if (keyword != "delegate")
							lastTopKeyword = keyword;
						if (TryFindDeclaration(source, i, keyword, out string name, out int declEnd, out int headerEnd)
							&& (_map.IsWinUIOnly(ns + "." + name)
								|| (_map.DropNames.Count > 0 && MentionsAny(source, source.IndexOf(name, i + keyword.Length, StringComparison.Ordinal) + name.Length, headerEnd, _map.DropNames))))
						{
							int newlines = 0;
							for (int k = boundarySource; k < declEnd; k++)
								if (source[k] == '\n')
									newlines++;
							sb.Length = boundaryOut;
							sb.Append('\n', newlines);
							i = declEnd;
							boundaryOut = sb.Length;
							boundarySource = i;
							lastWord = "";
							lastTopKeyword = null;
							continue;
						}
					}
					string before = lastWord;
					int next = ReadChain(source, i, sb, ref lastWord, ref pendingUsings);
					if (before == "namespace")
						pendingNamespace = source.Substring(i, next - i).Replace("global::", "");
					i = next;
				}
				else
				{
					if (c == '{')
					{
						int topDepth = blockNamespaces.Count > 0 ? blockNamespaces.Peek().Value : 0;
						bool opensType = depth == topDepth && pendingNamespace == null && lastTopKeyword != null;
						depth++;
						if (pendingNamespace != null)
						{
							blockNamespaces.Push(new KeyValuePair<string, int>(pendingNamespace, depth));
							pendingNamespace = null;
							boundaryOut = sb.Length + 1;
							boundarySource = i + 1;
						}
						else if (opensType)
						{
							typeBodyDepth = depth;
							inEnum = lastTopKeyword == "enum";
							lastTopKeyword = null;
							memberFresh = true;
							boundaryOut = sb.Length + 1;
							boundarySource = i + 1;
						}
					}
					else if (c == '}')
					{
						depth--;
						int topDepth = blockNamespaces.Count > 0 ? blockNamespaces.Peek().Value : 0;
						if (typeBodyDepth > 0 && depth < typeBodyDepth)
						{
							typeBodyDepth = 0;
							inEnum = false;
							memberFresh = false;
						}
						if (blockNamespaces.Count > 0 && depth < topDepth)
							blockNamespaces.Pop();
						else if (depth == topDepth)
						{
							boundaryOut = sb.Length + 1;
							boundarySource = i + 1;
						}
					}
					else if (c == ';')
					{
						int topDepth = blockNamespaces.Count > 0 ? blockNamespaces.Peek().Value : 0;
						if (pendingNamespace != null)
						{
							fileNamespace = pendingNamespace;
							pendingNamespace = null;
						}
						if (depth == topDepth)
						{
							lastTopKeyword = null;
							boundaryOut = sb.Length + 1;
							boundarySource = i + 1;
						}
					}
					if (c == ';' && pendingUsings != null)
					{
						sb.Append(';');
						foreach (var extra in pendingUsings)
							sb.Append(" using ").Append(extra).Append(';');
						pendingUsings = null;
						boundaryOut = sb.Length;
						i++;
						continue;
					}
					sb.Append(c);
					i++;
				}
			}
			return sb.ToString();
		}

		static readonly string[] TypeKeywords = { "class", "struct", "enum", "interface", "delegate", "record" };

		static bool IsTypeKeywordAt(string s, int i, out string keyword)
		{
			foreach (string k in TypeKeywords)
			{
				if (string.CompareOrdinal(s, i, k, 0, k.Length) == 0 && i + k.Length < s.Length && !IsIdentPart(s[i + k.Length]))
				{
					keyword = k;
					return true;
				}
			}
			keyword = "";
			return false;
		}

		static bool PreviousIs(string s, int i, char a, char b)
		{
			int j = i - 1;
			while (j >= 0 && char.IsWhiteSpace(s[j]))
				j--;
			return j >= 0 && (s[j] == a || s[j] == b);
		}

		/// <summary>Finds the name and the end of the type declaration whose keyword is at <paramref name="at"/>.</summary>
		static bool TryFindDeclaration(string s, int at, string keyword, out string name, out int end, out int headerEnd)
		{
			name = "";
			end = at;
			headerEnd = at;
			int p = at + keyword.Length;
			if (keyword == "record")
			{
				p = SkipSpace(s, p);
				if (string.CompareOrdinal(s, p, "struct", 0, 6) == 0)
					p += 6;
				else if (string.CompareOrdinal(s, p, "class", 0, 5) == 0)
					p += 5;
			}
			if (keyword == "delegate")
			{
				int paren = FindCode(s, p, '(');
				if (paren < 0)
					return false;
				int q = paren - 1;
				while (q >= 0 && char.IsWhiteSpace(s[q]))
					q--;
				if (q >= 0 && s[q] == '>')
				{
					int angle = 0;
					for (; q >= 0; q--)
					{
						if (s[q] == '>')
							angle++;
						else if (s[q] == '<' && --angle == 0)
						{
							q--;
							break;
						}
					}
				}
				int nameEnd = q + 1;
				while (q >= 0 && IsIdentPart(s[q]))
					q--;
				name = s.Substring(q + 1, nameEnd - q - 1);
				int semi = FindCode(s, paren, ';');
				if (semi < 0 || name.Length == 0)
					return false;
				end = semi + 1;
				headerEnd = semi;
				return true;
			}
			p = SkipSpace(s, p);
			int nameStart = p;
			while (p < s.Length && IsIdentPart(s[p]))
				p++;
			name = s.Substring(nameStart, p - nameStart);
			if (name.Length == 0)
				return false;
			int open = FindCode(s, p, '{');
			int semicolon = FindCode(s, p, ';');
			headerEnd = open >= 0 && (semicolon < 0 || open < semicolon) ? open : (semicolon >= 0 ? semicolon : p);
			if (open < 0 || (semicolon >= 0 && semicolon < open))
			{
				if (semicolon < 0)
					return false;
				end = semicolon + 1;
				return true;
			}
			int close = FindMatchingBrace(s, open);
			if (close < 0)
				return false;
			end = close + 1;
			return true;
		}


		/// <summary>
		/// Finds the end of the member that starts at <paramref name="start"/> (a field, property, method, event,
		/// constructor or nested type) and the end of the part of it that names types: everything for a field or an
		/// expression-bodied member, the declaration before the body for a block-bodied one.
		/// </summary>
		static bool TryFindMemberEnd(string s, int start, out int end, out int signatureEnd)
		{
			end = start;
			signatureEnd = start;
			int paren = 0;
			int i = start;
			while (i < s.Length)
			{
				int skipped = SkipNonCode(s, i);
				if (skipped != i)
				{
					i = skipped;
					continue;
				}
				char c = s[i];
				if (c == '(' || c == '[')
					paren++;
				else if (c == ')' || c == ']')
					paren--;
				else if (paren == 0)
				{
					if (c == ';')
					{
						end = i + 1;
						signatureEnd = i;
						return true;
					}
					if (c == '}')
						return false;
					bool arrow = c == '=' && i + 1 < s.Length && s[i + 1] == '>';
					bool assign = c == '=' && !arrow && !(i + 1 < s.Length && s[i + 1] == '=')
						&& (i == 0 || "=!<>".IndexOf(s[i - 1]) < 0);
					if (arrow)
					{
						int arrowAt = i;
						bool ok = FindStatementEnd(s, i, out end, out _);
						signatureEnd = arrowAt;
						return ok;
					}
					if (assign)
						return FindStatementEnd(s, i, out end, out signatureEnd);
					if (c == '{')
					{
						int close = FindMatchingBrace(s, i);
						if (close < 0)
							return false;
						signatureEnd = i;
						int after = SkipSpace(s, close + 1);
						if (after < s.Length && s[after] == '=' && after + 1 < s.Length && s[after + 1] != '=')
							return FindStatementEnd(s, after, out end, out signatureEnd);
						end = close + 1;
						return true;
					}
				}
				i++;
			}
			return false;
		}

		/// <summary>The end of the statement from <paramref name="from"/>: the next ';' outside braces and parentheses.</summary>
		static bool FindStatementEnd(string s, int from, out int end, out int signatureEnd)
		{
			end = from;
			signatureEnd = from;
			int nesting = 0;
			int i = from;
			while (i < s.Length)
			{
				int skipped = SkipNonCode(s, i);
				if (skipped != i)
				{
					i = skipped;
					continue;
				}
				char c = s[i];
				if (c == '(' || c == '[' || c == '{')
					nesting++;
				else if (c == ')' || c == ']' || c == '}')
					nesting--;
				else if (c == ';' && nesting <= 0)
				{
					end = i + 1;
					signatureEnd = i;
					return true;
				}
				i++;
			}
			return false;
		}

		/// <summary>True when the text names (as a whole identifier) one of the removed types.</summary>
		static bool MentionsAny(string s, int from, int to, HashSet<string> names)
		{
			int i = from;
			while (i < to)
			{
				int skipped = SkipNonCode(s, i);
				if (skipped != i)
				{
					i = skipped;
					continue;
				}
				if (IsIdentStart(s[i]))
				{
					int e = i;
					while (e < to && IsIdentPart(s[e]))
						e++;
					if (names.Contains(s.Substring(i, e - i)))
						return true;
					i = e;
				}
				else
				{
					i++;
				}
			}
			return false;
		}

		static int SkipSpace(string s, int p)
		{
			while (p < s.Length && char.IsWhiteSpace(s[p]))
				p++;
			return p;
		}

		/// <summary>Skips a comment, string or char literal starting at <paramref name="i"/>; returns i when there is none.</summary>
		static int SkipNonCode(string s, int i)
		{
			char c = s[i];
			int n = s.Length;
			if (c == '/' && i + 1 < n && s[i + 1] == '/')
			{
				int e = s.IndexOf('\n', i);
				return e < 0 ? n : e;
			}
			if (c == '/' && i + 1 < n && s[i + 1] == '*')
			{
				int e = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
				return e < 0 ? n : e + 2;
			}
			if (c == '"' || ((c == '@' || c == '$') && IsStringStart(s, i)))
			{
				var scratch = new StringBuilder();
				return new SourceRewriter(new NamespaceMap()).CopyString(s, i, scratch);
			}
			if (c == '\'')
			{
				int e = i + 1;
				while (e < n && s[e] != '\'')
				{
					if (s[e] == (char)92)
						e++;
					e++;
				}
				return Math.Min(e + 1, n);
			}
			return i;
		}

		static int FindCode(string s, int from, char target)
		{
			int i = from;
			while (i < s.Length)
			{
				int skipped = SkipNonCode(s, i);
				if (skipped != i)
				{
					i = skipped;
					continue;
				}
				if (s[i] == target)
					return i;
				i++;
			}
			return -1;
		}

		static int FindMatchingBrace(string s, int open)
		{
			int depth = 0;
			int i = open;
			while (i < s.Length)
			{
				int skipped = SkipNonCode(s, i);
				if (skipped != i)
				{
					i = skipped;
					continue;
				}
				if (s[i] == '{')
					depth++;
				else if (s[i] == '}' && --depth == 0)
					return i;
				i++;
			}
			return -1;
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
			if (lastWord == "using" && NextIsSemicolon(s, end) && _map.IsWinUIOnlyNamespace(chain))
			{
				// A namespace without a UWP twin: the using stays (so the line count does) but names a harmless one.
				sb.Append(prefix).Append("System");
				lastWord = "";
				return end;
			}
			if (prefix.Length == 0 && chain.StartsWith("System.", StringComparison.Ordinal) && lastWord != "namespace" && lastWord != "using")
			{
				// Inside a Windows.* namespace a bare System.X would bind to Windows.System; keep it the BCL.
				prefix = "global::";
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
						if (s[e] == '"')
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
						if (s[e] == '"')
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
