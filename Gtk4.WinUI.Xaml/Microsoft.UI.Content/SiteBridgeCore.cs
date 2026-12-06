using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using global::Windows.Graphics;

namespace Microsoft.UI.Content;

/// <summary>
/// What the desktop site bridges share. A bridge stands for a native child (or popup) window of a layer window: GTK has
/// no such window, so the bridge is a <see cref="ChildSiteLink"/> in the island of the parent window. Its rectangle
/// (device pixels, in the client area of the parent) becomes the link's size and transform in device-independent
/// pixels; Show, Hide, Enable and Disable become the site state of the hosted island; the overlay host of
/// <c>DesktopWindowXamlSource</c> follows that state. The bridge's <see cref="WindowId"/> is its own, unique value,
/// never an id <c>AppWindow.GetFromWindowId</c> finds: there is no native handle behind it.
/// </summary>
sealed class SiteBridgeCore
{
	static readonly object Gate = new object();
	static readonly List<SiteBridgeCore> All = new List<SiteBridgeCore>();
	static ulong _nextId = 0x4000_0000_0000_0000UL;

	readonly Microsoft.UI.Composition.ContainerVisual _placement;
	ContentSizePolicy _policy;
	RectInt32 _rect;
	bool _closed;
	Action? _unhookWindow;

	SiteBridgeCore(DispatcherQueue? queue, Window window, ContentIsland parent, bool followsWindow)
	{
		DispatcherQueue = queue!;
		Window = window;
		Parent = parent;
		_placement = window.Compositor.CreateContainerVisual();
		Link = ChildSiteLink.Create(parent, _placement);
		Link.SetSiteState(hidden: true);
		lock (Gate)
		{
			Id = ++_nextId;
			All.Add(this);
		}
		Link.Closed += Close;
		Link.RequestedSizeChanged += OnRequestedSize;
		if (followsWindow)
			FollowWindow();
	}

	public ulong Id { get; }

	public DispatcherQueue DispatcherQueue { get; }

	public Window Window { get; }

	public ContentIsland Parent { get; }

	public ChildSiteLink Link { get; }

	public bool IsClosed => _closed;

	public bool IsVisible { get; private set; }

	public bool IsEnabled { get; private set; } = true;

	public ContentSizePolicy Policy => _policy;

	public RectInt32 Rect => _rect;

	public ContentLayoutDirection? DirectionOverride { get; private set; }

	public float ScaleOverride { get; private set; }

	/// <summary>Raised when the bridge is closed (by Dispose or because its parent closed).</summary>
	public event Action? Closed;

	/// <summary>Raised when the z-order among the bridges of a window changed.</summary>
	public static event Action<Window>? ZOrderChanged;

	/// <summary>Creates the core under the island of the window <paramref name="parentWindowId"/>.</summary>
	public static SiteBridgeCore ForWindow(DispatcherQueue? queue, WindowId parentWindowId, bool followsWindow)
	{
		var window = AppWindow.WindowOf(parentWindowId);
		if (window == null)
			throw new ArgumentException("No window of this layer has this id.", nameof(parentWindowId));
		return new SiteBridgeCore(queue ?? DispatcherQueue.GetForCurrentThread(), window, window.XamlRoot.ContentIsland,
			followsWindow);
	}

	/// <summary>Creates the core as a popup of <paramref name="parent"/>.</summary>
	public static SiteBridgeCore ForIsland(ContentIsland parent)
	{
		var window = parent.RootWindow;
		if (window == null)
			throw new InvalidOperationException("The parent island is not shown in a window.");
		return new SiteBridgeCore(parent.DispatcherQueue, window, parent, false);
	}

	public static SiteBridgeCore? Find(ulong id)
	{
		lock (Gate)
			return All.Find(b => b.Id == id);
	}

	public void Connect(ContentIsland content)
	{
		if (_closed)
			throw new ObjectDisposedException(nameof(SiteBridgeCore));
		Link.Connect(content);
	}

	/// <summary>Places the bridge at <paramref name="rect"/> in device pixels of the parent's client area.</summary>
	public void MoveAndResize(RectInt32 rect)
	{
		Check();
		_rect = rect;
		float scale = Math.Max(Window.DisplayScale, 0.01f);
		Link.ActualSize = new Vector2(rect.Width / scale, rect.Height / scale);
		Link.LocalToParentTransformMatrix = Matrix4x4.CreateTranslation(rect.X / scale, rect.Y / scale, 0);
	}

