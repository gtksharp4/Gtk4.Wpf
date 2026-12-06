using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>A row of a <see cref="LoopingSelector"/>: it shows one item, highlighted while it is the selected one.</summary>
public sealed class LoopingSelectorItem : ContentControl
{
	internal LoopingSelectorItem()
	{
		HorizontalContentAlignment = HorizontalAlignment.Center;
		VerticalContentAlignment = VerticalAlignment.Center;
	}

	/// <summary>The index of the shown item in the selector's Items; -1 while the row is empty.</summary>
	internal int ItemIndex { get; set; } = -1;

	/// <summary>The selector the row belongs to.</summary>
	internal LoopingSelector? Selector { get; set; }
}

/// <summary>
/// The panel the rows of a <see cref="LoopingSelector"/> sit on: a canvas that tells a scroll host where the rows
/// start. Its vertical snap points are regular, one per row (the row height the selector sets), and it has no
/// horizontal ones.
/// </summary>
public sealed class LoopingSelectorPanel : Canvas, IScrollSnapPointsInfo
{
	EventHandler<object>? _horizontalChanged;
	EventHandler<object>? _verticalChanged;
	float _rowHeight;

	internal LoopingSelectorPanel()
	{
	}

	public bool AreHorizontalSnapPointsRegular => false;

	public bool AreVerticalSnapPointsRegular => true;

	public event EventHandler<object> HorizontalSnapPointsChanged
	{
		add => _horizontalChanged += value;
		remove => _horizontalChanged -= value;
	}

	public event EventHandler<object> VerticalSnapPointsChanged
	{
		add => _verticalChanged += value;
		remove => _verticalChanged -= value;
	}

	/// <summary>No horizontal snap points exist, so the list is empty; the vertical ones are regular.</summary>
	public IReadOnlyList<float> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment) =>
		Array.Empty<float>();

	/// <summary>The row height for the vertical orientation (0 for the horizontal one, which has none).</summary>
	public float GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out float offset)
	{
		offset = 0;
		return orientation == Orientation.Vertical ? _rowHeight : 0;
	}

	internal void SetRowHeight(float height)
	{
		if (_rowHeight == height)
			return;
		_rowHeight = height;
		_verticalChanged?.Invoke(this, null!);
	}
}
