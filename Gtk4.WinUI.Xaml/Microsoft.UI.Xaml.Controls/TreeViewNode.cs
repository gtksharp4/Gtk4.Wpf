using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A node of a <see cref="TreeView"/>. A node tracks its parent, depth and children; once it is reachable from the
/// TreeView's RootNodes, changes to it (children, expansion, content) show in the tree.
/// </summary>
public class TreeViewNode : DependencyObject
{
	readonly NodeList _children;

	public TreeViewNode()
	{
		_children = new NodeList(this);
	}

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(object), typeof(TreeViewNode), new PropertyMetadata(null!, OnContentChanged));

	public static DependencyProperty DepthProperty { get; } = DependencyProperty.Register(
		nameof(Depth), typeof(int), typeof(TreeViewNode), new PropertyMetadata(-1));

	public static DependencyProperty HasChildrenProperty { get; } = DependencyProperty.Register(
		nameof(HasChildren), typeof(bool), typeof(TreeViewNode), new PropertyMetadata(false));

	public static DependencyProperty IsExpandedProperty { get; } = DependencyProperty.Register(
		nameof(IsExpanded), typeof(bool), typeof(TreeViewNode), new PropertyMetadata(false, OnIsExpandedChanged));

	public IList<TreeViewNode> Children => _children;

	public object Content
	{
		get => GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	public int Depth
	{
		get => (int)GetValue(DepthProperty);
		private set => SetValue(DepthProperty, value);
	}

	public bool HasChildren => (bool)GetValue(HasChildrenProperty);

	/// <summary>Whether children exist that are not added yet: the tree shows an expander and raises Expanding.</summary>
	public bool HasUnrealizedChildren
	{
		get => _hasUnrealizedChildren;
		set
		{
			if (_hasUnrealizedChildren == value)
				return;
			_hasUnrealizedChildren = value;
			Tree?.OnNodeChanged(this);
		}
	}

	public bool IsExpanded
	{
		get => (bool)GetValue(IsExpandedProperty);
		set => SetValue(IsExpandedProperty, value);
	}

	public TreeViewNode Parent { get; private set; } = null!;

	bool _hasUnrealizedChildren;

	/// <summary>The tree this node belongs to, through the hidden root node; null while detached.</summary>
	internal TreeView? Tree { get; set; }

	internal bool IsHiddenRoot { get; set; }

	TreeView? FindTree()
	{
		for (var n = this; n != null; n = n.Parent)
			if (n.Tree != null)
				return n.Tree;
		return null;
	}

	internal TreeView? OwnerTree => Tree ?? FindTree();

	internal void Attach(TreeViewNode? parent)
	{
		Parent = parent!;
		Retarget();
	}

	void Retarget()
	{
		Depth = Parent == null ? -1 : Parent.Depth + 1;
		foreach (var child in _children.Items)
			child.Retarget();
	}

	internal IReadOnlyList<TreeViewNode> ChildList => _children.Items;

	internal void SetHasChildren(bool has) => SetValue(HasChildrenProperty, has);

	static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((TreeViewNode)d).OwnerTree?.OnNodeChanged((TreeViewNode)d);

	static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((TreeViewNode)d).OwnerTree?.OnNodeExpandedChanged((TreeViewNode)d, (bool)e.NewValue);

	/// <summary>The observable child list: it keeps Parent, Depth and HasChildren right and tells the tree.</summary>
	sealed class NodeList : IList<TreeViewNode>
	{
		readonly TreeViewNode _owner;
		readonly List<TreeViewNode> _items = new List<TreeViewNode>();

		public NodeList(TreeViewNode owner)
		{
			_owner = owner;
		}

		public List<TreeViewNode> Items => _items;

		public int Count => _items.Count;

		public bool IsReadOnly => false;

		public TreeViewNode this[int index]
		{
			get => _items[index];
			set
			{
				if (value == null) throw new ArgumentNullException(nameof(value));
				Detach(_items[index]);
				Adopt(value);
				_items[index] = value;
				Changed();
			}
		}

		public void Add(TreeViewNode item) => Insert(_items.Count, item);

		public void Insert(int index, TreeViewNode item)
		{
			if (item == null) throw new ArgumentNullException(nameof(item));
			Adopt(item);
			_items.Insert(index, item);
			Changed();
		}

		public bool Remove(TreeViewNode item)
		{
			int index = _items.IndexOf(item);
			if (index < 0)
				return false;
			RemoveAt(index);
			return true;
		}

		public void RemoveAt(int index)
		{
			var gone = _items[index];
			_items.RemoveAt(index);
			Detach(gone);
			Changed();
		}

		public void Clear()
		{
			var gone = _items.ToArray();
			_items.Clear();
			foreach (var node in gone)
				Detach(node);
			Changed();
		}

		public bool Contains(TreeViewNode item) => _items.Contains(item);

		public int IndexOf(TreeViewNode item) => _items.IndexOf(item);

		public void CopyTo(TreeViewNode[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

		public IEnumerator<TreeViewNode> GetEnumerator() => _items.GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		void Adopt(TreeViewNode node)
		{
			if (node.Parent != null)
				throw new ArgumentException("The node already has a parent.", nameof(node));
			node.Attach(_owner);
		}

		void Detach(TreeViewNode node)
		{
			node.Attach(null);
			_owner.OwnerTree?.OnNodeDetached(node);
		}

		void Changed()
		{
			_owner.SetHasChildren(_items.Count > 0);
			_owner.OwnerTree?.OnChildrenChanged(_owner);
		}
	}
}
