using System;
using System.Collections.Generic;

namespace System.Windows.Controls;

/// <summary>Defines the width of a column in a <see cref="Grid"/>.</summary>
public class ColumnDefinition : DefinitionBase
{
	/// <summary>Identifies <see cref="Width"/>.</summary>
	public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
		nameof(Width), typeof(GridLength), typeof(ColumnDefinition),
		new PropertyMetadata(new GridLength(1.0, GridUnitType.Star), OnTrackChanged));

	/// <summary>Identifies <see cref="MinWidth"/>.</summary>
	public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(
		nameof(MinWidth), typeof(double), typeof(ColumnDefinition), new PropertyMetadata(0.0, OnTrackChanged));

	/// <summary>Identifies <see cref="MaxWidth"/>.</summary>
	public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.Register(
		nameof(MaxWidth), typeof(double), typeof(ColumnDefinition),
		new PropertyMetadata(double.PositiveInfinity, OnTrackChanged));

	static void OnTrackChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((DefinitionBase)d).Owner?.OnTrackLengthChanged();

	/// <summary>Width of the column. Default is <c>1*</c> (one star).</summary>
	public GridLength Width
	{
		get => (GridLength)GetValue(WidthProperty)!;
		set => SetValue(WidthProperty, value);
	}

	/// <summary>Minimum column width in pixels.</summary>
	public double MinWidth
	{
		get => (double)GetValue(MinWidthProperty)!;
		set => SetValue(MinWidthProperty, value);
	}

	/// <summary>Maximum column width in pixels.</summary>
	public double MaxWidth
	{
		get => (double)GetValue(MaxWidthProperty)!;
		set => SetValue(MaxWidthProperty, value);
	}

	/// <summary>Gets the rendered width, set by the grid's last arrange pass (0 before it).</summary>
	public double ActualWidth
	{
		get => Owner?.LiveSharedSize(this, true) ?? _actualWidth;
		internal set => _actualWidth = value;
	}

	double _actualWidth;
}

/// <summary>Defines the height of a row in a <see cref="Grid"/>.</summary>
public class RowDefinition : DefinitionBase
{
	/// <summary>Identifies <see cref="Height"/>.</summary>
	public static readonly DependencyProperty HeightProperty = DependencyProperty.Register(
		nameof(Height), typeof(GridLength), typeof(RowDefinition),
		new PropertyMetadata(new GridLength(1.0, GridUnitType.Star), OnTrackChanged));

	/// <summary>Identifies <see cref="MinHeight"/>.</summary>
	public static readonly DependencyProperty MinHeightProperty = DependencyProperty.Register(
		nameof(MinHeight), typeof(double), typeof(RowDefinition), new PropertyMetadata(0.0, OnTrackChanged));

	/// <summary>Identifies <see cref="MaxHeight"/>.</summary>
	public static readonly DependencyProperty MaxHeightProperty = DependencyProperty.Register(
		nameof(MaxHeight), typeof(double), typeof(RowDefinition),
		new PropertyMetadata(double.PositiveInfinity, OnTrackChanged));

	static void OnTrackChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((DefinitionBase)d).Owner?.OnTrackLengthChanged();

	/// <summary>Height of the row. Default is <c>1*</c> (one star).</summary>
	public GridLength Height
	{
		get => (GridLength)GetValue(HeightProperty)!;
		set => SetValue(HeightProperty, value);
	}

	/// <summary>Minimum row height in pixels.</summary>
	public double MinHeight
	{
		get => (double)GetValue(MinHeightProperty)!;
		set => SetValue(MinHeightProperty, value);
	}

	/// <summary>Maximum row height in pixels.</summary>
	public double MaxHeight
	{
		get => (double)GetValue(MaxHeightProperty)!;
		set => SetValue(MaxHeightProperty, value);
	}

	/// <summary>Gets the rendered height, set by the grid's last arrange pass (0 before it).</summary>
	public double ActualHeight
	{
		get => Owner?.LiveSharedSize(this, false) ?? _actualHeight;
		internal set => _actualHeight = value;
	}

	double _actualHeight;
}

