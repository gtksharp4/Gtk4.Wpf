using System;
using System.Text;

namespace Microsoft.UI.Text;

[Flags]
public enum TextGetOptions
{
	None = 0,
	AdjustCrlf = 1,
	UseCrlf = 2,
	UseObjectText = 4,
	AllowFinalEop = 8,
	NoHidden = 32,
	IncludeNumbering = 64,
	FormatRtf = 8192,
	UseLf = 16777216,
}

[Flags]
public enum TextSetOptions
{
	None = 0,
	UnicodeBidi = 1,
	Unlink = 8,
	Unhide = 16,
	CheckTextLimit = 32,
	FormatRtf = 8192,
	ApplyRtfDocumentDefaults = 16384,
}

/// <summary>
/// The text of a <see cref="Microsoft.UI.Xaml.Controls.RichEditBox"/>. The box has no
/// undo; GetRange and Selection give ranges whose character and paragraph formats are kept per character (see
/// ITextCharacterFormat; the RTF read and written is still plain, its formatting is not). SetText gives the new text the
/// document defaults. Paragraphs are separated by CR as in the
/// real control (UseLf and UseCrlf choose the other separators); the final paragraph mark is omitted unless
/// AllowFinalEop is set. FormatRtf reads and writes a minimal RTF (plain paragraphs only; control words, groups and
/// formatting are dropped when reading; \'hh escapes are decoded as Latin-1, whatever the code page).
/// </summary>
public sealed partial class RichEditTextDocument
{
	readonly Func<string> _get;
	readonly Action<string> _set;

	internal RichEditTextDocument(Func<string> get, Action<string> set)
	{
		_get = get;
		_set = set;
	}

	public void GetText(TextGetOptions options, out string value)
	{
		string text = (_get() ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
		string eop = (options & TextGetOptions.UseLf) != 0 ? "\n"
			: (options & TextGetOptions.UseCrlf) != 0 ? "\r\n" : "\r";
		bool rtf = (options & TextGetOptions.FormatRtf) != 0;
		if (rtf)
		{
			value = ToRtf(text);
			return;
		}
		if ((options & TextGetOptions.AllowFinalEop) != 0 && text.Length > 0 && !text.EndsWith("\n"))
			text += "\n";
		value = text.Replace("\n", eop);
	}

	public void SetText(TextSetOptions options, string value)
	{
		value ??= string.Empty;
		if ((options & TextSetOptions.FormatRtf) != 0)
			value = FromRtf(value);
		_set(value.Replace("\r\n", "\n").Replace('\r', '\n'));
		ResetFormats();
	}

	/// <summary>Reads the text (plain UTF-8, or RTF with FormatRtf) from the current position of the stream to its end.</summary>
	public void LoadFromStream(TextSetOptions options, global::Windows.Storage.Streams.IRandomAccessStream value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		using var reader = new global::System.IO.StreamReader(
			global::System.IO.WindowsRuntimeStreamExtensions.AsStream(value), new UTF8Encoding(false), true, 1024, true);
		SetText(options, reader.ReadToEnd());
	}

	/// <summary>Writes the text (plain UTF-8 without a byte order mark, or RTF with FormatRtf) to the stream.</summary>
	public void SaveToStream(TextGetOptions options, global::Windows.Storage.Streams.IRandomAccessStream value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		GetText(options, out string text);
		var bytes = new UTF8Encoding(false).GetBytes(text);
		var stream = global::System.IO.WindowsRuntimeStreamExtensions.AsStream(value);
		stream.Write(bytes, 0, bytes.Length);
		stream.Flush();
	}

	/// <summary>Starts an undo group: until EndUndoGroup, the edits are undone together.</summary>
	public void BeginUndoGroup()
	{
		_host?.BeginUndoGroup();
	}

	/// <summary>Ends the undo group started by BeginUndoGroup.</summary>
	public void EndUndoGroup()
	{
		_host?.EndUndoGroup();
	}

	static string ToRtf(string text)
	{
		var rtf = new StringBuilder(@"{\rtf1\ansi\deff0 ");
		foreach (char c in text)
		{
			if (c == '\\' || c == '{' || c == '}') rtf.Append('\\').Append(c);
			else if (c == '\n') rtf.Append("\\par\r\n");
			else if (c > 126) rtf.Append("\\u").Append((short)c).Append('?');
			else rtf.Append(c);
		}
		return rtf.Append('}').ToString();
	}

	// A \'hh escape is one byte of the ANSI code page; the text is decoded as Latin-1 (the code page is not read).
	static bool TryHex(string rtf, int index, out char value)
	{
		value = '\0';
		if (index + 1 >= rtf.Length)
			return false;
		if (!int.TryParse(rtf.Substring(index, 2), global::System.Globalization.NumberStyles.AllowHexSpecifier,
			global::System.Globalization.CultureInfo.InvariantCulture, out int b))
			return false;
		value = (char)b;
		return true;
	}

	static string FromRtf(string rtf)
	{
		var text = new StringBuilder();
		int depth = 0, skipDepth = int.MaxValue;
		for (int i = 0; i < rtf.Length; i++)
		{
			char c = rtf[i];
			if (c == '{') depth++;
			else if (c == '}')
			{
				if (depth == skipDepth)
					skipDepth = int.MaxValue;
				depth--;
			}
			else if (c == '\\' && i + 1 < rtf.Length)
			{
				char n = rtf[++i];
				if (n == '\\' || n == '{' || n == '}')
				{
					if (depth < skipDepth)
						text.Append(n);
				}
				else if (n == '\'')
				{
					if (i + 2 < rtf.Length && TryHex(rtf, i + 1, out char decoded))
					{
						if (depth < skipDepth)
							text.Append(decoded);
						i += 2;
					}
				}
				else if (n == '*')
					skipDepth = Math.Min(skipDepth, depth);
				else if (char.IsLetter(n))
				{
					int start = i;
					while (i + 1 < rtf.Length && char.IsLetter(rtf[i + 1])) i++;
					string word = rtf.Substring(start, i - start + 1);
					int numStart = i + 1;
					if (i + 1 < rtf.Length && (rtf[i + 1] == '-' || char.IsDigit(rtf[i + 1]))) i++;
					while (i + 1 < rtf.Length && char.IsDigit(rtf[i + 1])) i++;
					string number = rtf.Substring(numStart, i - numStart + 1);
					if (i + 1 < rtf.Length && rtf[i + 1] == ' ') i++;
					if (word is "fonttbl" or "colortbl" or "stylesheet" or "info")
						skipDepth = Math.Min(skipDepth, depth);
					else if (depth < skipDepth && (word == "par" || word == "line"))
						text.Append('\n');
					else if (depth < skipDepth && word == "u" && short.TryParse(number, out var code))
					{
						text.Append((char)code);
						if (i + 4 < rtf.Length && rtf[i + 1] == '\\' && rtf[i + 2] == '\'' && TryHex(rtf, i + 3, out _))
							i += 4;
						else if (i + 1 < rtf.Length)
							i++;
					}
				}
			}
			else if (depth < skipDepth && c != '\r' && c != '\n')
				text.Append(c);
		}
		return text.ToString().TrimEnd('\n');
	}
}
