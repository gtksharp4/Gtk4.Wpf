using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// A light that is added to <see cref="UIElement.Lights"/>. The light connects when its owner element is loaded (at
/// once if it already is) and <see cref="OnConnected"/> is where a subclass creates its <see cref="CompositionLight"/>;
/// <see cref="OnDisconnected"/> runs when the owner is unloaded or the light leaves the collection. <see cref="GetId"/>
/// names the light so that <see cref="AddTargetElement"/> and <see cref="AddTargetBrush"/> can pick it: a target
/// element reaches the lights of that id attached to the target itself or to one of its ancestors, so two panels that
/// each hold a light of the same id light only their own targets. Fallbacks: an element is lit through its composition
/// visual, so the light reaches the visual trees hosted on it (<see cref="ElementCompositionPreview.SetElementChildVisual"/>)
/// and not the elements the layer draws with GTK widgets (in WinUI a light lights the element and its children); a
/// target brush is recorded (<see cref="TargetBrushes"/>) and lights nothing, because XAML brushes are not built from
/// composition brushes here. A target added before a light of that id connects applies when it does. The static
/// registries hold only weak references, so a page that leaves the tree is collected with its lights.
/// </summary>
public partial class XamlLight : DependencyObject
{
	sealed class Request
	{
		public string Id = string.Empty;
		public WeakReference<UIElement>? Element;
		public WeakReference<Brush>? Brush;
	}

	sealed class Owner
	{
		public UIElement Element = null!;
		public bool Connected;
		public RoutedEventHandler? Loaded;
		public RoutedEventHandler? Unloaded;
	}

	/// <summary>The targets asked for by id, whether or not a light of that id is connected.</summary>
	static readonly List<Request> Requests = new List<Request>();

	/// <summary>The lights that have a connected owner.</summary>
	static readonly List<WeakReference<XamlLight>> Active = new List<WeakReference<XamlLight>>();

