using System;
using System.Collections.Generic;

namespace System.Windows.Controls;

/// <summary>Defines the width of a column in a <see cref="Grid"/>.</summary>
public class ColumnDefinition : FrameworkContentElement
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
		((ColumnDefinition)d).Owner?.OnTrackLengthChanged();

	/// <summary>Width of the column. Default is <c>1*</c> (one star).</summary>
	public GridLength Width
	{
		get => (GridLength)GetValue(WidthProperty)!;
		set => SetValue(WidthProperty, value);
	}

	// The grid whose children's slot caps read this track; told when the length changes.
	internal Grid? Owner { get; set; }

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
	public double ActualWidth { get; internal set; }

	/// <summary>Gets or sets the shared-size group name. Stored only: sizes are not shared across columns.</summary>
	public string? SharedSizeGroup { get; set; }
}

/// <summary>Defines the height of a row in a <see cref="Grid"/>.</summary>
public class RowDefinition : FrameworkContentElement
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
		((RowDefinition)d).Owner?.OnTrackLengthChanged();

	/// <summary>Height of the row. Default is <c>1*</c> (one star).</summary>
	public GridLength Height
	{
		get => (GridLength)GetValue(HeightProperty)!;
		set => SetValue(HeightProperty, value);
	}

	// The grid whose children's slot caps read this track; told when the length changes.
	internal Grid? Owner { get; set; }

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
	public double ActualHeight { get; internal set; }

	/// <summary>Gets or sets the shared-size group name. Stored only: sizes are not shared across rows.</summary>
	public string? SharedSizeGroup { get; set; }
}

/// <summary>Collection of <see cref="ColumnDefinition"/> items.</summary>
public sealed class ColumnDefinitionCollection : List<ColumnDefinition> { }

/// <summary>Collection of <see cref="RowDefinition"/> items.</summary>
public sealed class RowDefinitionCollection : List<RowDefinition> { }
