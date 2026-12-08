using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;

namespace Microsoft.UI.Composition.Scenes;

/// <summary>
/// The base of the objects of a 3D scene (<see cref="SceneVisual"/>). Their properties live in the property bag of
/// <see cref="CompositionObject"/>, so they animate by name and a change repaints the visual that shows the scene.
/// </summary>
public class SceneObject : CompositionObject
{
	internal SceneObject(Compositor compositor) : base(compositor)
	{
	}
}

/// <summary>A part of a <see cref="SceneNode"/>; only the mesh renderer exists.</summary>
public class SceneComponent : SceneObject
{
	internal SceneComponent(Compositor compositor, SceneComponentType type) : base(compositor)
	{
		ComponentType = type;
	}

	public SceneComponentType ComponentType { get; }
}

/// <summary>A component that draws.</summary>
public class SceneRendererComponent : SceneComponent
{
	internal SceneRendererComponent(Compositor compositor, SceneComponentType type) : base(compositor, type)
	{
	}
}

/// <summary>
/// Draws a <see cref="SceneMesh"/> with a <see cref="SceneMaterial"/> at the node it belongs to. <see cref="UVMappings"/>
/// tells which texture coordinate set a material input reads (key "BaseColorInput", value
/// <see cref="SceneAttributeSemantic.TexCoord0"/> or <see cref="SceneAttributeSemantic.TexCoord1"/>); an input without an
/// entry reads TexCoord0.
/// </summary>
public sealed class SceneMeshRendererComponent : SceneRendererComponent
{
	SceneMeshRendererComponent(Compositor compositor) : base(compositor, SceneComponentType.MeshRendererComponent)
	{
		Define("Material", null);
		Define("Mesh", null);
		UVMappings = new SceneMeshMaterialAttributeMap(compositor);
		UVMappings.AddRenderParent(this);
	}

	public static SceneMeshRendererComponent Create(Compositor compositor) =>
		new SceneMeshRendererComponent(compositor ?? throw new ArgumentNullException(nameof(compositor)));

	public SceneMaterial Material { get => Get<SceneMaterial>("Material"); set => Set("Material", value); }

	public SceneMesh Mesh { get => Get<SceneMesh>("Mesh"); set => Set("Mesh", value); }

	public SceneMeshMaterialAttributeMap UVMappings { get; }
}

/// <summary>The rotation, scale and translation of a node, applied in the order scale, rotation, translation.</summary>
/// <remarks>
/// <see cref="Orientation"/> and the pair <see cref="RotationAxis"/> and <see cref="RotationAngle"/> describe the same
/// rotation: setting one updates the other. The axis does not need to be normalized.
/// </remarks>
public sealed class SceneModelTransform : CompositionTransform
{
	bool _syncing;

	internal SceneModelTransform(Compositor compositor) : base(compositor)
	{
		Define("Orientation", Quaternion.Identity);
		Define("RotationAngle", 0f);
		Define("RotationAxis", new Vector3(0, 0, 1));
		Define("Scale", Vector3.One);
		Define("Translation", Vector3.Zero);
	}

	public Quaternion Orientation { get => Get<Quaternion>("Orientation"); set => Set("Orientation", value); }

	/// <summary>The rotation in radians.</summary>
	public float RotationAngle { get => Get<float>("RotationAngle"); set => Set("RotationAngle", value); }

	public float RotationAngleInDegrees
	{
		get => RotationAngle * 180f / (float)Math.PI;
		set => RotationAngle = value * (float)Math.PI / 180f;
	}

	public Vector3 RotationAxis { get => Get<Vector3>("RotationAxis"); set => Set("RotationAxis", value); }

	public Vector3 Scale { get => Get<Vector3>("Scale"); set => Set("Scale", value); }

	public Vector3 Translation { get => Get<Vector3>("Translation"); set => Set("Translation", value); }

