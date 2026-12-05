using System;
using System.Collections.Generic;
using System.Text;

namespace Microsoft.Windows.AppNotifications;

/// <summary>The <c>key=value;key=value</c> form of notification arguments, with <c>%</c>, <c>;</c> and <c>=</c> escaped.</summary>
static class NotificationArguments
{
	public static string Encode(IEnumerable<KeyValuePair<string, string>> pairs)
	{
		var text = new StringBuilder();
		foreach (var pair in pairs)
		{
			if (text.Length > 0)
				text.Append(';');
			text.Append(Escape(pair.Key));
			if (pair.Value != null)
				text.Append('=').Append(Escape(pair.Value));
		}
		return text.ToString();
	}

	public static IDictionary<string, string> Decode(string? text)
	{
		var result = new Dictionary<string, string>(StringComparer.Ordinal);
		if (string.IsNullOrEmpty(text))
			return result;
		foreach (var part in text!.Split(';'))
		{
			if (part.Length == 0)
				continue;
			int equals = part.IndexOf('=');
			string key = Unescape(equals < 0 ? part : part.Substring(0, equals));
			result[key] = equals < 0 ? string.Empty : Unescape(part.Substring(equals + 1));
		}
		return result;
	}

	static string Escape(string value) =>
		value.Replace("%", "%25").Replace(";", "%3B").Replace("=", "%3D");

	static string Unescape(string value) =>
		value.Replace("%3D", "=").Replace("%3B", ";").Replace("%25", "%");
}
