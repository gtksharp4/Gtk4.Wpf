using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using global::Windows.Graphics.Effects;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>The effects the layer can draw. The names are those of the Win2D effect classes they come from.</summary>
enum EffectKind
{
	GaussianBlur,
	ColorMatrix,
	Saturation,
	Opacity,
	Tint,
	Blend,
	Composite,
	ArithmeticComposite,
	ColorSource,
	Grayscale,
	Sepia,
	LuminanceToAlpha,
	SceneLighting,
}

/// <summary>An input of an effect: another effect, or a named source parameter.</summary>
sealed class EffectInput
{
	public EffectNode? Node { get; set; }

	public string? Parameter { get; set; }
}

/// <summary>A snapshot of one effect of a graph: its kind, the value of each property and its inputs.</summary>
sealed class EffectNode
{
	public EffectNode(EffectKind kind, string name)
	{
		Kind = kind;
		Name = name;
	}

	public EffectKind Kind { get; }

	public string Name { get; }

	public Dictionary<string, object> Values { get; } = new Dictionary<string, object>(StringComparer.Ordinal);

	public List<EffectInput> Inputs { get; } = new List<EffectInput>();

	/// <summary>The normal map of a lighting effect (an input kept apart from <see cref="Inputs"/>).</summary>
	public EffectInput? NormalMap { get; set; }
}

/// <summary>
/// Reads an <see cref="IGraphicsEffect"/> graph into <see cref="EffectNode"/>s. The effect classes of Win2D
/// (<c>Microsoft.Graphics.Canvas.Effects</c>) and <see cref="Effects.SceneLightingEffect"/> are known; each is
/// recognised by its type name and read through its public properties, so an application's own effect class of the same
/// name and shape works as well. Any other effect, or a mode the layer cannot draw, makes the graph too complex.
/// </summary>
static class EffectGraph
{
	const string Win2DNamespace = "Microsoft.Graphics.Canvas.Effects";

	/// <summary>The properties each kind exposes to animation, with the default of a property the effect lacks.</summary>
	static readonly Dictionary<EffectKind, (string Name, object Default)[]> Properties =
		new Dictionary<EffectKind, (string, object)[]>
		{
			[EffectKind.GaussianBlur] = new (string, object)[] { ("BlurAmount", 3f), ("BorderMode", "Soft") },
			[EffectKind.ColorMatrix] = new (string, object)[] { ("ColorMatrix", Identity5x4()) },
			[EffectKind.Saturation] = new (string, object)[] { ("Saturation", 0.5f) },
			[EffectKind.Opacity] = new (string, object)[] { ("Opacity", 1f) },
			[EffectKind.Tint] = new (string, object)[] { ("Color", Color.FromArgb(255, 255, 255, 255)) },
			[EffectKind.Blend] = new (string, object)[] { ("Mode", "Multiply") },
			[EffectKind.Composite] = new (string, object)[] { ("Mode", "SourceOver") },
			[EffectKind.ArithmeticComposite] = new (string, object)[]
			{
				("MultiplyAmount", 1f), ("Source1Amount", 0f), ("Source2Amount", 0f), ("Offset", 0f),
			},
			[EffectKind.ColorSource] = new (string, object)[] { ("Color", Color.FromArgb(255, 255, 255, 255)) },
			[EffectKind.Grayscale] = new (string, object)[0],
			[EffectKind.Sepia] = new (string, object)[] { ("Intensity", 0.5f) },
			[EffectKind.LuminanceToAlpha] = new (string, object)[0],
			[EffectKind.SceneLighting] = new (string, object)[]
			{
				("AmbientAmount", 0f), ("DiffuseAmount", 1f), ("SpecularAmount", 0f), ("SpecularShine", 16f),
			},
		};

	public static float[] Identity5x4()
	{
		var m = new float[20];
		m[0] = m[5] = m[10] = m[15] = 1f;
		return m;
	}

	/// <summary>The blend modes of <c>BlendEffectMode</c> the layer draws.</summary>
	public static readonly string[] BlendModes =
	{
		"Multiply", "Screen", "Darken", "Lighten", "ColorBurn", "LinearBurn", "ColorDodge", "LinearDodge", "Overlay",
		"SoftLight", "HardLight", "LinearLight", "Difference", "Exclusion", "Subtract", "Division",
		"VividLight", "PinLight", "HardMix", "Hue", "Saturation", "Color", "Luminosity", "DarkerColor", "LighterColor",
	};

