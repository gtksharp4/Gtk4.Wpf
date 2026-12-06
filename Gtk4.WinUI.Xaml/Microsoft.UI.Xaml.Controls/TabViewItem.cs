using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// One tab of a <see cref="TabView"/>. Its Header, IconSource and close button are drawn in the tab strip by the
/// TabView; its Content is shown in the content area while the tab is selected, so the content is never parented to
/// the item itself.
/// </summary>
public partial class TabViewItem : ListViewItem
{
	TypedEventHandler<TabViewItem, TabViewTabCloseRequestedEventArgs>? _closeRequested;

	public TabViewItem()
	{
		MinWidth = 0;
		MinHeight = 0;
		Padding = new Thickness(0);
	}

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(TabViewItem), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(TabViewItem), new PropertyMetadata(null!));

	public static DependencyProperty IconSourceProperty { get; } = DependencyProperty.Register(
		nameof(IconSource), typeof(IconSource), typeof(TabViewItem), new PropertyMetadata(null!));

	public static DependencyProperty IsClosableProperty { get; } = DependencyProperty.Register(
		nameof(IsClosable), typeof(bool), typeof(TabViewItem), new PropertyMetadata(true));

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public IconSource IconSource
	{
		get => (IconSource)GetValue(IconSourceProperty);
		set => SetValue(IconSourceProperty, value);
	}

	/// <summary>Whether the tab shows a close button (the TabView raises the close request; it never removes the tab).</summary>
	public bool IsClosable
	{
		get => (bool)GetValue(IsClosableProperty);
		set => SetValue(IsClosableProperty, value);
	}

	public event TypedEventHandler<TabViewItem, TabViewTabCloseRequestedEventArgs> CloseRequested
	{
		add => _closeRequested += value;
		remove => _closeRequested -= value;
	}

	internal TabView? Owner { get; set; }

	internal void RaiseCloseRequested(TabViewTabCloseRequestedEventArgs args) => _closeRequested?.Invoke(this, args);

	// The content belongs to the TabView's content area, not to the item.
	internal override void PresentContent(object? value)
	{
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => global::System.Array.Empty<DependencyObject>();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMemberToPeer(dp, value);
		if (dp == IsSelectedProperty)
			Owner?.OnItemSelectedChanged(this, (bool)value!);
		else if (dp == ContentProperty || dp == ContentTemplateProperty || dp == ContentTemplateSelectorProperty)
			Owner?.OnItemContentChanged(this);
		else if (dp == HeaderProperty || dp == HeaderTemplateProperty || dp == IconSourceProperty
			|| dp == IsClosableProperty)
			Owner?.OnItemHeaderChanged(this);
	}
}
