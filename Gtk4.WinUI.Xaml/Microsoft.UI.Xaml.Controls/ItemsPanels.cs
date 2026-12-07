using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The panel of a ListView. No virtualisation: it lays every container out, like a StackPanel.</summary>
public sealed partial class ItemsStackPanel : Panel
{
	public ItemsStackPanel()
	{
		HookItemsLayout();
	}

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(ItemsStackPanel), new PropertyMetadata(Orientation.Vertical));

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new SpacedStackPanel();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == OrientationProperty)
		{
			((SpacedStackPanel)Peer).Orientation =
				(Orientation)value! == Orientation.Horizontal ? WpfC.Orientation.Horizontal : WpfC.Orientation.Vertical;
			Peer.InvalidateMeasure();
		}
	}
}

/// <summary>
/// The panel of a GridView: containers flow along <see cref="Orientation"/> and wrap. ItemWidth and ItemHeight give
/// every cell a size. MaximumRowsOrColumns is stored only; see ItemsPanelLayout.cs for the cache, visible range and group properties.
/// </summary>
public partial class ItemsWrapGrid : Panel
{
	public ItemsWrapGrid()
	{
		HookItemsLayout();
		((WpfC.WrapPanel)Peer).Orientation = WpfC.Orientation.Vertical;
	}

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(ItemsWrapGrid), new PropertyMetadata(Orientation.Vertical));

	public static DependencyProperty ItemWidthProperty { get; } = DependencyProperty.Register(
		nameof(ItemWidth), typeof(double), typeof(ItemsWrapGrid), new PropertyMetadata(double.NaN));

	public static DependencyProperty ItemHeightProperty { get; } = DependencyProperty.Register(
		nameof(ItemHeight), typeof(double), typeof(ItemsWrapGrid), new PropertyMetadata(double.NaN));

	public static DependencyProperty MaximumRowsOrColumnsProperty { get; } = DependencyProperty.Register(
		nameof(MaximumRowsOrColumns), typeof(int), typeof(ItemsWrapGrid), new PropertyMetadata(-1));

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	public double ItemWidth
	{
		get => (double)GetValue(ItemWidthProperty);
		set => SetValue(ItemWidthProperty, value);
	}

	public double ItemHeight
	{
		get => (double)GetValue(ItemHeightProperty);
		set => SetValue(ItemHeightProperty, value);
	}

	public int MaximumRowsOrColumns
	{
		get => (int)GetValue(MaximumRowsOrColumnsProperty);
		set => SetValue(MaximumRowsOrColumnsProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.WrapPanel();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfC.WrapPanel)Peer;
		if (dp == OrientationProperty)
		{
			peer.Orientation =
				(Orientation)value! == Orientation.Horizontal ? WpfC.Orientation.Horizontal : WpfC.Orientation.Vertical;
			peer.InvalidateMeasure();
		}
		else if (dp == ItemWidthProperty || dp == ItemHeightProperty)
		{
			peer.ItemWidth = ItemWidth;
			peer.ItemHeight = ItemHeight;
			ApplyItemSize();
		}
	}

	internal override void OnChildrenChanged() => ApplyItemSize();

	// The GTK flow box sizes cells by their content, so a fixed cell size is imposed on each child instead.
	void ApplyItemSize()
	{
		foreach (var child in Children)
		{
			if (child is not FrameworkElement element)
				continue;
			element.Peer.Width = double.IsNaN(ItemWidth) ? element.Width : ItemWidth;
			element.Peer.Height = double.IsNaN(ItemHeight) ? element.Height : ItemHeight;
		}
		Peer.InvalidateMeasure();
	}
}
