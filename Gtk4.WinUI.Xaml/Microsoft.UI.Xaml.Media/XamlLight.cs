using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// A light that is added to <see cref="UIElement.Lights"/>. An element connects the light (<see cref="OnConnected"/>
/// is where a subclass creates its <see cref="CompositionLight"/>) and <see cref="OnDisconnected"/> runs when it
/// leaves; <see cref="GetId"/> names the light so that <see cref="AddTargetElement"/> and
/// <see cref="AddTargetBrush"/> can pick it. Fallbacks: an element is lit through its composition visual, so the light
/// reaches the visual trees hosted on it (<see cref="ElementCompositionPreview.SetElementChildVisual"/>) whose effects
/// use a scene lighting effect, and not the elements the layer draws with GTK widgets; a target brush is recorded
/// (<see cref="TargetBrushes"/>) and lights nothing, because XAML brushes are not built from composition brushes here.
/// A target added before a light of that id connects applies when it does.
/// </summary>
public partial class XamlLight : DependencyObject
{
	static readonly Dictionary<string, XamlLight> Connected = new Dictionary<string, XamlLight>();
	static readonly Dictionary<string, List<UIElement>> PendingElements = new Dictionary<string, List<UIElement>>();
	static readonly Dictionary<string, List<Brush>> PendingBrushes = new Dictionary<string, List<Brush>>();

	readonly List<UIElement> _elements = new List<UIElement>();
	readonly List<UIElement> _targets = new List<UIElement>();
	string? _connectedId;

	public XamlLight()
	{
	}

	/// <summary>The brushes added with <see cref="AddTargetBrush"/>.</summary>
	internal List<Brush> TargetBrushes { get; } = new List<Brush>();

	/// <summary>The composition light a subclass makes in <see cref="OnConnected"/>; the targets are added to it.</summary>
	protected CompositionLight CompositionLight
	{
		get => _compositionLight!;
		set
		{
			if (ReferenceEquals(_compositionLight, value))
				return;
			if (_compositionLight != null)
				foreach (var element in _targets)
					_compositionLight.Targets.Remove(ElementCompositionPreview.GetElementVisual(element));
			_compositionLight = value;
			if (value != null)
				foreach (var element in _targets)
					value.Targets.Add(ElementCompositionPreview.GetElementVisual(element));
		}
	}

	CompositionLight? _compositionLight;

	/// <summary>The name <see cref="AddTargetElement"/> finds the light by.</summary>
	protected virtual string GetId() => string.Empty;

	protected virtual void OnConnected(UIElement newElement)
	{
	}

	protected virtual void OnDisconnected(UIElement oldElement)
	{
	}

	// ---- the targets -----------------------------------------------------------------------------------------

	public static void AddTargetElement(string lightId, UIElement element)
	{
		if (lightId == null)
			throw new ArgumentNullException(nameof(lightId));
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		if (Connected.TryGetValue(lightId, out var light))
		{
			light.Target(element, true);
			return;
		}
		if (!PendingElements.TryGetValue(lightId, out var list))
			PendingElements[lightId] = list = new List<UIElement>();
		if (!list.Contains(element))
			list.Add(element);
	}

	public static void RemoveTargetElement(string lightId, UIElement element)
	{
		if (lightId == null)
			throw new ArgumentNullException(nameof(lightId));
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		if (Connected.TryGetValue(lightId, out var light))
			light.Target(element, false);
		if (PendingElements.TryGetValue(lightId, out var list))
			list.Remove(element);
	}

	public static void AddTargetBrush(string lightId, Brush brush)
	{
		if (lightId == null)
			throw new ArgumentNullException(nameof(lightId));
		if (brush == null)
			throw new ArgumentNullException(nameof(brush));
		if (Connected.TryGetValue(lightId, out var light))
		{
			if (!light.TargetBrushes.Contains(brush))
				light.TargetBrushes.Add(brush);
			return;
		}
		if (!PendingBrushes.TryGetValue(lightId, out var list))
			PendingBrushes[lightId] = list = new List<Brush>();
		if (!list.Contains(brush))
			list.Add(brush);
	}

	public static void RemoveTargetBrush(string lightId, Brush brush)
	{
		if (lightId == null)
			throw new ArgumentNullException(nameof(lightId));
		if (brush == null)
			throw new ArgumentNullException(nameof(brush));
		if (Connected.TryGetValue(lightId, out var light))
			light.TargetBrushes.Remove(brush);
		if (PendingBrushes.TryGetValue(lightId, out var list))
			list.Remove(brush);
	}

	void Target(UIElement element, bool add)
	{
		if (add == _targets.Contains(element))
			return;
		if (add)
			_targets.Add(element);
		else
			_targets.Remove(element);
		var visual = ElementCompositionPreview.GetElementVisual(element);
		if (add)
			_compositionLight?.Targets.Add(visual);
		else
			_compositionLight?.Targets.Remove(visual);
	}

	// ---- the connection by UIElement.Lights ------------------------------------------------------------------

	internal void Connect(UIElement element)
	{
		_elements.Add(element);
		OnConnected(element);
		if (_connectedId != null)
			return;
		string id = GetId() ?? string.Empty;
		if (id.Length == 0)
			return;
		_connectedId = id;
		Connected[id] = this;
		if (PendingElements.TryGetValue(id, out var elements))
		{
			PendingElements.Remove(id);
			foreach (var target in elements)
				Target(target, true);
		}
		if (PendingBrushes.TryGetValue(id, out var brushes))
		{
			PendingBrushes.Remove(id);
			TargetBrushes.AddRange(brushes);
		}
	}

	internal void Disconnect(UIElement element)
	{
		if (!_elements.Remove(element))
			return;
		OnDisconnected(element);
		if (_elements.Count > 0 || _connectedId == null)
			return;
		if (Connected.TryGetValue(_connectedId, out var current) && ReferenceEquals(current, this))
			Connected.Remove(_connectedId);
		_connectedId = null;
	}
}

/// <summary>The lights of an element: adding one connects it to the element, removing it disconnects it.</summary>
sealed class XamlLightCollection : IList<XamlLight>
{
	readonly UIElement _owner;
	readonly List<XamlLight> _items = new List<XamlLight>();

	public XamlLightCollection(UIElement owner)
	{
		_owner = owner;
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public XamlLight this[int index]
	{
		get => _items[index];
		set
		{
			if (value == null)
				throw new ArgumentNullException(nameof(value));
			_items[index].Disconnect(_owner);
			_items[index] = value;
			value.Connect(_owner);
		}
	}

	public void Add(XamlLight item)
	{
		if (item == null)
			throw new ArgumentNullException(nameof(item));
		_items.Add(item);
		item.Connect(_owner);
	}

	public void Insert(int index, XamlLight item)
	{
		if (item == null)
			throw new ArgumentNullException(nameof(item));
		_items.Insert(index, item);
		item.Connect(_owner);
	}

	public bool Remove(XamlLight item)
	{
		if (!_items.Remove(item))
			return false;
		item.Disconnect(_owner);
		return true;
	}

	public void RemoveAt(int index)
	{
		var item = _items[index];
		_items.RemoveAt(index);
		item.Disconnect(_owner);
	}

	public void Clear()
	{
		var items = _items.ToArray();
		_items.Clear();
		foreach (var item in items)
			item.Disconnect(_owner);
	}

	public bool Contains(XamlLight item) => _items.Contains(item);

	public int IndexOf(XamlLight item) => _items.IndexOf(item);

	public void CopyTo(XamlLight[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<XamlLight> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