	public void Show()
	{
		Check();
		IsVisible = true;
		Link.SetSiteState(hidden: false);
	}

	public void Hide()
	{
		Check();
		IsVisible = false;
		Link.SetSiteState(hidden: true);
	}

	public void Enable()
	{
		Check();
		IsEnabled = true;
		Link.SetSiteState(disabled: false);
	}

	public void Disable()
	{
		Check();
		IsEnabled = false;
		Link.SetSiteState(disabled: true);
	}

	public void SetScaleOverride(float scale)
	{
		Check();
		ScaleOverride = scale;
		Link.SetScaleOverride(scale);
	}

	public void SetDirectionOverride(ContentLayoutDirection? direction)
	{
		Check();
		DirectionOverride = direction;
		Link.SetDirectionOverride(direction);
	}

	public void SetPolicy(ContentSizePolicy policy)
	{
		Check();
		_policy = policy;
		if (policy == ContentSizePolicy.ResizeContentToParentWindow)
			FitToParent();
		else if (policy == ContentSizePolicy.ResizeParentWindowToContent)
			OnRequestedSize();
	}

	public void MoveInZOrderAtTop() => Reorder(list => { list.Remove(this); list.Add(this); });

	public void MoveInZOrderAtBottom() => Reorder(list => { list.Remove(this); list.Insert(0, this); });

	/// <summary>Moves below another bridge of the same window; an id that is no such bridge fails.</summary>
	public void MoveInZOrderBelow(WindowId windowId)
	{
		var other = Find(windowId.Value);
		if (other == null || !ReferenceEquals(other.Window, Window))
			throw new ArgumentException("The id is not that of a bridge in the same window.", nameof(windowId));
		Reorder(list =>
		{
			list.Remove(this);
			list.Insert(Math.Max(0, list.IndexOf(other)), this);
		});
	}

	/// <summary>The bridges of <paramref name="window"/>, bottom first.</summary>
	public static List<SiteBridgeCore> Of(Window window)
	{
		lock (Gate)
			return All.FindAll(b => ReferenceEquals(b.Window, window) && !b._closed);
	}

	void Reorder(Action<List<SiteBridgeCore>> change)
	{
		Check();
		lock (Gate)
		{
			// The z-order is the order of the registry among the bridges of this window.
			var mine = All.FindAll(b => ReferenceEquals(b.Window, Window));
			change(mine);
			All.RemoveAll(b => ReferenceEquals(b.Window, Window));
			All.AddRange(mine);
		}
		ZOrderChanged?.Invoke(Window);
	}

	void FollowWindow()
	{
		var parent = Parent;
		global::Windows.Foundation.TypedEventHandler<ContentIsland, ContentIslandStateChangedEventArgs> changed = (s, e) =>
		{
			if (_policy == ContentSizePolicy.ResizeContentToParentWindow && e.DidActualSizeChange)
				FitToParent();
		};
		parent.StateChanged += changed;
		_unhookWindow = () => parent.StateChanged -= changed;
	}

	void FitToParent()
	{
		float scale = Window.DisplayScale;
		var size = Parent.ActualSize;
		MoveAndResize(new RectInt32(0, 0, (int)Math.Round(size.X * scale), (int)Math.Round(size.Y * scale)));
	}

	/// <summary>The content asked for a size: with <see cref="ContentSizePolicy.ResizeParentWindowToContent"/> the window follows.</summary>
	void OnRequestedSize()
	{
		if (_closed || _policy != ContentSizePolicy.ResizeParentWindowToContent)
			return;
		var requested = Link.ConnectedIsland?.RequestedSize ?? Vector2.Zero;
		if (requested.X <= 0 || requested.Y <= 0)
			return;
		// AppWindow sizes are the logical pixels of GTK, which are the island's device-independent pixels.
		Window.AppWindow.ResizeClient(new SizeInt32((int)Math.Round(requested.X), (int)Math.Round(requested.Y)));
	}

	void Check()
	{
		if (_closed)
			throw new ObjectDisposedException("The bridge is closed.");
	}

	public void Close()
	{
		if (_closed)
			return;
		_closed = true;
		_unhookWindow?.Invoke();
		lock (Gate)
			All.Remove(this);
		Link.Closed -= Close;
		Link.RequestedSizeChanged -= OnRequestedSize;
		Link.Dispose();
		Closed?.Invoke();
		ZOrderChanged?.Invoke(Window);
	}
}
