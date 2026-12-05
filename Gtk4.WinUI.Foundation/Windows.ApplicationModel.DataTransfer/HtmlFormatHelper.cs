using System;
using System.Globalization;
using System.Text;

namespace Windows.ApplicationModel.DataTransfer;

/// <summary>
/// Wraps an HTML fragment in the clipboard HTML format (version 1.0: a header of byte offsets, then the HTML with
/// StartFragment and EndFragment comments) and takes the fragment back out. The offsets count UTF-8 bytes, as the
/// format requires.
/// </summary>
public sealed class HtmlFormatHelper
{
	const string Prefix = "<html>\r\n<body>\r\n<!--StartFragment-->";
	const string Suffix = "<!--EndFragment-->\r\n</body>\r\n</html>";
	const string HeaderTemplate =
		"Version:1.0\r\nStartHTML:{0}\r\nEndHTML:{1}\r\nStartFragment:{2}\r\nEndFragment:{3}\r\n";

	HtmlFormatHelper()
	{
	}

	/// <summary>The clipboard HTML format of <paramref name="htmlFragment"/>.</summary>
	public static string CreateHtmlFormat(string htmlFragment)
	{
		if (htmlFragment == null) throw new ArgumentNullException(nameof(htmlFragment));
		int headerLength = Encoding.UTF8.GetByteCount(string.Format(
			CultureInfo.InvariantCulture, HeaderTemplate, Number(0), Number(0), Number(0), Number(0)));
		int fragmentLength = Encoding.UTF8.GetByteCount(htmlFragment);
		int startHtml = headerLength;
		int startFragment = startHtml + Encoding.UTF8.GetByteCount(Prefix);
		int endFragment = startFragment + fragmentLength;
		int endHtml = endFragment + Encoding.UTF8.GetByteCount(Suffix);
		return string.Format(CultureInfo.InvariantCulture, HeaderTemplate,
			Number(startHtml), Number(endHtml), Number(startFragment), Number(endFragment))
			+ Prefix + htmlFragment + Suffix;
	}

	/// <summary>
	/// The fragment of a clipboard HTML string: the text between the StartFragment and EndFragment offsets of its
	/// header, or, without them, between its StartFragment and EndFragment comments.
	/// </summary>
	public static string GetStaticFragment(string htmlFormat)
	{
		if (htmlFormat == null) throw new ArgumentNullException(nameof(htmlFormat));
		var bytes = Encoding.UTF8.GetBytes(htmlFormat);
		if (Offset(htmlFormat, "StartFragment:") is int start && Offset(htmlFormat, "EndFragment:") is int end
			&& start >= 0 && end >= start && end <= bytes.Length)
			return Encoding.UTF8.GetString(bytes, start, end - start);
		const string startMark = "<!--StartFragment-->";
		const string endMark = "<!--EndFragment-->";
		int from = htmlFormat.IndexOf(startMark, StringComparison.Ordinal);
		int to = htmlFormat.IndexOf(endMark, StringComparison.Ordinal);
		if (from >= 0 && to > from)
			return htmlFormat.Substring(from + startMark.Length, to - from - startMark.Length);
		throw new ArgumentException("The string is not in the clipboard HTML format.", nameof(htmlFormat));
	}

	static string Number(int value) => value.ToString("D10", CultureInfo.InvariantCulture);

	static int? Offset(string text, string name)
	{
		int at = text.IndexOf(name, StringComparison.Ordinal);
		if (at < 0)
			return null;
		int from = at + name.Length;
		int to = from;
		while (to < text.Length && char.IsDigit(text[to]))
			to++;
		return to > from && int.TryParse(text.Substring(from, to - from), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
			? value : (int?)null;
	}
}
