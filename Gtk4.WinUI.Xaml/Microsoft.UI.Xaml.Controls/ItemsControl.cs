using System;
using System.Collections.Generic;
using Windows.Foundation.Collections;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A control that shows a collection of items, each in a container, laid out by a panel. Containers are created for
/// every item eagerly unless the panel virtualizes (a VirtualizingStackPanel or WrapGrid realizes only the containers in
/// view): otherwise a very long list costs one GTK widget tree per item. Item
/// changes of an <c>INotifyCollectionChanged</c> source are applied incrementally.
/// </summary>
[Markup.ContentProperty(Name = "Items")]
public partial class ItemsControl : Control
{
	readonly ItemCollection _items = new ItemCollection();
	readonly List<DependencyObject> _containers = new List<DependencyObject>();
	readonly List<object> _containerItems = new List<object>();
	VirtualizingPanel? _virtualOwner;
	readonly ItemsPresenter _presenter = new ItemsPresenter();
	Panel? _panelRoot;
	string? _displayPath;
	DataTemplate? _displayTemplate;

	public ItemsControl()
	{
		_groupStyles = new GroupStyleVector(this);
		var peer = (WpfC.ContentControl)Peer;
		peer.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
		peer.VerticalContentAlignment = Wpf.VerticalAlignment.Stretch;
		_items.VectorChanged += OnVectorChanged;
		ContentHost.Set(this, peer, _presenter);
		InstallPanel();
	}

