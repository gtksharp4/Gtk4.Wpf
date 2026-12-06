using System;
using System.Collections.Generic;
using System.Linq;
using global::Windows.Graphics.Effects;

namespace Microsoft.UI.Composition;

/// <summary>Whether an effect factory could be built from its effect graph.</summary>
public enum CompositionEffectFactoryLoadStatus
{
	Success = 0,
	EffectTooComplex = 1,
	Pending = 2,
	Other = -1,
}

/// <summary>
/// A named input of an effect graph; the brush made from the factory gets its image from
/// <see cref="CompositionEffectBrush.SetSourceParameter"/>.
/// </summary>
public sealed class CompositionEffectSourceParameter : IGraphicsEffectSource
{
	public CompositionEffectSourceParameter(string name)
	{
		if (name == null)
			throw new ArgumentNullException(nameof(name));
		if (name.Length == 0)
			throw new ArgumentException("The name of a source parameter cannot be empty.", nameof(name));
		Name = name;
	}

	public string Name { get; }
}

/// <summary>
/// The compiled form of an effect graph (see <see cref="Compositor.CreateEffectFactory(IGraphicsEffect)"/>). The graph
/// is read when the factory is made and the result is available at once: <see cref="LoadStatus"/> is
/// <see cref="CompositionEffectFactoryLoadStatus.Success"/>, or <see cref="CompositionEffectFactoryLoadStatus.EffectTooComplex"/>
/// with <see cref="ExtendedError"/> set when the graph holds an effect or a mode the layer cannot draw. A factory that
/// failed cannot make brushes.
/// </summary>
public sealed class CompositionEffectFactory : CompositionObject
{
	readonly EffectInput? _graph;
	readonly List<string> _animatable;

	internal CompositionEffectFactory(Compositor compositor, EffectInput? graph, IReadOnlyList<string> animatable,
		Exception? error) : base(compositor)
	{
		_graph = graph;
		_animatable = animatable.ToList();
		ExtendedError = error!;
		LoadStatus = error == null ? CompositionEffectFactoryLoadStatus.Success
			: CompositionEffectFactoryLoadStatus.EffectTooComplex;
	}

	public Exception ExtendedError { get; }

	public CompositionEffectFactoryLoadStatus LoadStatus { get; }

	public CompositionEffectBrush CreateBrush()
	{
		if (_graph == null)
			throw new InvalidOperationException("The effect factory failed to load: " + ExtendedError?.Message);
		return new CompositionEffectBrush(Compositor, _graph, _animatable);
	}
}

/// <summary>
/// A brush that draws an effect graph over the area it paints. Its inputs are the source parameters of the graph
/// (<see cref="SetSourceParameter"/>); the effects the layer draws, and the limits of each, are listed in
/// <c>docs/winui/unsupported-apis.md</c>. The properties named when the factory was made ("Blur.BlurAmount": the
/// effect's Name and its property) can be animated on the brush or on <see cref="CompositionObject.Properties"/>;
/// a value inserted into <see cref="CompositionObject.Properties"/> under that name wins over the brush's own.
/// A source parameter without a brush draws nothing, except on a <see cref="LayerVisual"/> whose Effect this is:
/// the rendered children are the image of every source parameter that has none.
/// </summary>
public sealed class CompositionEffectBrush : CompositionBrush
{
	readonly Dictionary<string, CompositionBrush?> _sources = new Dictionary<string, CompositionBrush?>();
	readonly List<string> _animatable;

	internal CompositionEffectBrush(Compositor compositor, EffectInput graph, List<string> animatable) : base(compositor)
	{
		Graph = graph;
		_animatable = animatable;
		Properties.AddRenderParent(this);
		foreach (var name in animatable)
		{
			var (node, property) = Resolve(name)!.Value;
			Define(name, node.Values[property]);
		}
	}

	internal EffectInput Graph { get; }