	internal override void OnChanged(string name)
	{
		if (_syncing)
			return;
		_syncing = true;
		try
		{
			if (name == "RotationAngle" || name == "RotationAxis")
			{
				var axis = RotationAxis;
				if (axis.LengthSquared() > 0)
					Assign("Orientation", Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), RotationAngle));
			}
			else if (name == "Orientation")
			{
				var q = Quaternion.Normalize(Orientation);
				float sin = (float)Math.Sqrt(Math.Max(0, 1 - q.W * q.W));
				Assign("RotationAngle", 2f * (float)Math.Acos(Math.Max(-1, Math.Min(1, q.W))));
				if (sin > 1e-6f)
					Assign("RotationAxis", new Vector3(q.X, q.Y, q.Z) / sin);
			}
		}
		finally
		{
			_syncing = false;
		}
	}

	/// <summary>The matrix from the node's space to its parent's (row vectors, as System.Numerics).</summary>
	internal Matrix4x4 ToMatrix()
	{
		var q = Orientation;
		if (q.LengthSquared() < 1e-12f)
			q = Quaternion.Identity;
		return Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(q))
			* Matrix4x4.CreateTranslation(Translation);
	}
}

/// <summary>A node of the scene graph: a transform, child nodes and the components that draw.</summary>
public sealed class SceneNode : SceneObject
{
	SceneNode(Compositor compositor) : base(compositor)
	{
		Children = new SceneNodeCollection(compositor, this);
		Components = new SceneComponentCollection(compositor, this);
		Transform = new SceneModelTransform(compositor);
		Transform.AddRenderParent(this);
	}

	public static SceneNode Create(Compositor compositor) =>
		new SceneNode(compositor ?? throw new ArgumentNullException(nameof(compositor)));

	public SceneNodeCollection Children { get; }

	public SceneComponentCollection Components { get; }

	public SceneNode Parent { get; internal set; } = null!;

	public SceneModelTransform Transform { get; }

	/// <summary>The first component of the type, or null.</summary>
	public SceneComponent FindFirstComponentOfType(SceneComponentType value)
	{
		foreach (var component in Components.Items)
			if (component.ComponentType == value)
				return component;
		return null!;
	}
}

/// <summary>The child nodes of a <see cref="SceneNode"/>. Adding a node that has a parent moves it.</summary>
public sealed class SceneNodeCollection : SceneObject, IList<SceneNode>
{
	readonly SceneNode _owner;
	readonly List<SceneNode> _items = new List<SceneNode>();

	internal SceneNodeCollection(Compositor compositor, SceneNode owner) : base(compositor)
	{
		_owner = owner;
		AddRenderParent(owner);
	}

	internal IReadOnlyList<SceneNode> Items => _items;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public SceneNode this[int index]
	{
		get => _items[index];
		set
		{
			Check(value);
			Detach(_items[index]);
			Attach(value);
			_items[index] = value;
			Invalidate();
		}
	}

	void Check(SceneNode node)
	{
		if (node == null)
			throw new ArgumentNullException(nameof(node));
		for (var ancestor = _owner; ancestor != null; ancestor = ancestor.Parent)
			if (ReferenceEquals(ancestor, node))
				throw new ArgumentException("A node cannot contain itself.", nameof(node));
	}

	void Attach(SceneNode node)
	{
		node.Parent?.Children.Remove(node);
		node.Parent = _owner;
		node.AddRenderParent(this);
	}

	void Detach(SceneNode node)
	{
		node.Parent = null!;
		node.RemoveRenderParent(this);
	}

	public int IndexOf(SceneNode item) => _items.IndexOf(item);

	public void Insert(int index, SceneNode item)
	{
		Check(item);
		Attach(item);
		_items.Insert(Math.Min(index, _items.Count), item);
		Invalidate();
	}

	public void RemoveAt(int index)
	{
		Detach(_items[index]);
		_items.RemoveAt(index);
		Invalidate();
	}

	public void Add(SceneNode item) => Insert(_items.Count, item);

	public void Clear()
	{
		foreach (var item in _items)
			Detach(item);
		_items.Clear();
		Invalidate();
	}

	public bool Contains(SceneNode item) => _items.Contains(item);