	public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(ItemsSource), typeof(object), typeof(ItemsControl), new PropertyMetadata(null!, OnItemsSourceChanged));

	public static DependencyProperty ItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplate), typeof(DataTemplate), typeof(ItemsControl), new PropertyMetadata(null!, OnTemplateChanged));

	public static DependencyProperty ItemTemplateSelectorProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplateSelector), typeof(DataTemplateSelector), typeof(ItemsControl),
		new PropertyMetadata(null!, OnTemplateChanged));

	public static DependencyProperty ItemsPanelProperty { get; } = DependencyProperty.Register(
		nameof(ItemsPanel), typeof(ItemsPanelTemplate), typeof(ItemsControl),
		new PropertyMetadata(null!, OnItemsPanelChanged));

	public static DependencyProperty DisplayMemberPathProperty { get; } = DependencyProperty.Register(
		nameof(DisplayMemberPath), typeof(string), typeof(ItemsControl),
		new PropertyMetadata(string.Empty, OnTemplateChanged));

	public ItemCollection Items => _items;

	/// <summary>The collection the items come from. Set it only while <see cref="Items"/> is empty.</summary>
	public object ItemsSource
	{
		get => GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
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

	/// <summary>The panel the containers are laid out in. Default: a vertical StackPanel.</summary>
	public ItemsPanelTemplate ItemsPanel
	{
		get => (ItemsPanelTemplate)GetValue(ItemsPanelProperty);
		set => SetValue(ItemsPanelProperty, value);
	}

	/// <summary>A property of each item shown as text when there is no template.</summary>
	public string DisplayMemberPath
	{
		get => (string)GetValue(DisplayMemberPathProperty);
		set => SetValue(DisplayMemberPathProperty, value);
	}

	public Panel ItemsPanelRoot => _panelRoot!;

	internal ItemsPresenter Presenter => _presenter;

	internal IReadOnlyList<DependencyObject> Containers => _containers;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _presenter };

	internal override Wpf.FrameworkElement CreatePeer() => new PaddedContentControl();

	/// <summary>The panel used when <see cref="ItemsPanel"/> is not set.</summary>
	internal virtual Panel CreateDefaultPanel() => new StackPanel();

	public static ItemsControl ItemsControlFromItemContainer(DependencyObject container)
	{
		if (container == null) throw new ArgumentNullException(nameof(container));
		for (var node = container as FrameworkElement; node != null; node = node.ParentCore as FrameworkElement)
			if (node is ItemsControl owner && !ReferenceEquals(node, container))
				return owner.IndexFromContainer(container) >= 0 ? owner : null!;
		return null!;
	}

	public static ItemsControl GetItemsOwner(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		for (var node = element as FrameworkElement; node != null; node = node.ParentCore as FrameworkElement)
			if (node is ItemsControl owner && !ReferenceEquals(node, element))
				return ReferenceEquals(owner.ItemsPanelRoot, element) ? owner : null!;
		return null!;
	}

	public object ItemFromContainer(DependencyObject container)
	{
		int index = container == null ? -1 : _containers.IndexOf(container);
		return index < 0 ? null! : _items[index];
	}

	public DependencyObject ContainerFromItem(object item)
	{
		int index = _items.IndexOf(item);
		return index < 0 ? null! : _containers[index];
	}

	public int IndexFromContainer(DependencyObject container) => container == null ? -1 : _containers.IndexOf(container);

	public DependencyObject ContainerFromIndex(int index) =>
		index >= 0 && index < _containers.Count ? _containers[index] : null!;

	protected virtual bool IsItemItsOwnContainerOverride(object item) => item is UIElement;

	protected virtual DependencyObject GetContainerForItemOverride() => new ItemContainerPresenter();

	/// <summary>Shows <paramref name="item"/> in <paramref name="element"/> with the item template.</summary>
	protected virtual void PrepareContainerForItemOverride(DependencyObject element, object item)
	{
		if (ReferenceEquals(element, item))
			return;
		if (element is ContentControl control)
		{
			control.ContentTemplate = EffectiveTemplate()!;
			control.ContentTemplateSelector = ItemTemplateSelector;
			control.Content = item;
		}
		else if (element is ItemContainerPresenter itemPresenter)
			itemPresenter.Prepare(item, EffectiveTemplate(), ItemTemplateSelector);
		else if (element is ContentPresenter presenter)
		{
			presenter.ContentTemplate = EffectiveTemplate()!;
			presenter.ContentTemplateSelector = ItemTemplateSelector;
			presenter.Content = item;
		}
	}

	protected virtual void ClearContainerForItemOverride(DependencyObject element, object item)
	{
		if (ReferenceEquals(element, item))
			return;
		if (element is ContentControl control)
			control.Content = null!;
		else if (element is ContentPresenter presenter)
			presenter.Content = null!;
	}

	protected virtual void OnItemsChanged(object e)
	{
	}

	protected virtual void OnItemTemplateChanged(DataTemplate oldItemTemplate, DataTemplate newItemTemplate)
	{
	}

	protected virtual void OnItemTemplateSelectorChanged(
		DataTemplateSelector oldItemTemplateSelector, DataTemplateSelector newItemTemplateSelector)
	{
	}

	/// <summary>Called after a container was created and inserted (or kept) at <paramref name="index"/>.</summary>
	internal virtual void OnContainerAdded(DependencyObject container, object item, int index)
	{
	}

	/// <summary>
	/// Called before the containers follow a change of the items: the old item of a removal or replacement, or all old
	/// items of a reset, are still known here.
	/// </summary>
	internal virtual void OnItemsSynchronizing(
		IVectorChangedEventArgs e, object? oldItem, IReadOnlyList<object>? oldItems)
	{
	}

	/// <summary>Called after the containers were synchronised with the items.</summary>
	internal virtual void OnItemsSynchronized(IVectorChangedEventArgs e)
	{
	}

	DataTemplate? EffectiveTemplate()
	{
		if (ItemTemplate != null)
			return ItemTemplate;
		string path = DisplayMemberPath;
		if (string.IsNullOrEmpty(path))
			return null;
		if (_displayTemplate == null || _displayPath != path)
		{
			_displayPath = path;
			_displayTemplate = new DataTemplate();
			_displayTemplate.TreeFactory = _ =>
			{
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Data.Binding { Path = new PropertyPath(path) });
				return text;
			};
		}
		return _displayTemplate;
	}

	static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ItemsControl)d;
		if (e.NewValue != null && owner._items.HasLocalItems)
			throw new InvalidOperationException("Items must be empty before ItemsSource is set.");
		owner._items.SetSource(e.NewValue);
		owner.SyncIsGrouping();
	}

	static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ItemsControl)d;
		if (e.Property == ItemTemplateProperty)
			owner.OnItemTemplateChanged((DataTemplate)e.OldValue, (DataTemplate)e.NewValue);
		else if (e.Property == ItemTemplateSelectorProperty)
			owner.OnItemTemplateSelectorChanged((DataTemplateSelector)e.OldValue, (DataTemplateSelector)e.NewValue);
		owner.RebuildContainers();
	}

	static void OnItemsPanelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ItemsControl)d).InstallPanel();

	void InstallPanel()
	{
		var panel = ItemsPanel?.Instantiate(null) as Panel ?? CreateDefaultPanel();
		bool restructure = _virtualOwner != null || _grouped;
		if (_panelRoot != null)
		{
			_panelRoot.Children.Clear();
			_panelRoot.SetItemsHost(false);
		}
		_panelRoot = panel;
		panel.SetItemsHost(true);
		_presenter.SetPanel(panel);
		if (restructure || panel is VirtualizingPanel || CurrentGroups() != null)
		{
			RebuildContainers();
			return;
		}
		foreach (var container in _containers)
			if (container is UIElement element)
				panel.Children.Add(element);
	}

	DependencyObject CreateContainer(object item, int index)
	{
		DependencyObject? container = null;
		bool prepared = false;
		bool own = IsItemItsOwnContainerOverride(item);
		if (!own)
			container = ChooseContainer(item, index, out prepared);
		container ??= own ? (DependencyObject)item : GetContainerForItemOverride();
		if (!prepared)
			PrepareContainerForItemOverride(container, item);
		ApplyContainerStyle(container, item, true);
		return container;
	}

	void InsertContainer(int index)
	{
		object item = _items[index];
		if (_virtualOwner != null)
		{
			_containers.Insert(index, null!);
			_containerItems.Insert(index, item);
			return;
		}
		var container = CreateContainer(item, index);
		_containers.Insert(index, container);
		_containerItems.Insert(index, item);
		_panelRoot!.Children.Insert(index, (UIElement)container);
		OnContainerAdded(container, item, index);
	}

	void RemoveContainer(int index)
	{
		var container = _containers[index];
		object item = _containerItems[index];
		_containers.RemoveAt(index);
		_containerItems.RemoveAt(index);
		if (container == null)
			return;
		if (_virtualOwner != null)
			_panelRoot!.Children.Remove((UIElement)container);
		else
			_panelRoot!.Children.RemoveAt(index);
		ClearContainerForItemOverride(container, item);
	}

	void RebuildContainers()
	{
		_panelRoot!.Children.Clear();
		for (int i = 0; i < _containers.Count; i++)
			if (_containers[i] != null)
				ClearContainerForItemOverride(_containers[i], _containerItems[i]);
		_containers.Clear();
		_containerItems.Clear();
		_recycled.Clear();
		ResetGroups();
		_virtualOwner?.DetachOwner();
		_virtualOwner = null;
		var groups = CurrentGroups();
		if (groups != null)
			BuildGroups(groups);
		else if (_panelRoot is VirtualizingPanel panel)
		{
			_virtualOwner = panel;
			for (int i = 0; i < _items.Count; i++)
			{
				_containers.Add(null!);
				_containerItems.Add(_items[i]);
			}
			panel.AttachOwner(this);
		}
		else
			for (int i = 0; i < _items.Count; i++)
				InsertContainer(i);
		SyncIsGrouping();
	}

	void OnVectorChanged(IObservableVector<object> sender, IVectorChangedEventArgs e)
	{
		int index = (int)e.Index;
		object? oldItem = null;
		IReadOnlyList<object>? oldItems = null;
		switch (e.CollectionChange)
		{
			case CollectionChange.ItemRemoved:
			case CollectionChange.ItemChanged:
				oldItem = _containerItems[index];
				break;
			case CollectionChange.Reset:
				oldItems = _containerItems.ToArray();
				break;
		}
		OnItemsSynchronizing(e, oldItem, oldItems);
		bool regroup = _grouped || CurrentGroups() != null;
		var generatorChange = BeginGeneratorChange(e);
		switch (regroup ? CollectionChange.Reset : e.CollectionChange)
		{
			case CollectionChange.ItemInserted:
				InsertContainer(index);
				break;
			case CollectionChange.ItemRemoved:
				RemoveContainer(index);
				break;
			case CollectionChange.ItemChanged:
				RemoveContainer(index);
				InsertContainer(index);
				break;
			default:
				RebuildContainers();
				break;
		}
		EndGeneratorChange(generatorChange);
		OnItemsChanged(e);
		OnItemsSynchronized(e);
	}
}