	/// <summary>The blend modes that decide on the three colour channels together, not one by one.</summary>
	public static bool IsWholeColorBlend(string mode) =>
		mode == "Hue" || mode == "Saturation" || mode == "Color" || mode == "Luminosity" || mode == "DarkerColor"
		|| mode == "LighterColor";

	/// <summary>The compositing modes of <c>CanvasComposite</c> the layer draws.</summary>
	public static readonly string[] CompositeModes =
	{
		"SourceOver", "DestinationOver", "SourceIn", "DestinationIn", "SourceOut", "DestinationOut", "SourceAtop",
		"DestinationAtop", "Xor", "Add", "Copy", "BoundedCopy",
	};

	public static bool TryParse(IGraphicsEffectSource source, out EffectInput? input, out string error)
	{
		error = string.Empty;
		var cache = new Dictionary<object, EffectNode>(ReferenceComparer.Instance);
		var depth = new HashSet<object>(ReferenceComparer.Instance);
		var result = ParseInput(source, cache, depth, ref error);
		input = result;
		return result != null;
	}

	static EffectInput? ParseInput(IGraphicsEffectSource? source, Dictionary<object, EffectNode> cache,
		HashSet<object> path, ref string error)
	{
		if (source == null)
		{
			error = "An effect has an input that is null.";
			return null;
		}
		if (source is CompositionEffectSourceParameter parameter)
			return new EffectInput { Parameter = parameter.Name };
		if (cache.TryGetValue(source, out var shared))
			return new EffectInput { Node = shared };
		if (!path.Add(source))
		{
			error = "The effect graph contains a cycle.";
			return null;
		}
		var node = ParseNode(source, cache, path, ref error);
		path.Remove(source);
		if (node == null)
			return null;
		cache[source] = node;
		return new EffectInput { Node = node };
	}

	static EffectNode? ParseNode(object effect, Dictionary<object, EffectNode> cache, HashSet<object> path,
		ref string error)
	{
		var type = effect.GetType();
		string typeName = type.Name;
		string name = (effect as IGraphicsEffect)?.Name ?? string.Empty;
		if (effect is Effects.SceneLightingEffect lighting)
			return ParseLighting(lighting, name, cache, path, ref error);
		if (type.Namespace != Win2DNamespace || !typeName.EndsWith("Effect", StringComparison.Ordinal))
		{
			error = "The effect " + type.FullName + " is not one the layer can draw.";
			return null;
		}
		if (!Enum.TryParse(typeName.Substring(0, typeName.Length - "Effect".Length), out EffectKind kind)
			|| kind == EffectKind.SceneLighting)
		{
			error = "The effect " + type.FullName + " is not one the layer can draw.";
			return null;
		}
		var node = new EffectNode(kind, name);
		foreach (var (property, fallback) in Properties[kind])
			node.Values[property] = Read(effect, property, fallback);
		string? problem = Validate(node);
		if (problem != null)
		{
			error = problem;
			return null;
		}
		foreach (var inputName in InputNames(kind, effect))
		{
			object? value = GetProperty(effect, inputName.Property);
			if (inputName.IsList)
			{
				foreach (var item in (value as IEnumerable ?? Array.Empty<object>()))
				{
					var child = ParseInput(item as IGraphicsEffectSource, cache, path, ref error);
					if (child == null)
						return null;
					node.Inputs.Add(child);
				}
			}
			else
			{
				var child = ParseInput(value as IGraphicsEffectSource, cache, path, ref error);
				if (child == null)
					return null;
				node.Inputs.Add(child);
			}
		}
		return node;
	}

	static EffectNode? ParseLighting(Effects.SceneLightingEffect effect, string name,
		Dictionary<object, EffectNode> cache, HashSet<object> path, ref string error)
	{
		var node = new EffectNode(EffectKind.SceneLighting, name);
		node.Values["AmbientAmount"] = effect.AmbientAmount;
		node.Values["DiffuseAmount"] = effect.DiffuseAmount;
		node.Values["SpecularAmount"] = effect.SpecularAmount;
		node.Values["SpecularShine"] = effect.SpecularShine;
		node.Values["ReflectanceModel"] = effect.ReflectanceModel.ToString();
		if (effect.NormalMapSource != null)
		{
			node.NormalMap = ParseInput(effect.NormalMapSource, cache, path, ref error);
			if (node.NormalMap == null)
				return null;
		}
		return node;
	}

