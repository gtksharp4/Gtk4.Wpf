using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A tree of <see cref="TreeViewNode"/>s (RootNodes) or of data (ItemsSource, with the children of an item coming
/// from the ItemsSource of a TreeViewItem in the ItemTemplate). Every visible node gets one TreeViewItem row; there is
/// no virtualisation. A tap invokes the item, selects it (Single mode) or toggles it (Multiple mode, without the
/// checkbox or the parent/child cascade of WinUI), and then expands or collapses a node that has children unless
/// ItemInvoked was handled. Keyboard navigation, drag and drop and ItemContainerStyle are not implemented.
/// </summary>
public partial class TreeView : Control
{
	readonly TreeViewNode _root = new TreeViewNode { IsHiddenRoot = true };
	readonly List<TreeViewNode> _visible = new List<TreeViewNode>();
	readonly List<int> _rowDepth = new List<int>();
	readonly Dictionary<TreeViewNode, TreeViewItem> _containers =
		new Dictionary<TreeViewNode, TreeViewItem>(ReferenceEqualityComparer.Instance);
	readonly Dictionary<TreeViewNode, ChildSource> _childSources =
		new Dictionary<TreeViewNode, ChildSource>(ReferenceEqualityComparer.Instance);
	readonly List<TreeViewNode> _selected = new List<TreeViewNode>();
	readonly StackPanel _panel = new StackPanel();
	readonly ScrollViewer _scroll = new ScrollViewer();
	readonly ItemCollection _source = new ItemCollection();
	bool _syncing;
	bool _mirroring;
	TypedEventHandler<TreeView, TreeViewCollapsedEventArgs>? _collapsed;
	TypedEventHandler<TreeView, TreeViewExpandingEventArgs>? _expanding;
	TypedEventHandler<TreeView, TreeViewItemInvokedEventArgs>? _itemInvoked;
	TypedEventHandler<TreeView, TreeViewSelectionChangedEventArgs>? _selectionChanged;

	public TreeView()
	{
		_root.IsExpanded = true;
		_root.Tree = this;
		_scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		_scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
		_scroll.Content = _panel;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _scroll);
		_source.VectorChanged += OnSourceChanged;
		SelectedNodes = new SelectionList<TreeViewNode>(this, n => n, n => n);
		SelectedItems = new SelectionList<object>(this, ItemOf, FindNode);
	}

	public static DependencyProperty CanDragItemsProperty { get; } = DependencyProperty.Register(
		nameof(CanDragItems), typeof(bool), typeof(TreeView), new PropertyMetadata(false));

	public static DependencyProperty CanReorderItemsProperty { get; } = DependencyProperty.Register(
		nameof(CanReorderItems), typeof(bool), typeof(TreeView), new PropertyMetadata(true));

	public static DependencyProperty ItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplate), typeof(DataTemplate), typeof(TreeView), new PropertyMetadata(null!));

	public static DependencyProperty ItemTemplateSelectorProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplateSelector), typeof(DataTemplateSelector), typeof(TreeView), new PropertyMetadata(null!));

	public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(ItemsSource), typeof(object), typeof(TreeView), new PropertyMetadata(null!));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(TreeView), new PropertyMetadata(null!, OnSelectedItemChanged));

	public static DependencyProperty SelectionModeProperty { get; } = DependencyProperty.Register(
		nameof(SelectionMode), typeof(TreeViewSelectionMode), typeof(TreeView),
		new PropertyMetadata(TreeViewSelectionMode.Single));

	/// <summary>Stored only: there is no drag and drop.</summary>
	public bool CanDragItems
	{
		get => (bool)GetValue(CanDragItemsProperty);
		set => SetValue(CanDragItemsProperty, value);
	}

	/// <summary>Stored only: there is no drag and drop.</summary>
	public bool CanReorderItems
	{
		get => (bool)GetValue(CanReorderItemsProperty);
		set => SetValue(CanReorderItemsProperty, value);
	}

	public DataTemplate ItemTemplate
	{
		get => (DataTemplate)GetValue(ItemTemplateProperty);
		set => SetValue(ItemTemplateProperty, value);
	}

	public DataTemplateSelector ItemTemplateSelector
	{
		get => (DataTemplateSelector)GetValue(ItemTemplateSelectorProperty);
		set => SetValue(ItemTemplateSelectorProperty, value);
	}

	/// <summary>The data of the root nodes. Set it only while <see cref="RootNodes"/> is empty.</summary>
	public object ItemsSource
	{
		get => GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
	}

	public IList<TreeViewNode> RootNodes => _root.Children;

	/// <summary>The selected node's item: the node itself, or its Content when ItemsSource is used.</summary>
	public object SelectedItem
	{
		get => GetValue(SelectedItemProperty);
		set => SetValue(SelectedItemProperty, value);
	}

	public IList<object> SelectedItems { get; }

	public TreeViewNode SelectedNode
	{
		get => _selected.Count > 0 ? _selected[0] : null!;
		set => SetSelection(value == null ? Array.Empty<TreeViewNode>() : new[] { value });
	}

	public IList<TreeViewNode> SelectedNodes { get; }

	public TreeViewSelectionMode SelectionMode
	{
		get => (TreeViewSelectionMode)GetValue(SelectionModeProperty);
		set => SetValue(SelectionModeProperty, value);
	}

	public event TypedEventHandler<TreeView, TreeViewCollapsedEventArgs> Collapsed
	{
		add => _collapsed += value;
		remove => _collapsed -= value;
	}

	public event TypedEventHandler<TreeView, TreeViewExpandingEventArgs> Expanding
	{
		add => _expanding += value;
		remove => _expanding -= value;
	}

	public event TypedEventHandler<TreeView, TreeViewItemInvokedEventArgs> ItemInvoked
	{
		add => _itemInvoked += value;
		remove => _itemInvoked -= value;
	}

	public event TypedEventHandler<TreeView, TreeViewSelectionChangedEventArgs> SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	public void Expand(TreeViewNode value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		value.IsExpanded = true;
	}

	public void Collapse(TreeViewNode value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		value.IsExpanded = false;
	}

	/// <summary>Selects every visible node (Multiple mode only).</summary>
	public void SelectAll()
	{
		if (SelectionMode == TreeViewSelectionMode.Multiple)
			SetSelection(_visible.ToList());
	}

	public TreeViewNode NodeFromContainer(DependencyObject container) =>
		(container as TreeViewItem)?.Node!;

	public DependencyObject ContainerFromNode(TreeViewNode node) =>
		node != null && _containers.TryGetValue(node, out var item) && _visible.Contains(node) ? item : null!;

	public object ItemFromContainer(DependencyObject container) =>
		container is TreeViewItem { Node: { } node } ? ItemOf(node) : null!;

	public DependencyObject ContainerFromItem(object item)
	{
		var node = FindNode(item);
		return node == null ? null! : ContainerFromNode(node);
	}

	internal IReadOnlyList<TreeViewNode> VisibleNodes => _visible;

	internal UIElement RowsPanel => _panel;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _scroll };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMemberToPeer(dp);
		if (dp == ItemsSourceProperty)
		{
			if (value != null && _root.ChildList.Count > 0 && !_mirroring)
				throw new InvalidOperationException("RootNodes must be empty before ItemsSource is set.");
			_source.SetSource(value);
		}
		else if (dp == ItemTemplateProperty || dp == ItemTemplateSelectorProperty)
			RebuildAllRows();
		else if (dp == SelectionModeProperty)
			OnSelectionModeChanged((TreeViewSelectionMode)value!);
	}

	bool UsesItems => ItemsSource != null;

	object ItemOf(TreeViewNode node) => UsesItems || IsChildSourceNode(node) ? node.Content : node;

	bool IsChildSourceNode(TreeViewNode node) => node.Parent != null && _childSources.ContainsKey(node.Parent);

	TreeViewNode? FindNode(object? item)
	{
		if (item == null)
			return null;
		if (item is TreeViewNode node)
			return node;
		return AllNodes(_root).FirstOrDefault(n => Equals(n.Content, item));
	}

	static IEnumerable<TreeViewNode> AllNodes(TreeViewNode parent)
	{
		foreach (var child in parent.ChildList)
		{
			yield return child;
			foreach (var d in AllNodes(child))
				yield return d;
		}
	}

	// ItemsSource mirroring --------------------------------------------------------------------------------------

	TreeViewNode MakeNode(object data) => new TreeViewNode { Content = data };

	void OnSourceChanged(IObservableVector<object> sender, IVectorChangedEventArgs e)
	{
		_mirroring = true;
		try
		{
			int index = (int)e.Index;
			var children = _root.Children;
			switch (e.CollectionChange)
			{
				case CollectionChange.ItemInserted:
					children.Insert(index, MakeNode(_source[index]));
					break;
				case CollectionChange.ItemRemoved:
					children.RemoveAt(index);
					break;
				case CollectionChange.ItemChanged:
					children.RemoveAt(index);
					children.Insert(index, MakeNode(_source[index]));
					break;
				default:
					children.Clear();
					foreach (object item in _source)
						children.Add(MakeNode(item));
					break;
			}
		}
		finally
		{
			_mirroring = false;
		}
	}

	/// <summary>The data a TreeViewItem's ItemsSource gives a node, kept in step as nodes.</summary>
	sealed class ChildSource
	{
		readonly TreeViewNode _node;
		readonly INotifyCollectionChanged? _notify;
		readonly object _data;

		public ChildSource(TreeViewNode node, object data)
		{
			_node = node;
			_data = data;
			_notify = data as INotifyCollectionChanged;
			if (_notify != null)
				_notify.CollectionChanged += OnChanged;
			Resync();
		}

		public object Data => _data;

		public void Detach()
		{
			if (_notify != null)
				_notify.CollectionChanged -= OnChanged;
		}

		void Resync()
		{
			_node.Children.Clear();
			if (_data is IEnumerable items)
				foreach (object item in items)
					_node.Children.Add(new TreeViewNode { Content = item });
		}

		void OnChanged(object? sender, NotifyCollectionChangedEventArgs e)
		{
			switch (e.Action)
			{
				case NotifyCollectionChangedAction.Add when e.NewItems != null && e.NewStartingIndex >= 0:
					for (int i = 0; i < e.NewItems.Count; i++)
						_node.Children.Insert(e.NewStartingIndex + i, new TreeViewNode { Content = e.NewItems[i]! });
					break;
				case NotifyCollectionChangedAction.Remove when e.OldItems != null && e.OldStartingIndex >= 0:
					for (int i = 0; i < e.OldItems.Count; i++)
						_node.Children.RemoveAt(e.OldStartingIndex);
					break;
				default:
					Resync();
					break;
			}
		}
	}

	internal void OnItemItemsSourceChanged(TreeViewItem item)
	{
		var node = item.Node;
		if (node == null)
			return;
		if (_childSources.TryGetValue(node, out var old))
		{
			old.Detach();
			_childSources.Remove(node);
		}
		object? data = item.ItemsSource;
		if (data == null)
		{
			node.Children.Clear();
			return;
		}
		_childSources[node] = new ChildSource(node, data);
	}

	// Rows -----------------------------------------------------------------------------------------------------

	TreeViewItem Ensure(TreeViewNode node)
	{
		if (_containers.TryGetValue(node, out var existing))
			return existing;
		var item = CreateContainer(node);
		_containers[node] = item;
		item.Owner = this;
		item.Node = node;
		item.Tapped += OnItemTapped;
		item.SetSelectedFromOwner(_selected.Contains(node));
		if (item.ItemsSource != null)
			OnItemItemsSourceChanged(item);
		return item;
	}

	TreeViewItem CreateContainer(TreeViewNode node)
	{
		object? content = node.Content;
		if (content is TreeViewItem own)
			return ApplyItemContainerStyle(own, content);
		var template = content == null ? null : ItemTemplate ?? ItemTemplateSelector?.SelectTemplate(content);
		var root = template?.LoadContent();
		if (root is TreeViewItem fromTemplate)
		{
			fromTemplate.DataContext = content!;
			return ApplyItemContainerStyle(fromTemplate, content);
		}
		var item = new TreeViewItem { ContentTemplate = ItemContainers.Reusing(template, root)!, Content = content! };
		if (content != null && content is not UIElement)
			item.DataContext = content;
		return ApplyItemContainerStyle(item, content);
	}

	void InsertSubtree(ref int index, TreeViewNode node)
	{
		var item = Ensure(node);
		_visible.Insert(index, node);
		_rowDepth.Insert(index, node.Depth);
		_panel.Children.Insert(index, item);
		index++;
		item.Sync(node.IsExpanded);
		if (node.IsExpanded)
			foreach (var child in node.ChildList.ToArray())
				InsertSubtree(ref index, child);
	}

	void RemoveRow(int index)
	{
		_panel.Children.RemoveAt(index);
		_visible.RemoveAt(index);
		_rowDepth.RemoveAt(index);
	}

	/// <summary>Redoes the rows below <paramref name="parent"/> (which must be expanded and shown).</summary>
	void SyncChildren(TreeViewNode parent)
	{
		int start;
		int baseDepth;
		if (parent == _root)
		{
			start = 0;
			baseDepth = -1;
		}
		else
		{
			int at = _visible.IndexOf(parent);
			if (at < 0)
				return;
			start = at + 1;
			baseDepth = _rowDepth[at];
		}
		int end = start;
		while (end < _visible.Count && _rowDepth[end] > baseDepth)
			end++;
		for (int i = end - 1; i >= start; i--)
			RemoveRow(i);
		if (parent != _root && !parent.IsExpanded)
			return;
		int index = start;
		foreach (var child in parent.ChildList.ToArray())
			InsertSubtree(ref index, child);
	}

	void RebuildAllRows()
	{
		_containers.Clear();
		SyncChildren(_root);
	}

	internal void OnChildrenChanged(TreeViewNode parent)
	{
		if (parent != _root && _containers.TryGetValue(parent, out var item))
			item.Sync(parent.IsExpanded);
		if (parent == _root || (parent.IsExpanded && _visible.Contains(parent)))
			SyncChildren(parent);
	}

	internal void OnNodeDetached(TreeViewNode node)
	{
		var gone = new List<TreeViewNode> { node };
		gone.AddRange(AllNodes(node));
		var lost = _selected.Where(gone.Contains).ToList();
		foreach (var n in gone)
		{
			if (_containers.TryGetValue(n, out var item))
			{
				item.Owner = null;
				item.Node = null;
				_containers.Remove(n);
			}
			if (_childSources.TryGetValue(n, out var source))
			{
				source.Detach();
				_childSources.Remove(n);
			}
		}
		if (lost.Count > 0)
			SetSelection(_selected.Where(n => !lost.Contains(n)).ToList(), lost);
	}

	internal void OnNodeChanged(TreeViewNode node)
	{
		if (!_containers.TryGetValue(node, out var item))
			return;
		int index = _visible.IndexOf(node);
		if (index < 0)
			return;
		if (IsPresentationOf(item, node))
		{
			item.Sync(node.IsExpanded);
			return;
		}
		_containers.Remove(node);
		item.Owner = null;
		item.Node = null;
		_panel.Children.RemoveAt(index);
		var replacement = Ensure(node);
		_panel.Children.Insert(index, replacement);
		replacement.Sync(node.IsExpanded);
	}

	static bool IsPresentationOf(TreeViewItem item, TreeViewNode node) =>
		ReferenceEquals(item.DataContext, node.Content) || ReferenceEquals(item.Content, node.Content);

	internal void OnNodeExpandedChanged(TreeViewNode node, bool expanded)
	{
		if (node == _root)
			return;
		if (_containers.TryGetValue(node, out var item))
			item.Sync(expanded);
		if (expanded)
			_expanding?.Invoke(this, new TreeViewExpandingEventArgs(node, ItemOf(node)));
		if (_containers.TryGetValue(node, out item))
			item.Sync(node.IsExpanded);
		if (_visible.Contains(node))
			SyncChildren(node);
		if (!expanded)
			_collapsed?.Invoke(this, new TreeViewCollapsedEventArgs(node, ItemOf(node)));
	}

	// Invocation and selection ---------------------------------------------------------------------------------

	void OnItemTapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
	{
		if (sender is not TreeViewItem { Node: { } node } item || e.Handled || !IsEnabled || !item.IsEnabled)
			return;
		InvokeNode(node);
	}

	/// <summary>The tap logic: selection, ItemInvoked, then the expansion toggle.</summary>
	internal void InvokeNode(TreeViewNode node)
	{
		switch (SelectionMode)
		{
			case TreeViewSelectionMode.Single:
				SetSelection(new[] { node });
				break;
			case TreeViewSelectionMode.Multiple:
				SetSelection(_selected.Contains(node) ? _selected.Where(n => n != node).ToList()
					: _selected.Concat(new[] { node }).ToList());
				break;
		}
		var args = new TreeViewItemInvokedEventArgs(ItemOf(node));
		_itemInvoked?.Invoke(this, args);
		if (!args.Handled && (node.HasChildren || node.HasUnrealizedChildren))
			node.IsExpanded = !node.IsExpanded;
	}

	internal void OnItemSelectedChanged(TreeViewItem item, bool selected)
	{
		var node = item.Node;
		if (node == null || _syncing)
			return;
		bool now = _selected.Contains(node);
		if (selected == now)
			return;
		if (selected)
			SetSelection(SelectionMode == TreeViewSelectionMode.Multiple
				? _selected.Concat(new[] { node }).ToList() : new List<TreeViewNode> { node });
		else
			SetSelection(_selected.Where(n => n != node).ToList());
		item.SetSelectedFromOwner(_selected.Contains(node));
	}

	void OnSelectionModeChanged(TreeViewSelectionMode mode)
	{
		if (mode == TreeViewSelectionMode.None)
			SetSelection(Array.Empty<TreeViewNode>());
		else if (mode == TreeViewSelectionMode.Single && _selected.Count > 1)
			SetSelection(_selected.Take(1).ToList());
	}

	static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (TreeView)d;
		if (owner._syncing)
			return;
		var node = owner.FindNode(e.NewValue);
		owner.SetSelection(node == null ? Array.Empty<TreeViewNode>() : new[] { node });
	}

	void SetSelection(IList<TreeViewNode> target, IList<TreeViewNode>? alreadyRemoved = null)
	{
		if (SelectionMode == TreeViewSelectionMode.None)
			target = Array.Empty<TreeViewNode>();
		else if (SelectionMode == TreeViewSelectionMode.Single && target.Count > 1)
			target = target.Take(1).ToList();
		target = target.Distinct().ToList();
		var removed = _selected.Where(n => !target.Contains(n)).ToList();
		var added = target.Where(n => !_selected.Contains(n)).ToList();
		if (alreadyRemoved != null)
			removed = alreadyRemoved.Concat(removed).Distinct().ToList();
		if (removed.Count == 0 && added.Count == 0)
		{
			SyncSelectedProperty();
			return;
		}
		_selected.Clear();
		_selected.AddRange(target);
		_syncing = true;
		try
		{
			foreach (var node in removed.Concat(added))
				if (_containers.TryGetValue(node, out var item))
					item.SetSelectedFromOwner(_selected.Contains(node));
		}
		finally
		{
			_syncing = false;
		}
		SyncSelectedProperty();
#if !GTK4_UWP
		_selectionChanged?.Invoke(this, new TreeViewSelectionChangedEventArgs(
			added.Select(n => ItemOf(n)).ToList(), removed.Select(n => ItemOf(n)).ToList()));
#endif
	}

	void SyncSelectedProperty()
	{
		_syncing = true;
		try
		{
			SelectedItem = _selected.Count > 0 ? ItemOf(_selected[0]) : null!;
		}
		finally
		{
			_syncing = false;
		}
	}

	/// <summary>A live list over the selection: adding or removing an element changes the selection.</summary>
	sealed class SelectionList<T> : IList<T>
	{
		readonly TreeView _owner;
		readonly Func<TreeViewNode, T> _project;
		readonly Func<T, TreeViewNode?> _find;

		public SelectionList(TreeView owner, Func<TreeViewNode, T> project, Func<T, TreeViewNode?> find)
		{
			_owner = owner;
			_project = project;
			_find = find;
		}

		IEnumerable<T> Current => _owner._selected.Select(_project);

		public int Count => _owner._selected.Count;

		public bool IsReadOnly => false;

		public T this[int index]
		{
			get => _project(_owner._selected[index]);
			set => throw new NotSupportedException();
		}

		public void Add(T item)
		{
			var node = _find(item);
			if (node == null)
				return;
			_owner.SetSelection(_owner.SelectionMode == TreeViewSelectionMode.Multiple
				? _owner._selected.Concat(new[] { node }).ToList() : new List<TreeViewNode> { node });
		}

		public bool Remove(T item)
		{
			var node = _find(item);
			if (node == null || !_owner._selected.Contains(node))
				return false;
			_owner.SetSelection(_owner._selected.Where(n => n != node).ToList());
			return true;
		}

		public void Clear() => _owner.SetSelection(Array.Empty<TreeViewNode>());

		public bool Contains(T item) => Current.Contains(item);

		public int IndexOf(T item) => Current.ToList().IndexOf(item);

		public void CopyTo(T[] array, int arrayIndex) => Current.ToList().CopyTo(array, arrayIndex);

		public void Insert(int index, T item) => Add(item);

		public void RemoveAt(int index) => _owner.SetSelection(_owner._selected.Where((n, i) => i != index).ToList());

		public IEnumerator<T> GetEnumerator() => Current.ToList().GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}
}
