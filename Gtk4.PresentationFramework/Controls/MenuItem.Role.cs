using System.Collections.Specialized;
using System.Reflection;

namespace System.Windows.Controls;

public partial class MenuItem
{
	// A small key type: WPF uses ComponentResourceKey(typeof(MenuItem), name); this layer has no such markup
	// extension, so each key is a distinct singleton compared by reference.
	sealed class MenuItemResourceKey : ResourceKey
	{
		readonly string _name;

		internal MenuItemResourceKey(string name) => _name = name;

		public override Assembly Assembly => typeof(MenuItem).Assembly;

		public override string ToString() => "MenuItem." + _name;
	}

	static readonly ResourceKey _topLevelHeaderTemplateKey = new MenuItemResourceKey(nameof(TopLevelHeaderTemplateKey));
	static readonly ResourceKey _topLevelItemTemplateKey = new MenuItemResourceKey(nameof(TopLevelItemTemplateKey));
	static readonly ResourceKey _submenuHeaderTemplateKey = new MenuItemResourceKey(nameof(SubmenuHeaderTemplateKey));
	static readonly ResourceKey _submenuItemTemplateKey = new MenuItemResourceKey(nameof(SubmenuItemTemplateKey));
	static readonly ResourceKey _separatorStyleKey = new MenuItemResourceKey(nameof(SeparatorStyleKey));

	/// <summary>Key of the template for a <see cref="MenuItemRole.TopLevelHeader"/> item.</summary>
	public static ResourceKey TopLevelHeaderTemplateKey => _topLevelHeaderTemplateKey;

	/// <summary>Key of the template for a <see cref="MenuItemRole.TopLevelItem"/> item.</summary>
	public static ResourceKey TopLevelItemTemplateKey => _topLevelItemTemplateKey;

	/// <summary>Key of the template for a <see cref="MenuItemRole.SubmenuHeader"/> item.</summary>
	public static ResourceKey SubmenuHeaderTemplateKey => _submenuHeaderTemplateKey;

	/// <summary>Key of the template for a <see cref="MenuItemRole.SubmenuItem"/> item.</summary>
	public static ResourceKey SubmenuItemTemplateKey => _submenuItemTemplateKey;

	/// <summary>Key of the style a <see cref="Separator"/> takes inside a menu.</summary>
	public static ResourceKey SeparatorStyleKey => _separatorStyleKey;

	static readonly DependencyPropertyKey _roleKey = DependencyProperty.RegisterReadOnly(
		nameof(Role), typeof(MenuItemRole), typeof(MenuItem), new PropertyMetadata(MenuItemRole.TopLevelItem));

	/// <summary>Identifies the read-only <see cref="Role"/> property.</summary>
	public static readonly DependencyProperty RoleProperty = _roleKey.DependencyProperty;

	/// <summary>Gets the role, derived from the parent (Menu or not) and from whether the item has sub-items.</summary>
	public MenuItemRole Role => (MenuItemRole)GetValue(RoleProperty)!;

	static readonly DependencyPropertyKey _isHighlightedKey = DependencyProperty.RegisterReadOnly(
		nameof(IsHighlighted), typeof(bool), typeof(MenuItem), new PropertyMetadata(false));

	/// <summary>Identifies the read-only <see cref="IsHighlighted"/> property.</summary>
	public static readonly DependencyProperty IsHighlightedProperty = _isHighlightedKey.DependencyProperty;

	/// <summary>Gets whether the item is highlighted; follows the pointer being over it.</summary>
	public bool IsHighlighted => (bool)GetValue(IsHighlightedProperty)!;

	/// <summary>Identifies the <see cref="Icon"/> property.</summary>
	public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
		nameof(Icon), typeof(object), typeof(MenuItem), new PropertyMetadata(null));

	/// <summary>Gets or sets the icon shown beside the header. Stored only.</summary>
	public object? Icon
	{
		get => GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	bool HasAnyItems
	{
		get
		{
			if (Items.Count > 0) return true;
			if (ItemsSource == null) return false;
			var e = ItemsSource.GetEnumerator();
			try { return e.MoveNext(); }
			finally { (e as IDisposable)?.Dispose(); }
		}
	}

	System.Collections.Specialized.INotifyCollectionChanged? _observedSource;

	void ObserveItemsSource()
	{
		if (_observedSource != null) _observedSource.CollectionChanged -= OnItemsChanged;
		_observedSource = ItemsSource as System.Collections.Specialized.INotifyCollectionChanged;
		if (_observedSource != null) _observedSource.CollectionChanged += OnItemsChanged;
	}

	// WPF MenuItem.UpdateRole: a header has sub-items and is not checkable; top-level means the parent is a Menu.
	void UpdateRole()
	{
		bool header = !IsCheckable && HasAnyItems;
		bool top = LogicalParent is Menu;
		SetValue(_roleKey, top
			? header ? MenuItemRole.TopLevelHeader : MenuItemRole.TopLevelItem
			: header ? MenuItemRole.SubmenuHeader : MenuItemRole.SubmenuItem);
	}

	void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateRole();

	internal override void OnLogicalParentChangedResources()
	{
		base.OnLogicalParentChangedResources();
		UpdateRole();
	}

	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == IsMouseOverProperty) SetValue(_isHighlightedKey, e.NewValue is true);
		else if (e.Property == IsCheckableProperty) UpdateRole();
		else if (e.Property == ItemsSourceProperty) { ObserveItemsSource(); UpdateRole(); }
	}

	/// <summary>
	/// Keeps a Style- or trigger-set template as the Template value without building it: the Fluent Role templates
	/// need an ItemsControl MenuItem with an ItemsPresenter-hosted Popup, which this GTK-button item is not.
	/// </summary>
	protected override void OnTemplateChanged(ControlTemplate? template)
	{
	}
}
