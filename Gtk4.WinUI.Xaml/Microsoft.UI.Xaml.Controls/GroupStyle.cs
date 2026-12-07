using System.ComponentModel;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// How the groups of a grouped items source look: the header (<see cref="HeaderTemplate"/>,
/// <see cref="HeaderTemplateSelector"/>, <see cref="HeaderContainerStyle"/>), the container of the group
/// (<see cref="ContainerStyle"/>), the panel its items are laid out in and whether an empty group is left out. The
/// first style of <c>ItemsControl.GroupStyle</c> applies to the groups (a single level of grouping).
/// </summary>
public class GroupStyle : INotifyPropertyChanged
{
	Style? _containerStyle;
	StyleSelector? _containerStyleSelector;
	Style? _headerContainerStyle;
	DataTemplate? _headerTemplate;
	DataTemplateSelector? _headerTemplateSelector;
	bool _hidesIfEmpty;
	ItemsPanelTemplate? _panel;

	public GroupStyle()
	{
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>The style of the <see cref="GroupItem"/> that holds a group.</summary>
	public Style ContainerStyle
	{
		get => _containerStyle!;
		set => Set(ref _containerStyle, value, nameof(ContainerStyle));
	}

	public StyleSelector ContainerStyleSelector
	{
		get => _containerStyleSelector!;
		set => Set(ref _containerStyleSelector, value, nameof(ContainerStyleSelector));
	}

	/// <summary>The style of the header container (a ListViewHeaderItem or GridViewHeaderItem).</summary>
	public Style HeaderContainerStyle
	{
		get => _headerContainerStyle!;
		set => Set(ref _headerContainerStyle, value, nameof(HeaderContainerStyle));
	}

	public DataTemplate HeaderTemplate
	{
		get => _headerTemplate!;
		set => Set(ref _headerTemplate, value, nameof(HeaderTemplate));
	}

	public DataTemplateSelector HeaderTemplateSelector
	{
		get => _headerTemplateSelector!;
		set => Set(ref _headerTemplateSelector, value, nameof(HeaderTemplateSelector));
	}

	/// <summary>True to leave out the header and the container of a group that has no items.</summary>
	public bool HidesIfEmpty
	{
		get => _hidesIfEmpty;
		set => Set(ref _hidesIfEmpty, value, nameof(HidesIfEmpty));
	}

	/// <summary>The panel the items of a group are laid out in; the control's default panel when not set.</summary>
	public ItemsPanelTemplate Panel
	{
		get => _panel!;
		set => Set(ref _panel, value, nameof(Panel));
	}

	void Set<T>(ref T field, T value, string name)
	{
		if (Equals(field, value))
			return;
		field = value;
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}

/// <summary>Chooses the <see cref="GroupStyle"/> of a group. Override <c>SelectGroupStyleCore</c>.</summary>
public class GroupStyleSelector
{
	public GroupStyleSelector()
	{
	}

	public GroupStyle SelectGroupStyle(object group, uint level) => SelectGroupStyleCore(group, level);

	protected virtual GroupStyle SelectGroupStyleCore(object group, uint level) => null!;
}

/// <summary>The base of the header containers of a grouped ListView or GridView.</summary>
public class ListViewBaseHeaderItem : ContentControl
{
	internal ListViewBaseHeaderItem()
	{
	}
}

public class ListViewHeaderItem : ListViewBaseHeaderItem
{
	public ListViewHeaderItem()
	{
	}
}

public class GridViewHeaderItem : ListViewBaseHeaderItem
{
	public GridViewHeaderItem()
	{
	}
}

/// <summary>
/// The container of one group of a grouped items control: it shows the group's header container and, below it, the
/// panel with the containers of the group's items. Its <c>Content</c> is the group object; the header and the panel are
/// built by the items control, so the control's own presentation of the content is not used.
/// </summary>
public partial class GroupItem : ContentControl
{
	StackPanel? _host;

	public GroupItem()
	{
	}

	internal ListViewBaseHeaderItem? Header { get; private set; }

	internal Panel? ItemsHost { get; private set; }

	internal void Setup(ListViewBaseHeaderItem? header, Panel items)
	{
		Header = header;
		ItemsHost = items;
		_host = new StackPanel();
		if (header != null)
			_host.Children.Add(header);
		_host.Children.Add(items);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _host);
	}

	internal override void PresentContent(object? value)
	{
		if (_host != null)
			ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _host);
	}

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			if (_host != null)
				yield return _host;
		}
	}
}
