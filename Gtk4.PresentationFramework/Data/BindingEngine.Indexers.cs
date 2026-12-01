using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace System.Windows.Data;

/// <summary>
/// Indexed path steps, as WPF has them: <c>Strings[Cockpit]</c>, <c>Items[0]</c>, <c>[2]</c>, <c>Grid[1,2]</c>. An
/// argument converts to the indexer's parameter type (an <see cref="object"/> parameter takes the text, as in WPF);
/// a <c>(type)</c> prefix is ignored. A missing key or index resolves to nothing instead of throwing.
/// </summary>
internal static partial class BindingEngine
{
	/// <summary>Whether <paramref name="step"/> indexes (<c>Name[...]</c> or <c>[...]</c>).</summary>
	internal static bool IsIndexedStep(string step) => step.Length > 0 && step[0] != '(' && step.IndexOf('[') >= 0;

	/// <summary>The property an indexed step indexes (empty for <c>[...]</c>, which indexes the owner itself).</summary>
	internal static string IndexedStepHead(string step) => step.Substring(0, step.IndexOf('['));

	static bool TryGetIndexed(object owner, string step, List<ICollectionView>? views, out object? value)
	{
		value = null;
		string head = IndexedStepHead(step);
		object? current = owner;
		if (head.Length > 0 && !TryGetMember(owner, head, views, out current)) return false;
		var groups = IndexArguments(step.Substring(head.Length));
		if (groups == null) return false;
		foreach (var args in groups)
			if (current == null || !TryIndex(current, args, out current)) return false;
		value = current;
		return true;
	}

	// "[a][b, c]" -> [["a"], ["b", "c"]]; null when the brackets do not pair up.
	static List<string[]>? IndexArguments(string text)
	{
		var groups = new List<string[]>();
		int i = 0;
		while (i < text.Length)
		{
			if (text[i] != '[') return null;
			int close = text.IndexOf(']', i + 1);
			if (close < 0) return null;
			groups.Add(text.Substring(i + 1, close - i - 1).Split(',').Select(Argument).ToArray());
			i = close + 1;
		}
		return groups.Count > 0 ? groups : null;
	}

	static string Argument(string raw)
	{
		string arg = raw.Trim();
		if (arg.StartsWith("(", StringComparison.Ordinal) && arg.IndexOf(')') is int end and > 0)
			arg = arg.Substring(end + 1).Trim();
		return arg;
	}

	internal static bool TryIndex(object target, string[] args, out object? value)
	{
		value = null;
		if (target is Array array)
		{
			var indices = new int[args.Length];
			for (int i = 0; i < args.Length; i++)
				if (!int.TryParse(args[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out indices[i]))
					return false;
			if (array.Rank != indices.Length) return false;
			for (int d = 0; d < indices.Length; d++)
				if (indices[d] < array.GetLowerBound(d) || indices[d] > array.GetUpperBound(d)) return false;
			value = array.GetValue(indices);
			return true;
		}
		// Typed parameters first: "0" on an IList is an int index, an object parameter takes the text as is.
		var indexers = target.GetType().GetProperties(Members)
			.Where(p => p.CanRead && p.GetIndexParameters().Length == args.Length)
			.OrderBy(p => p.GetIndexParameters().Count(q => q.ParameterType == typeof(object)));
		foreach (var indexer in indexers)
		{
			if (!TryConvertArguments(indexer.GetIndexParameters(), args, out var converted)) continue;
			try
			{
				value = indexer.GetValue(target, converted);
				return true;
			}
			catch (TargetInvocationException ex) when (ex.InnerException is ArgumentException or KeyNotFoundException
				or IndexOutOfRangeException)
			{
				return false;
			}
		}
		return false;
	}

	static bool TryConvertArguments(ParameterInfo[] parameters, string[] args, out object?[] converted)
	{
		converted = new object?[args.Length];
		for (int i = 0; i < args.Length; i++)
		{
			var type = parameters[i].ParameterType;
			if (type == typeof(string) || type == typeof(object))
			{
				converted[i] = args[i];
				continue;
			}
			try
			{
				var converter = TypeDescriptor.GetConverter(type);
				if (!converter.CanConvertFrom(typeof(string))) return false;
				converted[i] = converter.ConvertFromInvariantString(args[i]);
			}
			catch (Exception ex) when (ex is FormatException or NotSupportedException or ArgumentException)
			{
				return false;
			}
		}
		return true;
	}
}