/// <summary>The base of <see cref="ColumnDefinition"/> and <see cref="RowDefinition"/>.</summary>
public abstract class DefinitionBase : FrameworkContentElement
{
	/// <summary>Identifies <see cref="SharedSizeGroup"/>.</summary>
	public static readonly DependencyProperty SharedSizeGroupProperty = DependencyProperty.Register(
		nameof(SharedSizeGroup), typeof(string), typeof(DefinitionBase),
		new PropertyMetadata(null, (d, _) => ((DefinitionBase)d).Owner?.OnTrackLengthChanged()));

	internal DefinitionBase() { }

	/// <summary>
	/// Gets or sets the shared-size group name. Tracks of one name under a
	/// <see cref="Grid.IsSharedSizeScopeProperty"/> element size alike.
	/// </summary>
	public string? SharedSizeGroup
	{
		get => (string?)GetValue(SharedSizeGroupProperty);
		set => SetValue(SharedSizeGroupProperty, value);
	}

	// The grid whose children's slot caps read this track; told when the length changes.
	internal Grid? Owner { get; set; }

	// WPF's PrivateConnectChild / PrivateDisconnectChild: the grid is the logical parent.
	internal void Connect(Grid grid)
	{
		Owner = grid;
		SetLogicalParent(grid);
	}

	internal void Disconnect(Grid grid)
	{
		if (ReferenceEquals(Owner, grid)) Owner = null;
		if (ReferenceEquals(Parent, grid)) SetLogicalParent(null);
	}
}

/// <summary>Collection of <see cref="ColumnDefinition"/> items; the grid is their logical parent.</summary>
public sealed class ColumnDefinitionCollection : System.Collections.ObjectModel.Collection<ColumnDefinition>
{
	readonly Grid _owner;

	internal ColumnDefinitionCollection(Grid owner) => _owner = owner;

	/// <inheritdoc/>
	protected override void InsertItem(int index, ColumnDefinition item)
	{
		Adopt(item);
		base.InsertItem(index, item);
		_owner.OnTrackLengthChanged();
	}

	/// <inheritdoc/>
	protected override void SetItem(int index, ColumnDefinition item)
	{
		var old = this[index];
		if (!ReferenceEquals(old, item)) Adopt(item);
		base.SetItem(index, item);
		if (!ReferenceEquals(old, item)) old.Disconnect(_owner);
		_owner.OnTrackLengthChanged();
	}

	/// <inheritdoc/>
	protected override void RemoveItem(int index)
	{
		var old = this[index];
		base.RemoveItem(index);
		old.Disconnect(_owner);
		_owner.OnTrackLengthChanged();
	}

	/// <inheritdoc/>
	protected override void ClearItems()
	{
		foreach (var item in this) item.Disconnect(_owner);
		base.ClearItems();
		_owner.OnTrackLengthChanged();
	}

	void Adopt(ColumnDefinition item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		if (item.Parent != null && !ReferenceEquals(item.Parent, _owner))
			throw new ArgumentException("Specified element is already the logical child of another element.");
		item.Connect(_owner);
	}
}

/// <summary>Collection of <see cref="RowDefinition"/> items; the grid is their logical parent.</summary>
public sealed class RowDefinitionCollection : System.Collections.ObjectModel.Collection<RowDefinition>
{
	readonly Grid _owner;

	internal RowDefinitionCollection(Grid owner) => _owner = owner;

	/// <inheritdoc/>
	protected override void InsertItem(int index, RowDefinition item)
	{
		Adopt(item);
		base.InsertItem(index, item);
		_owner.OnTrackLengthChanged();
	}

	/// <inheritdoc/>
	protected override void SetItem(int index, RowDefinition item)
	{
		var old = this[index];
		if (!ReferenceEquals(old, item)) Adopt(item);
		base.SetItem(index, item);
		if (!ReferenceEquals(old, item)) old.Disconnect(_owner);
		_owner.OnTrackLengthChanged();
	}

	/// <inheritdoc/>
	protected override void RemoveItem(int index)
	{
		var old = this[index];
		base.RemoveItem(index);
		old.Disconnect(_owner);
		_owner.OnTrackLengthChanged();
	}

	/// <inheritdoc/>
	protected override void ClearItems()
	{
		foreach (var item in this) item.Disconnect(_owner);
		base.ClearItems();
		_owner.OnTrackLengthChanged();
	}

	void Adopt(RowDefinition item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		if (item.Parent != null && !ReferenceEquals(item.Parent, _owner))
			throw new ArgumentException("Specified element is already the logical child of another element.");
		item.Connect(_owner);
	}
}
