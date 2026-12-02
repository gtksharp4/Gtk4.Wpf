using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

[Markup.ContentProperty(Name = "Children")]
public class Panel : FrameworkElement
{
	protected Panel()
	{
		Children = new UIElementCollection(OnChildInserted, OnChildRemoved);
	}

	public static DependencyProperty BackgroundProperty { get; } = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(Panel), new PropertyMetadata(null!));

	public UIElementCollection Children { get; }

	public Brush Background
	{
		get => (Brush)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Grid();

	internal override IEnumerable<DependencyObject> LogicalChildren => Children;

	internal virtual void OnChildrenChanged()
	{
	}

	void OnChildInserted(int index, UIElement child)
	{
		((WpfC.Panel)Peer).Children.Insert(index, child.Peer);
		(child as FrameworkElement)?.SetParentCore(this);
		OnChildrenChanged();
	}

	void OnChildRemoved(int index, UIElement child)
	{
		((WpfC.Panel)Peer).Children.Remove(child.Peer);
		if (child is FrameworkElement fe)
		{
			fe.SetExtraMargin(default);
			fe.SetParentCore(null);
		}
		OnChildrenChanged();
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == BackgroundProperty && Peer is WpfC.Panel panel)
			panel.Background = ((Brush?)value).ToWpf();
	}
}

public enum Orientation
{
	Vertical = 0,
	Horizontal = 1,
}

public class StackPanel : Panel
{
	public StackPanel()
	{
	}

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(StackPanel), new PropertyMetadata(Orientation.Vertical));

	public static DependencyProperty SpacingProperty { get; } = DependencyProperty.Register(
		nameof(Spacing), typeof(double), typeof(StackPanel), new PropertyMetadata(0.0));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(StackPanel), new PropertyMetadata(default(Thickness)));

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	public double Spacing
	{
		get => (double)GetValue(SpacingProperty);
		set => SetValue(SpacingProperty, value);
	}

	/// <summary>Stored only: the WPF stack panel has no padding (a documented gap).</summary>
	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.StackPanel();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == OrientationProperty)
		{
			((WpfC.StackPanel)Peer).Orientation =
				(Orientation)value! == Orientation.Horizontal ? WpfC.Orientation.Horizontal : WpfC.Orientation.Vertical;
			ApplySpacing();
			Peer.InvalidateMeasure();
		}
		else if (dp == SpacingProperty)
		{
			ApplySpacing();
			Peer.InvalidateMeasure();
		}
	}

	internal override void OnChildrenChanged() => ApplySpacing();

	// WPF's StackPanel has no spacing, so every child but the first gets the gap as extra margin.
	void ApplySpacing()
	{
		double gap = Spacing;
		bool horizontal = Orientation == Orientation.Horizontal;
		for (int i = 0; i < Children.Count; i++)
		{
			if (Children[i] is not FrameworkElement child)
				continue;
			child.SetExtraMargin(i == 0 || gap == 0
				? default
				: horizontal ? new Thickness(gap, 0, 0, 0) : new Thickness(0, gap, 0, 0));
		}
	}
}

public class Grid : Panel
{
	public Grid()
	{
		RowDefinitions = new RowDefinitionCollection(
			(i, d) => { ((WpfC.Grid)Peer).RowDefinitions.Insert(i, d.Peer); d.Owner = this; },
			(i, d) => { ((WpfC.Grid)Peer).RowDefinitions.Remove(d.Peer); d.Owner = null; });
		ColumnDefinitions = new ColumnDefinitionCollection(
			(i, d) => { ((WpfC.Grid)Peer).ColumnDefinitions.Insert(i, d.Peer); d.Owner = this; },
			(i, d) => { ((WpfC.Grid)Peer).ColumnDefinitions.Remove(d.Peer); d.Owner = null; });
	}

	public static DependencyProperty RowProperty { get; } = DependencyProperty.RegisterAttached(
		"Row", typeof(int), typeof(Grid), new PropertyMetadata(0, (d, e) => Apply(d, p => WpfC.Grid.SetRow(p, (int)e.NewValue))));

	public static DependencyProperty ColumnProperty { get; } = DependencyProperty.RegisterAttached(
		"Column", typeof(int), typeof(Grid), new PropertyMetadata(0, (d, e) => Apply(d, p => WpfC.Grid.SetColumn(p, (int)e.NewValue))));

	public static DependencyProperty RowSpanProperty { get; } = DependencyProperty.RegisterAttached(
		"RowSpan", typeof(int), typeof(Grid), new PropertyMetadata(1, (d, e) => Apply(d, p => WpfC.Grid.SetRowSpan(p, (int)e.NewValue))));

	public static DependencyProperty ColumnSpanProperty { get; } = DependencyProperty.RegisterAttached(
		"ColumnSpan", typeof(int), typeof(Grid), new PropertyMetadata(1, (d, e) => Apply(d, p => WpfC.Grid.SetColumnSpan(p, (int)e.NewValue))));

	public static DependencyProperty RowSpacingProperty { get; } = DependencyProperty.Register(
		nameof(RowSpacing), typeof(double), typeof(Grid), new PropertyMetadata(0.0));

	public static DependencyProperty ColumnSpacingProperty { get; } = DependencyProperty.Register(
		nameof(ColumnSpacing), typeof(double), typeof(Grid), new PropertyMetadata(0.0));

