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
		readonly bool _noRelocation;

		public SourceRewriter(NamespaceMap map)
		{
			_map = map;
		}

		SourceRewriter(NamespaceMap map, bool noRelocation)
		{
			_map = map;
			_noRelocation = noRelocation;
		}

		/// <summary>The number of names rewritten by the last call.</summary>
		public int Rewrites { get; private set; }

		/// <summary>
		/// Complete mapped files for the declarations of the last call that move to another UWP namespace than their
		/// namespace maps to (a type entry of the map), each already rewritten, with the same line numbers.
		/// </summary>
		public IReadOnlyList<string> Relocated => _relocated;

		readonly List<string> _relocated = new List<string>();

		public string Rewrite(string source, string originalPath)
		{
			Rewrites = 0;
			_relocated.Clear();
			int nsNameStart = 0;
			int nsNameEnd = 0;
			int nsEnd = 0;
			string? nsUsings = null;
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
			string currentType = "";
			string currentTypeName = "";
			bool ctorDummy = false;
			bool inInterface = false;
			var edits = new List<KeyValuePair<int, string>>();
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
					if (!inEnum && (_map.DropNames.Count > 0 || _map.HasHidden) && TryFindMemberEnd(source, i, out int memberEnd, out int signatureEnd))
					{
						bool hidden = _map.HasHidden && currentType.Length > 0
							&& _map.IsHidden(currentType + "." + MemberName(source, i, signatureEnd));
						if (hidden && !inInterface)
						{
							edits.Clear();
							int pub = FindPublic(source, i, signatureEnd);
							if (pub >= 0)
							{
								edits.Add(new KeyValuePair<int, string>(pub, "public"));
								edits.AddRange(FindAccessorInternals(source, i, memberEnd));
							}
						}
						if ((_map.DropNames.Count > 0 && MentionsAny(source, i, signatureEnd, _map.DropNames)) || (hidden && inInterface))
						{
							int newlines = 0;
							for (int k = boundarySource; k < memberEnd; k++)
								if (source[k] == '\n')
									newlines++;
							sb.Length = boundaryOut;
							edits.Clear();
							// A dropped constructor must not leave an implicit public one behind.
							if (!inInterface && !ctorDummy && currentTypeName.Length > 0 && MemberName(source, i, signatureEnd) == currentTypeName
								&& !IsStaticMember(source, i, signatureEnd))
							{
								ctorDummy = true;
								sb.Append(" internal ").Append(currentTypeName).Append("(global::Gtk4.Uwp.DroppedConstructor _) { }");
							}
							sb.Append((char)10, newlines);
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
				if (edits.Count > 0 && i == edits[0].Key)
				{
					// A member the real UWP type does not have stays usable inside the assembly.
					string word = edits[0].Value;
					edits.RemoveAt(0);
					sb.Append(word == "public" ? "internal" : "");
					i += word.Length;
					lastWord = "";
					continue;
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
						string relocationTarget = "";
						bool relocate = false;
						bool declared = TryFindDeclaration(source, i, keyword, out string name, out int declEnd, out int headerEnd);
						if (declared
							&& ((relocate = nsEnd > 0 && !_noRelocation && _map.TryGetRelocation(ns + "." + name, out relocationTarget))
								|| _map.IsWinUIOnly(ns + "." + name)
								|| (_map.DropNames.Count > 0 && MentionsAny(source, source.IndexOf(name, i + keyword.Length, StringComparison.Ordinal) + name.Length, headerEnd, _map.DropNames))))
						{
							if (relocate)
								_relocated.Add(BuildRelocated(source, originalPath, nsNameStart, nsNameEnd, nsEnd, ns, relocationTarget, boundarySource, declEnd));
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
						if (declared && keyword == "class" && _map.HasHidden && _map.IsSealed(_map.MapName(ns + "." + name) ?? ns + "." + name))
						{
							// The real UWP class is sealed; the shared WinUI one is not.
							string modifiers = source.Substring(boundarySource, i - boundarySource);
							if (modifiers.IndexOf("sealed", StringComparison.Ordinal) < 0 && modifiers.IndexOf("static", StringComparison.Ordinal) < 0
								&& modifiers.IndexOf("abstract", StringComparison.Ordinal) < 0)
							{
								if (sb.Length >= 8 && sb.ToString(sb.Length - 8, 8) == "partial ")
									sb.Length -= 8;
								else
									sb.Append(' ');
								sb.Append("sealed ");
								if (modifiers.IndexOf("partial", StringComparison.Ordinal) >= 0)
									sb.Append("partial ");
							}
						}
						if (name.Length > 0 && keyword != "delegate")
						{
							currentType = ns + "." + name;
							currentTypeName = name;
							ctorDummy = false;
							currentType = _map.MapName(currentType) ?? currentType;
						}
					}
					string before = lastWord;
					int next = ReadChain(source, i, sb, ref lastWord, ref pendingUsings);
					if (before == "namespace")
					{
						pendingNamespace = source.Substring(i, next - i).Replace("global::", "");
						nsNameStart = i;
						nsNameEnd = next;
					}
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
							nsEnd = i + 1;
							nsUsings = RelocationUsings(pendingNamespace);
							pendingNamespace = null;
							boundaryOut = sb.Length + 1;
							boundarySource = i + 1;
						}
						else if (opensType)
						{
							typeBodyDepth = depth;
							inEnum = lastTopKeyword == "enum";
							inInterface = lastTopKeyword == "interface";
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
							inInterface = false;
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
							nsEnd = i + 1;
							nsUsings = RelocationUsings(pendingNamespace);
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
							sb.Append(" using ").Append(Qualify(extra)).Append(';');
						pendingUsings = null;
						boundaryOut = sb.Length;
						i++;
						continue;
					}
					sb.Append(c);
					i++;
					if (nsUsings != null)
					{
						sb.Append(nsUsings);
						nsUsings = null;
						boundaryOut = sb.Length;
					}
				}
			}
			return sb.ToString();
		}

		/// <summary>
		/// The name of the member starting at <paramref name="from"/>: the last identifier before the parameter list,
		/// the accessor block, the initializer or the end of a field.
		/// </summary>
		static string MemberName(string s, int from, int to)
		{
			string last = "";
			int nest = 0;
			int angle = 0;
			int i = from;
			while (i < to)
			{
				int skipped = SkipNonCode(s, i);
				if (skipped != i)
				{
					i = skipped;
					continue;
				}
				char c = s[i];
				if (c == '[' && nest == 0 && last == "this")
					return last;
				if (c == '(' && nest == 0 && angle == 0 && last.Length > 0)
					return last;
				if (c == '(' || c == '[')
					nest++;
				else if (c == ')' || c == ']')
					nest--;
				else if (nest == 0 && c == '<')
					angle++;
				else if (nest == 0 && c == '>' && angle > 0 && !(i > 0 && s[i - 1] == '='))
					angle--;
				else if (nest == 0 && angle == 0 && (c == '{' || c == ';' || c == '='))
					return last;
				else if (nest == 0 && angle == 0 && IsIdentStart(c))
				{
					int e = i;
					while (e < to && IsIdentPart(s[e]))
						e++;
					last = s.Substring(i, e - i);
					i = e;
					continue;
				}
				i++;
			}
			return last;
		}

		/// <summary>The index of the access modifier <c>public</c> of the member, or -1.</summary>
		static int FindPublic(string s, int from, int to)
		{
			int nest = 0;
			int i = from;
			while (i < to)
			{
				int skipped = SkipNonCode(s, i);
				if (skipped != i)
				{
					i = skipped;
					continue;
				}
				char c = s[i];
				if (c == '(' || c == '[' || c == '<')
					nest++;
				else if (c == ')' || c == ']' || c == '>')
					nest--;
				else if (nest == 0 && IsIdentStart(c) && (i == 0 || !IsIdentPart(s[i - 1])))
				{
					int e = i;
					while (e < to && IsIdentPart(s[e]))
						e++;
					string word = s.Substring(i, e - i);
					if (word == "public")
						return i;
					if (word == "protected" || word == "internal" || word == "private")
						return -1;
					i = e;
					continue;
				}
				i++;
			}
			return -1;
		}

		/// <summary>The accessor modifiers <c>internal</c> of an accessor block: they would not be more restrictive.</summary>
		static List<KeyValuePair<int, string>> FindAccessorInternals(string s, int from, int to)
		{
			var result = new List<KeyValuePair<int, string>>();
			int i = from;
			while (i < to)
			{
				int skipped = SkipNonCode(s, i);
				if (skipped != i)
				{
					i = skipped;
					continue;
				}
				if (IsIdentStart(s[i]) && (i == 0 || !IsIdentPart(s[i - 1])))
				{
					int e = i;
					while (e < to && IsIdentPart(s[e]))
						e++;
					if (e - i == 8 && string.CompareOrdinal(s, i, "internal", 0, 8) == 0)
					{
						int next = SkipSpace(s, e);
						if (string.CompareOrdinal(s, next, "get", 0, 3) == 0 || string.CompareOrdinal(s, next, "set", 0, 3) == 0
							|| string.CompareOrdinal(s, next, "init", 0, 4) == 0)
							result.Add(new KeyValuePair<int, string>(i, "internal"));
					}
					i = e;
					continue;
				}
				i++;
			}
			return result;
		}

		static bool IsStaticMember(string s, int from, int to)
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
				if (s[i] == '(')
					return false;
				if (IsIdentStart(s[i]) && (i == 0 || !IsIdentPart(s[i - 1])))
				{
					int e = i;
					while (e < to && IsIdentPart(s[e]))
						e++;
					if (s.Substring(i, e - i) == "static")
						return true;
					i = e;
					continue;
				}
				i++;
			}
			return false;
		}

		// The using directives a namespace needs for the types that were relocated out of it (on the namespace line).
		string? RelocationUsings(string ns)
		{
			var targets = _map.RelocationTargets(ns);
			if (targets.Count == 0)
				return null;
			var text = new StringBuilder();
			foreach (string target in targets)
				text.Append(" using ").Append(Qualify(target)).Append(';');
			return text.ToString();
		}

		// A whole file holding only the declaration source[declStart..declEnd] in the namespace `target`, imported from
		// the namespace it was declared in; every other line is blank, so line numbers stay.
		string BuildRelocated(string source, string path, int nameStart, int nameEnd, int nsEnd, string ns, string target, int declStart, int declEnd)
		{
			var synth = new StringBuilder();
			synth.Append(source, 0, nameStart).Append(target).Append(source, nameEnd, nsEnd - nameEnd);
			// The original namespace and its parents were all in scope for the declaration.
			for (string parent = ns; parent.Length > 0 && parent != "Microsoft";)
			{
				synth.Append(" using ").Append(parent).Append(';');
				int dot = parent.LastIndexOf('.');
				parent = dot < 0 ? "" : parent.Substring(0, dot);
			}
			if (target == "Microsoft.UI.Xaml" || target.StartsWith("Microsoft.UI.Xaml.", StringComparison.Ordinal))
			{
				string slice = source.Substring(declStart, declEnd - declStart);
				foreach (string segment in _map.RelativeSegments)
				{
					if (System.Text.RegularExpressions.Regex.IsMatch(slice, @"(?<![\w.])" + segment + @"\."))
						synth.Append(" using ").Append(segment).Append(" = global::").Append(_map.MapName("Microsoft.UI.Xaml." + segment)).Append(';');
				}
			}
			foreach (string shadow in _map.ShadowTypes)
			{
				int sdot = shadow.LastIndexOf('.');
				string? mappedShadow = _map.MapName(shadow);
				if (mappedShadow != null && !_map.IsWinUIOnly(shadow) && mappedShadow != shadow && target.StartsWith(shadow.Substring(0, sdot) + ".", StringComparison.Ordinal))
					synth.Append(" using ").Append(shadow.Substring(sdot + 1)).Append(" = global::").Append(mappedShadow).Append(';');
			}
			foreach (string twin in _map.TwinKeepTypes)
			{
				// A kept type shares its simple name with the in-box type of the namespace imported next to it.
				string aliasTarget = _map.MapName(twin) ?? twin;
				if (aliasTarget.Substring(0, aliasTarget.LastIndexOf('.')) != target)
					synth.Append(" using ").Append(twin.Substring(twin.LastIndexOf('.') + 1)).Append(" = global::").Append(aliasTarget).Append(';');
			}
			AppendBlankKeeping(synth, source, nsEnd, declStart, OpeningDirectives(source, nsEnd, declStart, declEnd));
			synth.Append(source, declStart, declEnd - declStart);
			if (source[nsEnd - 1] == '{')
			{
				int last = source.LastIndexOf('}');
				AppendBlank(synth, source, declEnd, last);
				synth.Append('}');
				AppendBlank(synth, source, last + 1, source.Length);
			}
			else
			{
				AppendBlank(synth, source, declEnd, source.Length);
			}
			return new SourceRewriter(_map, true).Rewrite(synth.ToString(), path);
		}

		// The #if lines (line start indexes in [from, declStart)) whose #else/#endif lie inside the declaration slice.
		static HashSet<int> OpeningDirectives(string s, int from, int declStart, int declEnd)
		{
			var result = new HashSet<int>();
			int depth = 0;
			int outer = 0;
			bool elseSeen = false;
			int pos = declStart;
			while (pos < declEnd)
			{
				int eol = s.IndexOf('\n', pos);
				if (eol < 0 || eol > declEnd)
					eol = declEnd;
				string d = DirectiveOf(s, pos, eol);
				if (d == "if")
					depth++;
				else if (d == "endif")
				{
					if (depth > 0)
						depth--;
					else
						outer++;
				}
				else if ((d == "else" || d == "elif") && depth == 0)
					elseSeen = true;
				pos = eol + 1;
			}
			if (elseSeen && outer == 0)
				outer = 1;
			if (outer == 0)
				return result;
			// Walk the lines before the declaration upwards, matching #endif with #if.
			var starts = new List<int>();
			for (int p = from; p < declStart;)
			{
				starts.Add(p);
				int eol = s.IndexOf('\n', p);
				if (eol < 0)
					break;
				p = eol + 1;
			}
			int skip = 0;
			for (int k = starts.Count - 1; k >= 0 && outer > 0; k--)
			{
				int eol = s.IndexOf('\n', starts[k]);
				string d = DirectiveOf(s, starts[k], eol < 0 ? s.Length : eol);
				if (d == "endif")
					skip++;
				else if (d == "if")
				{
					if (skip > 0)
						skip--;
					else
					{
						result.Add(starts[k]);
						outer--;
					}
				}
			}
			return result;
		}

		static string DirectiveOf(string s, int from, int to)
		{
			int p = from;
			while (p < to && (s[p] == ' ' || s[p] == '	'))
				p++;
			if (p >= to || s[p] != '#')
				return "";
			p++;
			while (p < to && s[p] == ' ')
				p++;
			int e = p;
			while (e < to && char.IsLetter(s[e]))
				e++;
			return s.Substring(p, e - p);
		}

		// Blank lines (line numbers stay), except the listed directive lines, which are copied.
		static void AppendBlankKeeping(StringBuilder sb, string s, int from, int to, HashSet<int> keep)
		{
			if (keep.Count == 0)
			{
				AppendBlank(sb, s, from, to);
				return;
			}
			for (int p = from; p < to;)
			{
				int eol = s.IndexOf('\n', p);
				if (eol < 0 || eol >= to)
				{
					// The last line ends at the declaration slice, which starts with its line break.
					if (keep.Contains(p))
						sb.Append(s, p, to - p);
					break;
				}
				if (keep.Contains(p))
					sb.Append(s, p, eol - p);
				sb.Append('\n');
				p = eol + 1;
			}
		}

		static void AppendBlank(StringBuilder sb, string s, int from, int to)
		{
			for (int k = from; k < to; k++)
				if (s[k] == '\n')
					sb.Append('\n');
		}

		string Qualify(string name) => _map.KeepMode && name.StartsWith("Windows.", StringComparison.Ordinal) ? "global::" + name : name;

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
			if (lastWord == "namespace" && _map.KeepMode)
			{
				// WinUI 2 mode: the kept types are declared in their own Microsoft.UI.Xaml namespaces.
				sb.Append(prefix).Append(chain);
				lastWord = chain.IndexOf('.') < 0 ? chain : "";
				return end;
			}
			if (prefix.Length == 0 && chain.StartsWith("System.", StringComparison.Ordinal) && lastWord != "namespace" && lastWord != "using")
			{
				// Inside a Windows.* namespace a bare System.X would bind to Windows.System; keep it the BCL.
				prefix = "global::";
			}
			string? mapped = prefix.Length == 0 && chain.IndexOf('.') < 0 ? null : _map.MapName(chain);
			if (mapped != null && prefix.Length == 0 && _map.KeepMode && mapped.StartsWith("Windows.", StringComparison.Ordinal))
				prefix = "global::";
			if (mapped != null)
			{
				Rewrites++;
				sb.Append(prefix).Append(mapped);
				if (lastWord == "using" && NextIsSemicolon(s, end))
				{
					var extras = _map.ExtraUsings(chain);
					if (extras.Count > 0)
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

		/// <summary>
		/// Copies a string literal, rewriting the names inside it (as text) and inside the holes of an interpolated one
		/// (as code, so a nested string, char or comment in a hole is lexed and cannot end the literal early). Returns
		/// the index after it.
		/// </summary>
		int CopyString(string s, int start, StringBuilder sb)
		{
			int i = start;
			bool verbatim = false;
			int dollars = 0;
			while (s[i] != '"')
			{
				if (s[i] == '@')
					verbatim = true;
				else if (s[i] == '$')
					dollars++;
				i++;
			}
			int quotes = 0;
			while (i + quotes < s.Length && s[i + quotes] == '"')
				quotes++;
			sb.Append(s, start, i - start);
			bool raw = quotes >= 3;
			int e = i + (raw ? quotes : 1);
			sb.Append('"', raw ? quotes : 1);
			int segment = e;
			while (e < s.Length)
			{
				char c = s[e];
				if (raw)
				{
					if (c == '"' && IsRun(s, e, '"', quotes))
						break;
				}
				else if (verbatim)
				{
					if (c == '"')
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
					if (c == (char)92)
					{
						e += 2;
						continue;
					}
					if (c == '"')
						break;
				}
				if (dollars > 0 && c == '{')
				{
					int run = 0;
					while (e + run < s.Length && s[e + run] == '{')
						run++;
					int opening = raw ? dollars : 1;
					if (run < opening || (!raw && run % 2 == 0))
					{
						e += run;
						continue;
					}
					// The braces before the hole's own are literal text.
					int literal = raw ? run - dollars : run - 1;
					int holeStart = e + literal + opening;
					RewriteText(s, segment, e + literal, sb);
					sb.Append('{', opening);
					int close = CopyHole(s, holeStart, sb);
					segment = close;
					e = close;
					continue;
				}
				e++;
			}
			int bodyEnd = Math.Min(e, s.Length);
			RewriteText(s, segment, bodyEnd, sb);
			int after = raw ? Math.Min(bodyEnd + quotes, s.Length) : Math.Min(bodyEnd + 1, s.Length);
			if (after > bodyEnd)
				sb.Append(s, bodyEnd, after - bodyEnd);
			return after;
		}

		static bool IsRun(string s, int at, char c, int count)
		{
			for (int k = 0; k < count; k++)
				if (at + k >= s.Length || s[at + k] != c)
					return false;
			return true;
		}

		/// <summary>Copies the code of an interpolation hole up to its closing brace; returns that brace's index.</summary>
		int CopyHole(string s, int from, StringBuilder sb)
		{
			int i = from;
			int depth = 0;
			string lastWord = "";
			List<string>? pendingUsings = null;
			while (i < s.Length)
			{
				char c = s[i];
				if (c == '"' || ((c == '@' || c == '$') && IsStringStart(s, i)))
				{
					i = CopyString(s, i, sb);
				}
				else if (c == '\'')
				{
					int end = i + 1;
					while (end < s.Length && s[end] != '\'')
					{
						if (s[end] == (char)92)
							end++;
						end++;
					}
					end = Math.Min(end + 1, s.Length);
					sb.Append(s, i, end - i);
					i = end;
				}
				else if (c == '/' && i + 1 < s.Length && s[i + 1] == '*')
				{
					int end = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
					end = end < 0 ? s.Length : end + 2;
					sb.Append(s, i, end - i);
					i = end;
				}
				else if (IsIdentStart(c) && (i == 0 || (!IsIdentPart(s[i - 1]) && s[i - 1] != '.' && s[i - 1] != '@')))
				{
					i = ReadChain(s, i, sb, ref lastWord, ref pendingUsings);
				}
				else
				{
					if (c == '{')
					{
						depth++;
					}
					else if (c == '}')
					{
						if (depth == 0)
							return i;
						depth--;
					}
					sb.Append(c);
					i++;
				}
			}
			return s.Length;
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
