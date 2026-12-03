using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

public enum TreeViewSelectionMode
{
	None = 0,
	Single = 1,
	Multiple = 2,
}

public sealed class TreeViewItemInvokedEventArgs
{
	internal TreeViewItemInvokedEventArgs(object invokedItem)
	{
		InvokedItem = invokedItem;
	}

	public bool Handled { get; set; }

	public object InvokedItem { get; }
}

public sealed class TreeViewExpandingEventArgs
{
	internal TreeViewExpandingEventArgs(TreeViewNode node, object item)
	{
		Node = node;
		Item = item;
	}

	public object Item { get; }

	public TreeViewNode Node { get; }
}

public sealed class TreeViewCollapsedEventArgs
{
	internal TreeViewCollapsedEventArgs(TreeViewNode node, object item)
	{
		Node = node;
		Item = item;
	}

	public object Item { get; }

	public TreeViewNode Node { get; }
}

public sealed class TreeViewSelectionChangedEventArgs
{
	internal TreeViewSelectionChangedEventArgs(IList<object> added, IList<object> removed)
	{
		AddedItems = added;
		RemovedItems = removed;
	}

	public IList<object> AddedItems { get; }

	public IList<object> RemovedItems { get; }
}

/// <summary>The read-only layout values of a TreeViewItem: expander glyph visibility and the indentation.</summary>
public class TreeViewItemTemplateSettings : DependencyObject
{
	public TreeViewItemTemplateSettings()
	{
	}

	public static DependencyProperty CollapsedGlyphVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(CollapsedGlyphVisibility), typeof(Visibility), typeof(TreeViewItemTemplateSettings),
		new PropertyMetadata(Visibility.Collapsed));

	public static DependencyProperty DragItemsCountProperty { get; } = DependencyProperty.Register(
		nameof(DragItemsCount), typeof(int), typeof(TreeViewItemTemplateSettings), new PropertyMetadata(0));

	public static DependencyProperty ExpandedGlyphVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(ExpandedGlyphVisibility), typeof(Visibility), typeof(TreeViewItemTemplateSettings),
		new PropertyMetadata(Visibility.Collapsed));

	public static DependencyProperty IndentationProperty { get; } = DependencyProperty.Register(
		nameof(Indentation), typeof(Thickness), typeof(TreeViewItemTemplateSettings),
		new PropertyMetadata(default(Thickness)));

	public Visibility CollapsedGlyphVisibility => (Visibility)GetValue(CollapsedGlyphVisibilityProperty);

	public int DragItemsCount => (int)GetValue(DragItemsCountProperty);

	public Visibility ExpandedGlyphVisibility => (Visibility)GetValue(ExpandedGlyphVisibilityProperty);

	public Thickness Indentation => (Thickness)GetValue(IndentationProperty);

	internal void Set(bool canExpand, bool expanded, int depth)
	{
		SetValue(CollapsedGlyphVisibilityProperty, canExpand && !expanded ? Visibility.Visible : Visibility.Collapsed);
		SetValue(ExpandedGlyphVisibilityProperty, canExpand && expanded ? Visibility.Visible : Visibility.Collapsed);
		SetValue(IndentationProperty, new Thickness(depth * 16, 0, 0, 0));
	}
}
