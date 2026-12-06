using System;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public enum SnapPointsAlignment
{
	Near = 0,
	Center = 1,
	Far = 2,
}

/// <summary>A panel that reports the snap points of its items.</summary>
public interface IScrollSnapPointsInfo
{
	bool AreHorizontalSnapPointsRegular { get; }

	bool AreVerticalSnapPointsRegular { get; }

	event EventHandler<object> HorizontalSnapPointsChanged;

	event EventHandler<object> VerticalSnapPointsChanged;

	global::System.Collections.Generic.IReadOnlyList<float> GetIrregularSnapPoints(
		Orientation orientation, SnapPointsAlignment alignment);

	float GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out float offset);
}

public enum GeneratorDirection
{
	Forward = 0,
	Backward = 1,
}

/// <summary>
/// A place among the generated (realized) items: <see cref="Index"/> is the index among the realized items of the
/// nearest one at or before the place (-1 before the first), <see cref="Offset"/> the number of unrealized items
/// from there to the place.
/// </summary>
public struct GeneratorPosition
{
	public GeneratorPosition(int index, int offset)
	{
		Index = index;
		Offset = offset;
	}

	public int Index { get; set; }

	public int Offset { get; set; }

	public override bool Equals(object? o) => o is GeneratorPosition other && other.Index == Index && other.Offset == Offset;

	public override int GetHashCode() => Index.GetHashCode() * 397 ^ Offset.GetHashCode();

	public override string ToString() => "GeneratorPosition (" + Index + "," + Offset + ")";
}

public delegate void ItemsChangedEventHandler(object sender, ItemsChangedEventArgs e);

/// <summary>What changed in the items of a generator: the action (as a NotifyCollectionChangedAction value) and where.</summary>
public sealed class ItemsChangedEventArgs
{
	internal ItemsChangedEventArgs(
		int action, GeneratorPosition position, GeneratorPosition oldPosition, int itemCount, int itemUICount)
	{
		Action = action;
		Position = position;
		OldPosition = oldPosition;
		ItemCount = itemCount;
		ItemUICount = itemUICount;
	}

	public int Action { get; }

	public int ItemCount { get; }

	public int ItemUICount { get; }

	public GeneratorPosition OldPosition { get; }

	public GeneratorPosition Position { get; }
}
