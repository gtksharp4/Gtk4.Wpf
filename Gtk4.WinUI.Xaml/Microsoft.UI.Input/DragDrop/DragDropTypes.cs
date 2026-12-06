using System;
using global::Windows.ApplicationModel.DataTransfer;
using global::Windows.Foundation;
using global::Windows.Graphics.Imaging;

namespace Microsoft.UI.Input.DragDrop;

[Flags]
public enum DragDropModifiers
{
	None = 0,
	Shift = 1,
	Control = 2,
	Alt = 4,
	LeftButton = 8,
	MiddleButton = 16,
	RightButton = 32,
}

public enum DragUIContentMode
{
	Auto = 0,
	Deferred = 1,
}

/// <summary>Where a drag is and what it carries, as a drop target sees it (position in the target island's coordinates).</summary>
public sealed class DragInfo
{
	internal DragInfo(DataPackageView data, Point position, DragDropModifiers modifiers, DataPackageOperation allowed)
	{
		Data = data;
		Position = position;
		Modifiers = modifiers;
		AllowedOperations = allowed;
	}

	public DataPackageOperation AllowedOperations { get; }

	public DataPackageView Data { get; }

	public DragDropModifiers Modifiers { get; }

	public Point Position { get; }
}

/// <summary>
/// The feedback a drop target gives. It is stored for the target and the operation; the layer draws no drag caption,
/// glyph or image.
/// </summary>
public sealed class DragUIOverride
{
	string _caption = string.Empty;

	internal DragUIOverride()
	{
		IsCaptionVisible = true;
		IsContentVisible = true;
		IsGlyphVisible = true;
	}

	public string Caption
	{
		get => _caption;
		set => _caption = value ?? string.Empty;
	}

	public bool IsCaptionVisible { get; set; }

	public bool IsContentVisible { get; set; }

	public bool IsGlyphVisible { get; set; }

	public void Clear()
	{
		Caption = string.Empty;
		IsCaptionVisible = true;
		IsContentVisible = true;
		IsGlyphVisible = true;
		ContentSet = false;
	}

	internal bool ContentSet { get; private set; }

	public void SetContentFromSoftwareBitmap(SoftwareBitmap bitmap)
	{
		if (bitmap == null)
			throw new ArgumentNullException(nameof(bitmap));
		ContentSet = true;
	}

	public void SetContentFromSoftwareBitmap(SoftwareBitmap bitmap, Point anchorPoint) =>
		SetContentFromSoftwareBitmap(bitmap);
}

/// <summary>What a drop target does for the drag over its island.</summary>
public interface IDropOperationTarget
{
	IAsyncOperation<DataPackageOperation> DropAsync(DragInfo dragInfo);

	IAsyncOperation<DataPackageOperation> EnterAsync(DragInfo dragInfo, DragUIOverride dragUIOverride);

	IAsyncAction LeaveAsync(DragInfo dragInfo);

	IAsyncOperation<DataPackageOperation> OverAsync(DragInfo dragInfo, DragUIOverride dragUIOverride);
}

public sealed class DropOperationTargetRequestedEventArgs
{
	internal DropOperationTargetRequestedEventArgs()
	{
	}

	internal IDropOperationTarget? Target { get; private set; }

	/// <summary>Names the target that takes this drag; none (null) means the island is no target.</summary>
	public void SetTarget(IDropOperationTarget target) => Target = target;
}
