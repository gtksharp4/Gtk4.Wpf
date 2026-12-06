using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml.Data;

/// <summary>A parsed binding path: dotted properties and bracketed indexers (<c>Items[2].Name</c>).</summary>
sealed class BindingPath
{
	const BindingFlags Instance = BindingFlags.Public | BindingFlags.Instance;

	BindingPath(List<Segment> segments)
	{
		Segments = segments;
	}

	public IReadOnlyList<Segment> Segments { get; }

	public bool IsEmpty => Segments.Count == 0;

	public static BindingPath Parse(string? path)
	{
		var segments = new List<Segment>();
		if (string.IsNullOrWhiteSpace(path) || path!.Trim() == ".")
			return new BindingPath(segments);
		int i = 0;
		while (i < path.Length)
		{
			char c = path[i];
			if (c == '.')
			{
				i++;
			}
			else if (c == '[')
			{
				int close = path.IndexOf(']', i);
				if (close < 0)
					return Invalid();
				string text = path.Substring(i + 1, close - i - 1).Trim();
				text = text.Length >= 2 && (text[0] == '\'' || text[0] == '"') && text[text.Length - 1] == text[0]
					? text.Substring(1, text.Length - 2) : text;
				segments.Add(new Segment(null, text));
				i = close + 1;
			}
			else
			{
				int start = i;
				while (i < path.Length && path[i] != '.' && path[i] != '[')
					i++;
				string name = path.Substring(start, i - start).Trim();
				if (name.Length == 0 || name[0] == '(')
					return Invalid();
				segments.Add(new Segment(name, null));
			}
		}
		return new BindingPath(segments);

		static BindingPath Invalid() => new BindingPath(new List<Segment> { new Segment("?", null) });
	}

	/// <summary>One path step: a property name or an indexer key.</summary>
	public sealed class Segment
	{
		public Segment(string? name, string? index)
		{
			Name = name;
			Index = index;
		}

		public string? Name { get; }

		public string? Index { get; }

		public bool IsIndexer => Name == null;
	}

	public static bool TryRead(object owner, Segment segment, out object? value)
	{
		value = null;
		if (CustomPropertyAccess.TryRead(owner, segment, out value, out bool handled))
			return true;
		if (handled)
			return false;
		try
		{
			if (segment.IsIndexer)
				return TryReadIndexer(owner, segment.Index!, out value);
			var property = FindProperty(owner.GetType(), segment.Name!);
			if (property == null || property.GetMethod == null)
				return false;
			value = property.GetValue(owner);
			return true;
		}
		catch (TargetInvocationException)
		{
			return false;
		}
	}

	public static bool TryWrite(object owner, Segment segment, object? value, Func<Type, object?, object?> convert)
	{
		if (CustomPropertyAccess.TryWrite(owner, segment, value, convert, out bool handled))
			return true;
		if (handled)
			return false;
		if (segment.IsIndexer)
		{
			var indexer = FindIndexer(owner.GetType(), segment.Index!, out object? key);
			if (indexer?.SetMethod != null)
			{
				indexer.SetValue(owner, convert(indexer.PropertyType, value), new[] { key });
				return true;
			}
			if (owner is IList list && int.TryParse(segment.Index, NumberStyles.Integer, CultureInfo.InvariantCulture, out int at)
				&& at >= 0 && at < list.Count)
			{
				list[at] = value;
				return true;
			}
			return false;
		}
		var property = FindProperty(owner.GetType(), segment.Name!);
		if (property == null || property.SetMethod == null || !property.SetMethod.IsPublic)
			return false;
		property.SetValue(owner, convert(property.PropertyType, value));
		return true;
	}

	/// <summary>The CLR type a write to the segment must produce, or null when it is not writable.</summary>
	public static Type? WriteType(object owner, Segment segment)
	{
		if (CustomPropertyAccess.TryWriteType(owner, segment, out var customType, out bool handled))
			return customType;
		if (handled)
			return null;
		if (segment.IsIndexer)
		{
			var indexer = FindIndexer(owner.GetType(), segment.Index!, out _);
			return indexer?.SetMethod != null ? indexer.PropertyType : owner is IList ? typeof(object) : null;
		}
		var property = FindProperty(owner.GetType(), segment.Name!);
		return property?.SetMethod != null && property.SetMethod.IsPublic ? property.PropertyType : null;
	}

	static PropertyInfo? FindProperty(Type type, string name)
	{
		for (var t = type; t != null; t = t.BaseType)
		{
			var found = t.GetProperty(name, Instance | BindingFlags.DeclaredOnly, null, null, Type.EmptyTypes, null);
			if (found != null)
				return found;
		}
		return null;
	}

	static bool TryReadIndexer(object owner, string index, out object? value)
	{
		value = null;
		var indexer = FindIndexer(owner.GetType(), index, out object? key);
		if (indexer?.GetMethod != null)
		{
			value = indexer.GetValue(owner, new[] { key });
			return true;
		}
		if (owner is IList list && int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out int at)
			&& at >= 0 && at < list.Count)
		{
			value = list[at];
			return true;
		}
		return false;
	}

	static PropertyInfo? FindIndexer(Type type, string index, out object? key)
	{
		key = null;
		PropertyInfo? text = null;
		bool numeric = int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
		foreach (var property in type.GetProperties(Instance))
		{
			var parameters = property.GetIndexParameters();
			if (parameters.Length != 1)
				continue;
			var parameterType = parameters[0].ParameterType;
			if (parameterType == typeof(string))
				text ??= property;
			else if (numeric && parameterType.IsPrimitive)
			{
				key = Convert.ChangeType(index, parameterType, CultureInfo.InvariantCulture);
				return property;
			}
		}
		if (text != null)
			key = index;
		return text;
	}

	/// <summary>Converts a source or target value to <paramref name="type"/> the way a binding does.</summary>
	public static object? Coerce(Type type, object? value)
	{
		if (value == null)
			return type.IsValueType && Nullable.GetUnderlyingType(type) == null ? Activator.CreateInstance(type) : null;
		if (type.IsInstanceOfType(value))
			return value;
		if (type == typeof(string))
			return Convert.ToString(value, CultureInfo.CurrentCulture);
		return XamlBindingHelper.ConvertValue(type, value);
	}
}