	static string? Validate(EffectNode node)
	{
		if (node.Kind == EffectKind.Blend && Array.IndexOf(BlendModes, (string)node.Values["Mode"]) < 0)
			return "The blend mode " + node.Values["Mode"] + " is not one the layer can draw.";
		if (node.Kind == EffectKind.Composite && Array.IndexOf(CompositeModes, (string)node.Values["Mode"]) < 0)
			return "The composite mode " + node.Values["Mode"] + " is not one the layer can draw.";
		return null;
	}

	readonly struct InputName
	{
		public InputName(string property, bool isList)
		{
			Property = property;
			IsList = isList;
		}

		public string Property { get; }

		public bool IsList { get; }
	}

	static IEnumerable<InputName> InputNames(EffectKind kind, object effect)
	{
		switch (kind)
		{
			case EffectKind.ColorSource:
				return Array.Empty<InputName>();
			case EffectKind.Blend:
				return new[] { new InputName("Background", false), new InputName("Foreground", false) };
			case EffectKind.Composite:
				return new[] { new InputName("Sources", true) };
			case EffectKind.ArithmeticComposite:
				return new[] { new InputName("Source1", false), new InputName("Source2", false) };
			default:
				return new[] { new InputName("Source", false) };
		}
	}

	/// <summary>
	/// The names an effect of the graph exposes to animation ("Name.Property"), for the effects that have a name.
	/// </summary>
	public static IEnumerable<EffectNode> Nodes(EffectInput? input)
	{
		var seen = new HashSet<EffectNode>(ReferenceComparer<EffectNode>.Instance);
		var stack = new Stack<EffectInput?>();
		stack.Push(input);
		while (stack.Count > 0)
		{
			var current = stack.Pop();
			if (current?.Node == null || !seen.Add(current.Node))
				continue;
			yield return current.Node;
			foreach (var child in current.Node.Inputs)
				stack.Push(child);
			stack.Push(current.Node.NormalMap);
		}
	}

	public static bool HasProperty(EffectNode node, string property) => node.Values.ContainsKey(property);

	// ---- reflection -----------------------------------------------------------------------------------------

	static object? GetProperty(object target, string name)
	{
		var property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
		return property?.GetIndexParameters().Length == 0 ? property.GetValue(target) : null;
	}

	/// <summary>Reads a property into the type the layer uses: float, bool, string, a colour or a 5x4 matrix.</summary>
	static object Read(object effect, string name, object fallback)
	{
		var value = GetProperty(effect, name);
		if (value == null)
			return fallback;
		if (fallback is float)
			return value is IConvertible c ? Convert.ToSingle(c, CultureInfo.InvariantCulture) : fallback;
		if (fallback is string)
			return value.ToString() ?? (string)fallback;
		if (fallback is Color)
			return ReadColor(value) ?? fallback;
		if (fallback is float[])
			return ReadMatrix(value) ?? fallback;
		return fallback;
	}

	static Color? ReadColor(object value)
	{
		if (value is Color color)
			return color;
		var type = value.GetType();
		object? Component(string n) => (type.GetProperty(n)?.GetValue(value)) ?? type.GetField(n)?.GetValue(value);
		var r = Component("R");
		var g = Component("G");
		var b = Component("B");
		var a = Component("A");
		if (r is byte rb && g is byte gb && b is byte bb && a is byte ab)
			return Color.FromArgb(ab, rb, gb, bb);
		return null;
	}

	/// <summary>A Win2D <c>Matrix5x4</c> (fields M11 to M54) read row by row.</summary>
	static float[]? ReadMatrix(object value)
	{
		if (value is float[] { Length: 20 } direct)
			return (float[])direct.Clone();
		var type = value.GetType();
		var matrix = new float[20];
		for (int row = 0; row < 5; row++)
		{
			for (int column = 0; column < 4; column++)
			{
				string n = "M" + (row + 1) + (column + 1);
				object? component = type.GetField(n)?.GetValue(value) ?? type.GetProperty(n)?.GetValue(value);
				if (component is not float f)
					return null;
				matrix[row * 4 + column] = f;
			}
		}
		return matrix;
	}

	sealed class ReferenceComparer : IEqualityComparer<object>
	{
		public static readonly ReferenceComparer Instance = new ReferenceComparer();

		public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

		public int GetHashCode(object obj) => global::System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
	}

	sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
	{
		public static readonly ReferenceComparer<T> Instance = new ReferenceComparer<T>();

		public bool Equals(T? x, T? y) => ReferenceEquals(x, y);

		public int GetHashCode(T obj) => global::System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
	}
}