	readonly List<Owner> _owners = new List<Owner>();
	readonly List<UIElement> _targets = new List<UIElement>();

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
		if (FindRequest(lightId, element, null) == null)
			Requests.Add(new Request { Id = lightId, Element = new WeakReference<UIElement>(element) });
		foreach (var light in ActiveLights(lightId))
			if (light.Covers(element))
				light.Target(element, true);
	}

	public static void RemoveTargetElement(string lightId, UIElement element)
	{
		if (lightId == null)
			throw new ArgumentNullException(nameof(lightId));
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		var request = FindRequest(lightId, element, null);
		if (request != null)
			Requests.Remove(request);
		foreach (var light in ActiveLights(lightId))
			light.Target(element, false);
	}

	public static void AddTargetBrush(string lightId, Brush brush)
	{
		if (lightId == null)
			throw new ArgumentNullException(nameof(lightId));
		if (brush == null)
			throw new ArgumentNullException(nameof(brush));
		if (FindRequest(lightId, null, brush) == null)
			Requests.Add(new Request { Id = lightId, Brush = new WeakReference<Brush>(brush) });
		foreach (var light in ActiveLights(lightId))
			if (!light.TargetBrushes.Contains(brush))
				light.TargetBrushes.Add(brush);
	}

	public static void RemoveTargetBrush(string lightId, Brush brush)
	{
		if (lightId == null)
			throw new ArgumentNullException(nameof(lightId));
		if (brush == null)
			throw new ArgumentNullException(nameof(brush));
		var request = FindRequest(lightId, null, brush);
		if (request != null)
			Requests.Remove(request);
		foreach (var light in ActiveLights(lightId))
			light.TargetBrushes.Remove(brush);
	}

	/// <summary>The number of targets asked for that are still alive; the registries do not keep targets alive.</summary>
	internal static int PendingRequestCount()
	{
		Prune();
		return Requests.Count;
	}

	static void Prune() =>
		Requests.RemoveAll(r => r.Element != null && !r.Element.TryGetTarget(out _)
			|| r.Brush != null && !r.Brush.TryGetTarget(out _));

	static Request? FindRequest(string id, UIElement? element, Brush? brush)
	{
		Prune();
		foreach (var request in Requests)
		{
			if (request.Id != id)
				continue;
			if (element != null && request.Element != null && request.Element.TryGetTarget(out var e)
				&& ReferenceEquals(e, element))
				return request;
			if (brush != null && request.Brush != null && request.Brush.TryGetTarget(out var b)
				&& ReferenceEquals(b, brush))
				return request;
		}
		return null;
	}

	static List<XamlLight> ActiveLights(string id)
	{
		var result = new List<XamlLight>();
		Active.RemoveAll(w => !w.TryGetTarget(out _));
		foreach (var weak in Active)
			if (weak.TryGetTarget(out var light) && string.Equals(light.GetId() ?? string.Empty, id))
				result.Add(light);
		return result;
	}

	/// <summary>Whether a connected owner is the element or one of its ancestors.</summary>
	bool Covers(UIElement element)
	{
		foreach (var owner in _owners)
		{
			if (!owner.Connected)
				continue;
			for (DependencyObject? node = element; node != null; node = (node as FrameworkElement)?.ParentCore)
				if (ReferenceEquals(node, owner.Element))
					return true;
		}
		return false;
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

	internal void Attach(UIElement element)
	{
		var owner = new Owner { Element = element };
		_owners.Add(owner);
		if (element is FrameworkElement framework)
		{
			owner.Loaded = (s, e) => ConnectOwner(owner);
			owner.Unloaded = (s, e) => DisconnectOwner(owner);
			framework.Loaded += owner.Loaded;
			framework.Unloaded += owner.Unloaded;
			if (framework.IsLoaded)
				ConnectOwner(owner);
		}
		else
		{
			ConnectOwner(owner);
		}
	}

	internal void Detach(UIElement element)
	{
		var owner = _owners.Find(o => ReferenceEquals(o.Element, element));
		if (owner == null)
			return;
		if (owner.Element is FrameworkElement framework)
		{
			framework.Loaded -= owner.Loaded;
			framework.Unloaded -= owner.Unloaded;
		}
		DisconnectOwner(owner);
		_owners.Remove(owner);
	}

	void ConnectOwner(Owner owner)
	{
		if (owner.Connected)
			return;
		owner.Connected = true;
		OnConnected(owner.Element);
		if (!Active.Exists(w => w.TryGetTarget(out var l) && ReferenceEquals(l, this)))
			Active.Add(new WeakReference<XamlLight>(this));
		string id = GetId() ?? string.Empty;
		if (id.Length == 0)
			return;
		Prune();
		foreach (var request in Requests.ToArray())
		{
			if (request.Id != id)
				continue;
			if (request.Element != null && request.Element.TryGetTarget(out var element) && Covers(element))
				Target(element, true);
			if (request.Brush != null && request.Brush.TryGetTarget(out var brush) && !TargetBrushes.Contains(brush))
				TargetBrushes.Add(brush);
		}
	}

	void DisconnectOwner(Owner owner)
	{
		if (!owner.Connected)
			return;
		owner.Connected = false;
		OnDisconnected(owner.Element);
		if (_owners.Exists(o => o.Connected))
		{
			// The targets of the owner that left are no longer covered.
			foreach (var element in _targets.ToArray())
				if (!Covers(element))
					Target(element, false);
			return;
		}
		foreach (var element in _targets.ToArray())
			Target(element, false);
		TargetBrushes.Clear();
		Active.RemoveAll(w => !w.TryGetTarget(out var l) || ReferenceEquals(l, this));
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
			_items[index].Detach(_owner);
			_items[index] = value;
			value.Attach(_owner);
		}
	}

	public void Add(XamlLight item)
	{
		if (item == null)
			throw new ArgumentNullException(nameof(item));
		_items.Add(item);
		item.Attach(_owner);
	}

	public void Insert(int index, XamlLight item)
	{
		if (item == null)
			throw new ArgumentNullException(nameof(item));
		_items.Insert(index, item);
		item.Attach(_owner);
	}

	public bool Remove(XamlLight item)
	{
		if (!_items.Remove(item))
			return false;
		item.Detach(_owner);
		return true;
	}

	public void RemoveAt(int index)
	{
		var item = _items[index];
		_items.RemoveAt(index);
		item.Detach(_owner);
	}

	public void Clear()
	{
		var items = _items.ToArray();
		_items.Clear();
		foreach (var item in items)
			item.Detach(_owner);
	}

	public bool Contains(XamlLight item) => _items.Contains(item);

	public int IndexOf(XamlLight item) => _items.IndexOf(item);

	public void CopyTo(XamlLight[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<XamlLight> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
