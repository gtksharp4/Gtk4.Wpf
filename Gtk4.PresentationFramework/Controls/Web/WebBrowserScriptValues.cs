using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace System.Windows.Controls;

/// <summary>Conversions between CLR values and the JSON the engines exchange with page script.</summary>
internal static class WebBrowserScriptValues
{
	/// <summary>The JavaScript literal for a script argument.</summary>
	public static string Encode(object? arg)
	{
		switch (arg)
		{
			case WebBrowserScriptObject:
				throw new ArgumentException("A document element cannot be passed as a script argument.", nameof(arg));
			case null:
			case DBNull:
				return "null";
			case bool b:
				return b ? "true" : "false";
			case string s:
				return Web.Engines.WebViewBridge.QuoteJs(s);
			case char c:
				return Web.Engines.WebViewBridge.QuoteJs(c.ToString());
			case double d when double.IsNaN(d) || double.IsInfinity(d):
				return double.IsNaN(d) ? "NaN" : d > 0 ? "Infinity" : "-Infinity";
			case float f when float.IsNaN(f) || float.IsInfinity(f):
				return float.IsNaN(f) ? "NaN" : f > 0 ? "Infinity" : "-Infinity";
			case IFormattable n when arg is int or uint or long or ulong or short or ushort or byte or sbyte
				or double or float or decimal:
				return n.ToString(null, CultureInfo.InvariantCulture);
			case DateTime dt:
				return "new Date(" + new DateTimeOffset(dt.ToUniversalTime()).ToUnixTimeMilliseconds()
					.ToString(CultureInfo.InvariantCulture) + ")";
		}
		try
		{
			return JsonSerializer.Serialize(arg, arg.GetType());
		}
		catch (Exception)
		{
			return Web.Engines.WebViewBridge.QuoteJs(arg.ToString() ?? string.Empty);
		}
	}

	/// <summary>
	/// Converts a JSON value: null, string, bool, int (an integral number in range, as a COM VT_I4) or double,
	/// <c>object[]</c> for an array, <c>Dictionary&lt;string, object?&gt;</c> for an object.
	/// </summary>
	public static object? FromJson(string json)
	{
		using var document = JsonDocument.Parse(json);
		return FromElement(document.RootElement);
	}

	public static object? FromElement(JsonElement element)
	{
		switch (element.ValueKind)
		{
			case JsonValueKind.String:
				return element.GetString();
			case JsonValueKind.True:
				return true;
			case JsonValueKind.False:
				return false;
			case JsonValueKind.Number:
				if (element.TryGetInt32(out int i))
					return i;
				return element.GetDouble();
			case JsonValueKind.Array:
				var list = new List<object?>();
				foreach (var item in element.EnumerateArray())
					list.Add(FromElement(item));
				return list.ToArray();
			case JsonValueKind.Object:
				var map = new Dictionary<string, object?>();
				foreach (var property in element.EnumerateObject())
					map[property.Name] = FromElement(property.Value);
				return map;
			default:
				return null;
		}
	}

	/// <summary>A string for the DOM helper: strings as they are, <c>null</c> for null, other values as JSON text.</summary>
	public static string? ToDisplayString(string? json)
	{
		if (json == null)
			return null;
		using var document = JsonDocument.Parse(json);
		var root = document.RootElement;
		return root.ValueKind switch
		{
			JsonValueKind.Null or JsonValueKind.Undefined => null,
			JsonValueKind.String => root.GetString(),
			_ => root.GetRawText(),
		};
	}
}