	(EffectNode Node, string Property)? Resolve(string name)
	{
		int dot = name.IndexOf('.');
		if (dot <= 0)
			return null;
		string nodeName = name.Substring(0, dot), property = name.Substring(dot + 1);
		foreach (var node in EffectGraph.Nodes(Graph))
			if (node.Name == nodeName && EffectGraph.HasProperty(node, property))
				return (node, property);
		return null;
	}

	/// <summary>The names of the source parameters of the graph.</summary>
	internal IEnumerable<string> SourceNames()
	{
		var names = new List<string>();
		void Collect(EffectInput? input)
		{
			if (input == null)
				return;
			if (input.Parameter != null && !names.Contains(input.Parameter))
				names.Add(input.Parameter);
		}
		Collect(Graph);
		foreach (var node in EffectGraph.Nodes(Graph))
		{
			foreach (var input in node.Inputs)
				Collect(input);
			Collect(node.NormalMap);
		}
		return names;
	}

	public CompositionBrush GetSourceParameter(string name)
	{
		if (name == null)
			throw new ArgumentNullException(nameof(name));
		return _sources.TryGetValue(name, out var brush) ? brush! : null!;
	}

	public void SetSourceParameter(string name, CompositionBrush source)
	{
		if (name == null)
			throw new ArgumentNullException(nameof(name));
		if (!SourceNames().Contains(name))
			throw new ArgumentException("The effect graph has no source parameter '" + name + "'.", nameof(name));
		if (_sources.TryGetValue(name, out var previous) && previous != null)
			previous.RemoveRenderParent(this);
		_sources[name] = source;
		source?.AddRenderParent(this);
		CompositionChanges.Stamp++;
		Invalidate();
	}

	/// <summary>The value of an animatable property: the property set's, else the brush's, else null.</summary>
	internal object? ValueOf(EffectNode node, string property)
	{
		string key = node.Name + "." + property;
		if (node.Name.Length == 0 || !_animatable.Contains(key))
			return null;
		if (Properties.IsDefined(key))
			return Properties.GetBoxed(key);
		return GetBoxed(key);
	}
}

/// <summary>
/// Stands for what is behind the visual that paints it: as the source of an effect, or as the brush itself, it shows
/// the pixels already drawn in the visual tree under the painted area. Limits: the tree is drawn in one image, so only
/// visuals of the same tree (and the opacity group the visual is in) are behind it; the host element and the window
/// content under the tree are not.
/// </summary>
public sealed class CompositionBackdropBrush : CompositionBrush
{
	internal CompositionBackdropBrush(Compositor compositor) : base(compositor)
	{
	}
}

public sealed partial class Compositor
{
	public CompositionEffectFactory CreateEffectFactory(IGraphicsEffect graphicsEffect) =>
		CreateEffectFactory(graphicsEffect, Array.Empty<string>());

	public CompositionEffectFactory CreateEffectFactory(IGraphicsEffect graphicsEffect,
		IEnumerable<string> animatableProperties)
	{
		if (graphicsEffect == null)
			throw new ArgumentNullException(nameof(graphicsEffect));
		if (animatableProperties == null)
			throw new ArgumentNullException(nameof(animatableProperties));
		var names = animatableProperties.ToList();
		if (!EffectGraph.TryParse(graphicsEffect, out var graph, out var error))
			return new CompositionEffectFactory(this, null, names,
				new NotSupportedException(error + " (EffectTooComplex)"));
		foreach (var name in names)
		{
			int dot = name?.IndexOf('.') ?? -1;
			bool found = dot > 0 && EffectGraph.Nodes(graph)
				.Any(n => n.Name == name!.Substring(0, dot) && EffectGraph.HasProperty(n, name.Substring(dot + 1)));
			if (!found)
				throw new ArgumentException("'" + name + "' is not an animatable property of the effect graph.",
					nameof(animatableProperties));
		}
		return new CompositionEffectFactory(this, graph, names, null);
	}

	public CompositionBackdropBrush CreateBackdropBrush() => new CompositionBackdropBrush(this);
}
