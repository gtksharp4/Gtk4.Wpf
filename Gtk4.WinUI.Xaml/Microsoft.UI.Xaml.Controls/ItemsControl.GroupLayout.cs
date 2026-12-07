using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>GroupHeaderPlacement and GroupPadding of the items panel (an ItemsStackPanel or ItemsWrapGrid) shape the groups.</summary>
public partial class ItemsControl
{
	(GroupHeaderPlacement Placement, Thickness Padding) GroupLayoutOfPanel() => _panelRoot switch
	{
		ItemsStackPanel stack => (stack.GroupHeaderPlacement, stack.GroupPadding),
		ItemsWrapGrid wrap => (wrap.GroupHeaderPlacement, wrap.GroupPadding),
		_ => (GroupHeaderPlacement.Top, default),
	};

	void ApplyGroupLayout(GroupItem group)
	{
		var (placement, padding) = GroupLayoutOfPanel();
		group.ApplyLayout(placement, padding);
	}

	internal void RefreshGroupLayout()
	{
		foreach (var group in _groupItems)
			ApplyGroupLayout(group);
	}
}

public partial class GroupItem
{
	internal void ApplyLayout(GroupHeaderPlacement placement, Thickness padding)
	{
		if (_host == null)
			return;
		_host.Orientation = placement == GroupHeaderPlacement.Left ? Orientation.Horizontal : Orientation.Vertical;
		_host.Padding = padding;
	}
}
