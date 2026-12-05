using System;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.DataTransfer.DragDrop;
using Windows.Foundation;
using Windows.Graphics.Imaging;

namespace Microsoft.UI.Xaml;

public delegate void DragEventHandler(object sender, DragEventArgs e);

/// <summary>Lets a drag handler finish asynchronously; the drag waits until every deferral is completed.</summary>
public sealed class DragOperationDeferral
{
	Action? _completed;

	internal DragOperationDeferral(Action completed)
	{
		_completed = completed;
	}

	public void Complete() => global::System.Threading.Interlocked.Exchange(ref _completed, null)?.Invoke();
}

/// <summary>
/// The feedback of the drag source. The drag image is not drawn (the layer has no drag overlay); the members take
/// the values so that a handler can set them.
/// </summary>
public sealed class DragUI
{
	internal DragUI()
	{
	}

	public void SetContentFromBitmapImage(BitmapImage bitmapImage) => ContentSet = true;

	public void SetContentFromBitmapImage(BitmapImage bitmapImage, Point anchorPoint) => ContentSet = true;

	public void SetContentFromSoftwareBitmap(SoftwareBitmap softwareBitmap) => ContentSet = true;

	public void SetContentFromSoftwareBitmap(SoftwareBitmap softwareBitmap, Point anchorPoint) => ContentSet = true;

	public void SetContentFromDataPackage() => ContentSet = true;

	internal bool ContentSet { get; private set; }
}

/// <summary>
/// The feedback a drop target gives. It is stored for the handler and the drag session; the layer draws no drag
/// caption or glyph.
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
	}

	public void SetContentFromBitmapImage(BitmapImage bitmapImage)
	{
	}

	public void SetContentFromBitmapImage(BitmapImage bitmapImage, Point anchorPoint)
	{
	}

	public void SetContentFromSoftwareBitmap(SoftwareBitmap softwareBitmap)
	{
	}

	public void SetContentFromSoftwareBitmap(SoftwareBitmap softwareBitmap, Point anchorPoint)
	{
	}
}

/// <summary>The arguments of DragEnter, DragOver, DragLeave and Drop.</summary>
public sealed class DragEventArgs : RoutedEventArgs
{
	readonly DragSession _session;
	readonly Point _host;
	DataPackage _data;

	internal DragEventArgs(DragSession session, Point hostPosition, DragDropModifiers modifiers, object original)
	{
		_session = session;
		_host = hostPosition;
		_data = session.Data;
		Modifiers = modifiers;
		OriginalSource = original;
	}

	/// <summary>The operation the target accepts; None until a handler sets it.</summary>
	public DataPackageOperation AcceptedOperation { get; set; }

	public DataPackageOperation AllowedOperations => _session.AllowedOperations;

	public DataPackage Data
	{
		get => _data;
		set => _data = value ?? throw new ArgumentNullException(nameof(value));
	}

	public DataPackageView DataView => _data.GetView();

	public DragUIOverride DragUIOverride { get; } = new DragUIOverride();

	public bool Handled { get; set; }

	public DragDropModifiers Modifiers { get; }

	public DragOperationDeferral GetDeferral() => _session.TakeDeferral();

	public Point GetPosition(UIElement relativeTo) => relativeTo == null ? _host : relativeTo.HostToLocal(_host);
}

/// <summary>The arguments of DragStarting: fill <see cref="Data"/>, or set <see cref="Cancel"/>.</summary>
public sealed class DragStartingEventArgs : RoutedEventArgs
{
	readonly DragSession _session;
	readonly Point _host;

	internal DragStartingEventArgs(DragSession session, Point hostPosition)
	{
		_session = session;
		_host = hostPosition;
		AllowedOperations = DataPackageOperation.Copy | DataPackageOperation.Move | DataPackageOperation.Link;
	}

	public DataPackageOperation AllowedOperations { get; set; }

	public bool Cancel { get; set; }

	public DataPackage Data => _session.Data;

	public DragUI DragUI { get; } = new DragUI();

	public DragOperationDeferral GetDeferral() => _session.TakeDeferral();

	public Point GetPosition(UIElement relativeTo) => relativeTo == null ? _host : relativeTo.HostToLocal(_host);
}

public sealed class DropCompletedEventArgs : RoutedEventArgs
{
	internal DropCompletedEventArgs(DataPackageOperation result)
	{
		DropResult = result;
	}

	public DataPackageOperation DropResult { get; }
}
