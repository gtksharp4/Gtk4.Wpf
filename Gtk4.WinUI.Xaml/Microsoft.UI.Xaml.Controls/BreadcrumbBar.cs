using System.Collections.Generic;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

public sealed class BreadcrumbBarItemClickedEventArgs
{
	internal BreadcrumbBarItemClickedEventArgs(int index, object item)
	{
		Index = index;
		Item = item;
	}

	public int Index { get; }

	public object Item { get; }
}

/// <summary>One crumb of a <see cref="BreadcrumbBar"/>: its Content is the item (shown through the bar's ItemTemplate).</summary>
public class BreadcrumbBarItem : ContentControl
{
	public BreadcrumbBarItem()
	{
		Padding = new Thickness(8, 0, 8, 0);
		VerticalContentAlignment = VerticalAlignment.Center;
		MinHeight = 32;
	}

	/// <summary>What a click of this crumb does (set by the bar; none for the current location), for the automation peer.</summary>
	internal global::System.Action? ClickAction { get; set; }
}

/// <summary>
/// The path to the current location: one crumb per item with chevrons between them, the last one (the current
/// location) in semibold and not clickable. A tap on any other crumb raises ItemClicked. When the items do not fit the
/// bar does not collapse them into an ellipsis menu; there is no keyboard navigation.
/// </summary>
public class BreadcrumbBar : Control
{
	readonly ItemCollection _items = new ItemCollection();
	readonly StackPanel _row = new StackPanel { Orientation = Orientation.Horizontal };
	readonly List<BreadcrumbBarItem> _crumbs = new List<BreadcrumbBarItem>();
	TypedEventHandler<BreadcrumbBar, BreadcrumbBarItemClickedEventArgs>? _itemClicked;

	public BreadcrumbBar()
	{
		_items.VectorChanged += OnItemsChanged;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _row);
	}

	public static DependencyProperty ItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplate), typeof(object), typeof(BreadcrumbBar), new PropertyMetadata(null!));

	public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(ItemsSource), typeof(object), typeof(BreadcrumbBar), new PropertyMetadata(null!));

	/// <summary>A DataTemplate or a DataTemplateSelector for the crumbs.</summary>
	public object ItemTemplate
	{
		get => GetValue(ItemTemplateProperty);
		set => SetValue(ItemTemplateProperty, value);
	}

	public object ItemsSource
	{
		get => GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
	}

	public event TypedEventHandler<BreadcrumbBar, BreadcrumbBarItemClickedEventArgs> ItemClicked
	{
		add => _itemClicked += value;
		remove => _itemClicked -= value;
	}

	/// <summary>The crumb element at <paramref name="index"/> (what a tap clicks).</summary>
	internal UIElement Crumb(int index) => _crumbs[index];

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _row };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Rebuild();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ItemsSourceProperty)
			_items.SetSource(value);
		else if (dp == ItemTemplateProperty)
			Rebuild();
	}

	void OnItemsChanged(IObservableVector<object> sender, IVectorChangedEventArgs e) => Rebuild();

	void Rebuild()
	{
		_row.Children.Clear();
		_crumbs.Clear();
		int last = _items.Count - 1;
		for (int i = 0; i < _items.Count; i++)
		{
			object item = _items[i];
			int index = i;
			var crumb = new BreadcrumbBarItem { Content = item };
			if (ItemTemplate is DataTemplate template)
				crumb.ContentTemplate = template;
			else if (ItemTemplate is DataTemplateSelector selector)
				crumb.ContentTemplate = selector.SelectTemplate(item);
			if (item is not UIElement)
				crumb.DataContext = item;
			bool current = i == last;
			crumb.FontWeight = new global::Windows.UI.Text.FontWeight(current ? (ushort)600 : (ushort)400);
			crumb.Foreground = FluentBrush.Get(this, current ? "TextFillColorPrimaryBrush" : "TextFillColorSecondaryBrush");
			if (!current)
			{
				crumb.ClickAction = () => _itemClicked?.Invoke(this, new BreadcrumbBarItemClickedEventArgs(index, item));
				crumb.Tapped += (s, e) =>
				{
					if (!IsEnabled)
						return;
					e.Handled = true;
					_itemClicked?.Invoke(this, new BreadcrumbBarItemClickedEventArgs(index, item));
				};
			}
			_crumbs.Add(crumb);
			_row.Children.Add(crumb);
			if (!current)
				_row.Children.Add(new TextBlock
				{
					Text = "\u203A", VerticalAlignment = VerticalAlignment.Center, FontSize = 16,
					Foreground = FluentBrush.Get(this, "TextFillColorSecondaryBrush"),
				});
		}
	}
}
