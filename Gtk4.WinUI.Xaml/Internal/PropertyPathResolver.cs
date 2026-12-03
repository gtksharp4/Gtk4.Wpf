using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Resolves the property paths of storyboards and visual state setters: <c>Opacity</c>, <c>(Grid.Row)</c>,
/// <c>Background.Color</c>, <c>(Border.Background).(SolidColorBrush.Color)</c>. The result is a writable slot: the
/// object and property to put the overlay on, and a function that turns the animated value into what the property
/// takes. A colour animated on a brush is written by replacing the brush, because a WPF peer does not observe edits
/// of a brush it already uses.
/// </summary>
sealed class PropertyPathResolver
{
	static readonly Dictionary<string, Type?> _typeCache = new Dictionary<string, Type?>(StringComparer.Ordinal);

	public DependencyObject Owner { get; private set; } = null!;

	public DependencyProperty Property { get; private set; } = null!;

	/// <summary>Maps the animated value to the property value (null: used as it is).</summary>
	public Func<object?, object?>? Wrap { get; private set; }

	/// <summary>The name before the first top-level dot of a "Name.Property" setter target.</summary>
	public static bool SplitTarget(string target, out string name, out string path)
	{
		int depth = 0;
		for (int i = 0; i < target.Length; i++)
		{
			char c = target[i];
			if (c == '(') depth++;
			else if (c == ')') depth--;
			else if (c == '.' && depth == 0)
			{
				name = target.Substring(0, i);
				path = target.Substring(i + 1);
				return name.Length > 0 && path.Length > 0;
			}
		}
		name = path = string.Empty;
		return false;
	}

	/// <summary>A slot on a known property, for animations the layer generates itself.</summary>
	public static PropertyPathResolver ForProperty(
		DependencyObject owner, DependencyProperty property, Func<object?, object?>? wrap = null) =>
		new PropertyPathResolver { Owner = owner, Property = property, Wrap = wrap };

	public static PropertyPathResolver? Resolve(DependencyObject target, string path)
	{
		var segments = Split(path);
		if (segments.Count == 0)
			return null;
		DependencyObject current = target;
		DependencyObject? previous = null;
		DependencyProperty? previousProperty = null;
		for (int i = 0; i < segments.Count; i++)
		{
			var dp = FindProperty(current, segments[i]);
			if (dp == null)
				return null;
			if (i == segments.Count - 1)
			{
				if (previous != null && previousProperty != null && current is SolidColorBrush brush
					&& dp == SolidColorBrush.ColorProperty)
				{
					double opacity = brush.Opacity;
					return new PropertyPathResolver
					{
						Owner = previous, Property = previousProperty,
						Wrap = color => new SolidColorBrush((global::Windows.UI.Color)color!) { Opacity = opacity },
					};
				}
				return new PropertyPathResolver { Owner = current, Property = dp };
			}
			if (current.GetValue(dp) is not DependencyObject next)
				return null;
			previous = current;
			previousProperty = dp;
			current = next;
		}
		return null;
	}

	static List<string> Split(string path)
	{
		var result = new List<string>();
		int depth = 0, start = 0;
		for (int i = 0; i <= path.Length; i++)
		{
			if (i < path.Length)
			{
				char c = path[i];
				if (c == '(') { depth++; continue; }
				if (c == ')') { depth--; continue; }
				if (c != '.' || depth > 0) continue;
			}
			string token = path.Substring(start, i - start).Trim();
			if (token.Length > 0) result.Add(token);
			start = i + 1;
		}
		return result;
	}

	static DependencyProperty? FindProperty(DependencyObject owner, string segment)
	{
		Type type = owner.GetType();
		string name = segment;
		if (segment.StartsWith("(", StringComparison.Ordinal) && segment.EndsWith(")", StringComparison.Ordinal))
		{
			name = segment.Substring(1, segment.Length - 2);
			int dot = name.LastIndexOf('.');
			if (dot > 0)
			{
				type = FindType(name.Substring(0, dot)) ?? type;
				name = name.Substring(dot + 1);
			}
		}
		var property = type.GetProperty(name + "Property",
			BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
		return property?.GetValue(null) as DependencyProperty;
	}

	static Type? FindType(string name)
	{
		lock (_typeCache)
		{
			if (_typeCache.TryGetValue(name, out var cached))
				return cached;
			Type? found = null;
			string suffix = "." + name;
			foreach (var type in typeof(FrameworkElement).Assembly.GetExportedTypes())
			{
				if (type.FullName != null && type.FullName.EndsWith(suffix, StringComparison.Ordinal)
					&& typeof(DependencyObject).IsAssignableFrom(type))
				{
					found = type;
					break;
				}
			}
			return _typeCache[name] = found;
		}
	}
}