	public void CopyTo(SceneNode[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public bool Remove(SceneNode item)
	{
		int index = _items.IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public IEnumerator<SceneNode> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The components of a <see cref="SceneNode"/>.</summary>
public sealed class SceneComponentCollection : SceneObject, IList<SceneComponent>
{
	readonly List<SceneComponent> _items = new List<SceneComponent>();

	internal SceneComponentCollection(Compositor compositor, SceneNode owner) : base(compositor)
	{
		AddRenderParent(owner);
	}

	internal IReadOnlyList<SceneComponent> Items => _items;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public SceneComponent this[int index]
	{
		get => _items[index];
		set
		{
			if (value == null)
				throw new ArgumentNullException(nameof(value));
			_items[index].RemoveRenderParent(this);
			value.AddRenderParent(this);
			_items[index] = value;
			Invalidate();
		}
	}

	public int IndexOf(SceneComponent item) => _items.IndexOf(item);

	public void Insert(int index, SceneComponent item)
	{
		if (item == null)
			throw new ArgumentNullException(nameof(item));
		item.AddRenderParent(this);
		_items.Insert(Math.Min(index, _items.Count), item);
		Invalidate();
	}

	public void RemoveAt(int index)
	{
		_items[index].RemoveRenderParent(this);
		_items.RemoveAt(index);
		Invalidate();
	}

	public void Add(SceneComponent item) => Insert(_items.Count, item);

	public void Clear()
	{
		foreach (var item in _items)
			item.RemoveRenderParent(this);
		_items.Clear();
		Invalidate();
	}

	public bool Contains(SceneComponent item) => _items.Contains(item);

	public void CopyTo(SceneComponent[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public bool Remove(SceneComponent item)
	{
		int index = _items.IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public IEnumerator<SceneComponent> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Maps the names of material inputs to the texture coordinate set they read.</summary>
public sealed class SceneMeshMaterialAttributeMap : SceneObject, IDictionary<string, SceneAttributeSemantic>
{
	readonly Dictionary<string, SceneAttributeSemantic> _map = new Dictionary<string, SceneAttributeSemantic>();

	internal SceneMeshMaterialAttributeMap(Compositor compositor) : base(compositor)
	{
	}

	internal bool TryGet(string key, out SceneAttributeSemantic value) => _map.TryGetValue(key, out value);

	public SceneAttributeSemantic this[string key]
	{
		get => _map[key];
		set
		{
			_map[key] = value;
			Invalidate();
		}
	}

	public ICollection<string> Keys => _map.Keys;

	public ICollection<SceneAttributeSemantic> Values => _map.Values;

	public int Count => _map.Count;

	public bool IsReadOnly => false;

	public void Add(string key, SceneAttributeSemantic value)
	{
		_map.Add(key, value);
		Invalidate();
	}

	public bool ContainsKey(string key) => _map.ContainsKey(key);

	public bool Remove(string key)
	{
		bool removed = _map.Remove(key);
		if (removed)
			Invalidate();
		return removed;
	}

	public bool TryGetValue(string key, out SceneAttributeSemantic value) => _map.TryGetValue(key, out value);

	public void Add(KeyValuePair<string, SceneAttributeSemantic> item) => Add(item.Key, item.Value);

	public void Clear()
	{
		_map.Clear();
		Invalidate();
	}

	public bool Contains(KeyValuePair<string, SceneAttributeSemantic> item) =>
		_map.TryGetValue(item.Key, out var value) && value == item.Value;

	public void CopyTo(KeyValuePair<string, SceneAttributeSemantic>[] array, int arrayIndex) =>
		((ICollection<KeyValuePair<string, SceneAttributeSemantic>>)_map).CopyTo(array, arrayIndex);

	public bool Remove(KeyValuePair<string, SceneAttributeSemantic> item) =>
		Contains(item) && Remove(item.Key);

	public IEnumerator<KeyValuePair<string, SceneAttributeSemantic>> GetEnumerator() => _map.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// A visual that shows a 3D scene: the graph under <see cref="Root"/>, drawn by the engine's software rasterizer
/// into the area of the visual (see <c>SceneRasterizer</c> for the camera, the light and what is simplified).
/// </summary>
public sealed class SceneVisual : ContainerVisual
{
	SceneVisual(Compositor compositor) : base(compositor)
	{
		Define("Root", null);
	}

	public static SceneVisual Create(Compositor compositor) =>
		new SceneVisual(compositor ?? throw new ArgumentNullException(nameof(compositor)));

	public new SceneNode Root { get => Get<SceneNode>("Root"); set => Set("Root", value); }
}