	public RowDefinitionCollection RowDefinitions { get; }

	public ColumnDefinitionCollection ColumnDefinitions { get; }

	/// <summary>Stored only: the WPF grid has no cell spacing.</summary>
	public double RowSpacing
	{
		get => (double)GetValue(RowSpacingProperty);
		set => SetValue(RowSpacingProperty, value);
	}

	/// <summary>Stored only: the WPF grid has no cell spacing.</summary>
	public double ColumnSpacing
	{
		get => (double)GetValue(ColumnSpacingProperty);
		set => SetValue(ColumnSpacingProperty, value);
	}

	public static int GetRow(FrameworkElement element) => (int)Check(element).GetValue(RowProperty);

	public static void SetRow(FrameworkElement element, int value) => Check(element).SetValue(RowProperty, value);

	public static int GetColumn(FrameworkElement element) => (int)Check(element).GetValue(ColumnProperty);

	public static void SetColumn(FrameworkElement element, int value) =>
		Check(element).SetValue(ColumnProperty, value);

	public static int GetRowSpan(FrameworkElement element) => (int)Check(element).GetValue(RowSpanProperty);

	public static void SetRowSpan(FrameworkElement element, int value) =>
		Check(element).SetValue(RowSpanProperty, value);

	public static int GetColumnSpan(FrameworkElement element) => (int)Check(element).GetValue(ColumnSpanProperty);

	public static void SetColumnSpan(FrameworkElement element, int value) =>
		Check(element).SetValue(ColumnSpanProperty, value);

	static FrameworkElement Check(FrameworkElement element) =>
		element ?? throw new ArgumentNullException(nameof(element));

	static void Apply(DependencyObject d, Action<Wpf.UIElement> apply)
	{
		if (d is UIElement element)
			apply(element.Peer);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Grid();
}

[Markup.ContentProperty(Name = "Height")]
public sealed class RowDefinition : DependencyObject
{
	public RowDefinition()
	{
	}

	public static DependencyProperty HeightProperty { get; } = DependencyProperty.Register(
		nameof(Height), typeof(GridLength), typeof(RowDefinition), new PropertyMetadata(new GridLength(1, GridUnitType.Star)));

	public static DependencyProperty MinHeightProperty { get; } = DependencyProperty.Register(
		nameof(MinHeight), typeof(double), typeof(RowDefinition), new PropertyMetadata(0.0));

	public static DependencyProperty MaxHeightProperty { get; } = DependencyProperty.Register(
		nameof(MaxHeight), typeof(double), typeof(RowDefinition), new PropertyMetadata(double.PositiveInfinity));

	public GridLength Height
	{
		get => (GridLength)GetValue(HeightProperty);
		set => SetValue(HeightProperty, value);
	}

	public double MinHeight
	{
		get => (double)GetValue(MinHeightProperty);
		set => SetValue(MinHeightProperty, value);
	}

	public double MaxHeight
	{
		get => (double)GetValue(MaxHeightProperty);
		set => SetValue(MaxHeightProperty, value);
	}

	public double ActualHeight => Peer.ActualHeight;

	internal WpfC.RowDefinition Peer { get; } = new WpfC.RowDefinition();

	internal Grid? Owner { get; set; }

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == HeightProperty) Peer.Height = ((GridLength)newValue!).ToWpf();
		else if (dp == MinHeightProperty) Peer.MinHeight = (double)newValue!;
		else if (dp == MaxHeightProperty) Peer.MaxHeight = (double)newValue!;
	}
}

[Markup.ContentProperty(Name = "Width")]
public sealed class ColumnDefinition : DependencyObject
{
	public ColumnDefinition()
	{
	}

	public static DependencyProperty WidthProperty { get; } = DependencyProperty.Register(
		nameof(Width), typeof(GridLength), typeof(ColumnDefinition), new PropertyMetadata(new GridLength(1, GridUnitType.Star)));

	public static DependencyProperty MinWidthProperty { get; } = DependencyProperty.Register(
		nameof(MinWidth), typeof(double), typeof(ColumnDefinition), new PropertyMetadata(0.0));

	public static DependencyProperty MaxWidthProperty { get; } = DependencyProperty.Register(
		nameof(MaxWidth), typeof(double), typeof(ColumnDefinition), new PropertyMetadata(double.PositiveInfinity));

	public GridLength Width
	{
		get => (GridLength)GetValue(WidthProperty);
		set => SetValue(WidthProperty, value);
	}

	public double MinWidth
	{
		get => (double)GetValue(MinWidthProperty);
		set => SetValue(MinWidthProperty, value);
	}

	public double MaxWidth
	{
		get => (double)GetValue(MaxWidthProperty);
		set => SetValue(MaxWidthProperty, value);
	}

	public double ActualWidth => Peer.ActualWidth;

	internal WpfC.ColumnDefinition Peer { get; } = new WpfC.ColumnDefinition();

	internal Grid? Owner { get; set; }

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == WidthProperty) Peer.Width = ((GridLength)newValue!).ToWpf();
		else if (dp == MinWidthProperty) Peer.MinWidth = (double)newValue!;
		else if (dp == MaxWidthProperty) Peer.MaxWidth = (double)newValue!;
	}
}
