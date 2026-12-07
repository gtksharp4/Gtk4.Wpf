using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using global::Windows.Foundation;
using global::Windows.Foundation.Collections;

namespace Microsoft.UI.Content;

/// <summary>
/// A piece of content with a root visual, shown on a site. The island of a window (<c>XamlRoot.ContentIsland</c>)
/// follows the window and its GTK surface; an island made by <see cref="Create"/> is connected through a
/// <see cref="ChildSiteLink"/>, which places its root visual in the visual tree of the parent island and gives it its
/// size and transform. Closing an island notifies <see cref="FrameworkClosed"/> and then <see cref="Closed"/>.
/// The root visual belongs to the island once it is created: the layer sets its <c>IsVisible</c> (the island is
/// visible and its site is) and, for a connected island, its <c>IsHitTestVisible</c> (the site processes pointer
/// input) and <c>TransformMatrix</c> (the link's transform).
/// Not supported: the system composition members (<c>CreateForSystemVisual</c> and the like; <c>SystemBackdrop</c> is only kept),
/// popups, and native UI Automation hosting (<c>IsHitTestVisibleWhenTransparent</c> is only kept).
/// </summary>
public partial class ContentIsland : IDisposable, IClosableNotifier
{
	static readonly object Gate = new object();
	static readonly List<WeakReference<ContentIsland>> Islands = new List<WeakReference<ContentIsland>>();
	static ulong _lastId;

	readonly Visual _root;
	readonly ulong _id;
	readonly DispatcherQueue? _dispatcherQueue;
	readonly ContentIslandEnvironment _environment = new ContentIslandEnvironment();
	readonly List<ChildSiteLink> _children = new List<ChildSiteLink>();
	ContentCoordinateConverter? _converter;
	IPropertySet? _customProperties;
	ChildSiteLink? _link;
	IslandState _state = IslandState.Default;
	Vector2 _requestedSize;
	bool _closed;
	bool _enabled = true;
	bool _visible = true;
	int _deferrals;
	IslandChanges _pending;
	TypedEventHandler<ContentIsland, ContentIslandStateChangedEventArgs>? _stateChanged;
	ClosableNotifierHandler? _closedHandlers;
	ClosableNotifierHandler? _frameworkClosedHandlers;

	ContentIsland(Visual root, Xaml.Window? window = null)
	{
		_root = root;
		_window = window;
		_dispatcherQueue = DispatcherQueue.GetForCurrentThread();
		lock (Gate)
		{
			_id = ++_lastId;
			Islands.RemoveAll(w => !w.TryGetTarget(out _));
			Islands.Add(new WeakReference<ContentIsland>(this));
		}
	}

	/// <summary>Creates an island around <paramref name="root"/>; it is not connected until a site links it.</summary>
	public static ContentIsland Create(Visual Root)
	{
		if (Root == null)
			throw new ArgumentNullException(nameof(Root));
		if (Find(i => ReferenceEquals(i._root, Root)).Length > 0)
			throw new ArgumentException("The visual is already the root of an island.", nameof(Root));
		var island = new ContentIsland(Root);
		island.Refresh();
		return island;
	}

	/// <summary>The open islands whose root visual was made by <paramref name="compositor"/>.</summary>
	public static ContentIsland[] FindAllForCompositor(Compositor compositor)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return Find(i => ReferenceEquals(i._root.Compositor, compositor));
	}

	/// <summary>The open islands created on the calling thread.</summary>
	public static ContentIsland[] FindAllForCurrentThread()
	{
		var queue = DispatcherQueue.GetForCurrentThread();
		return Find(i => ReferenceEquals(i._dispatcherQueue, queue));
	}

	/// <summary>The island whose root visual is <paramref name="child"/> or one of its ancestors, or null.</summary>
	public static ContentIsland GetByVisual(Visual child)
	{
		if (child == null)
			throw new ArgumentNullException(nameof(child));
		var found = Find(i => IsInTree(child, i._root));
		return found.Length > 0 ? found[0] : null!;
	}

	/// <summary>The open island with this <see cref="Id"/>, or null.</summary>
	public static ContentIsland GetFromId(ulong id)
	{
		var found = Find(i => i._id == id);
		return found.Length > 0 ? found[0] : null!;
	}

	static bool IsInTree(Visual visual, Visual root)
	{
		for (var v = visual; v != null; v = v.Parent)
			if (ReferenceEquals(v, root))
				return true;
		return false;
	}

	static ContentIsland[] Find(Func<ContentIsland, bool> match)
	{
		var result = new List<ContentIsland>();
		lock (Gate)
			foreach (var weak in Islands)
				if (weak.TryGetTarget(out var island) && !island._closed && match(island))
					result.Add(island);
		return result.ToArray();
	}

	internal Visual Root => _root;

	/// <summary>The size of the content area in device-independent pixels.</summary>
	public Vector2 ActualSize => _state.ActualSize;

	public object AppData { get; set; } = null!;

	/// <summary>The links that host child islands in this island.</summary>
	public IEnumerable<ChildSiteLink> Children => _children.ToArray();

	public ContentCoordinateConverter CoordinateConverter => _converter ??=
		new ContentCoordinateConverter(() => (RootWindow, _state.LocalToClient));

	public IPropertySet CustomProperties => _customProperties ??= new PropertySet();

	public DispatcherQueue DispatcherQueue => _dispatcherQueue!;

	public ContentIslandEnvironment Environment => _environment;

	public ulong Id => _id;

	public bool IsClosed => _closed;

	/// <summary>Whether the island is shown on a site: a window that is open, or a link that hosts it.</summary>
	public bool IsConnected => !_closed && (_window != null || _link != null);

	/// <summary>What this island wants: the content is shown. The site's own state is <see cref="IsSiteVisible"/>.</summary>
	public bool IsIslandEnabled
	{
		get => _enabled;
		set
		{
			if (_enabled == value)
				return;
			_enabled = value;
			Refresh();
		}
	}

	public bool IsIslandVisible
	{
		get => _visible;
		set
		{
			if (_visible == value)
				return;
			_visible = value;
			Refresh();
		}
	}

	public bool IsSiteEnabled => _state.SiteEnabled;

	public bool IsSiteVisible => _state.SiteVisible;

	public ContentLayoutDirection LayoutDirection => _state.LayoutDirection;

	public Matrix4x4 LocalToClientTransformMatrix => _state.LocalToClient;

	public Matrix4x4 LocalToParentTransformMatrix => _state.LocalToParent;

	/// <summary>The site sends keyboard input to the island; always true for a window, false when not connected.</summary>
	public bool ProcessesKeyboardInput => _window != null ? !_closed : _link?.ProcessesKeyboardInput ?? false;

	public bool ProcessesPointerInput => _window != null ? !_closed : _link?.ProcessesPointerInput ?? false;

	/// <summary>The pixels per device-independent pixel of the site (the GTK scale factor for a window).</summary>
	public float RasterizationScale => _state.RasterizationScale;

	public event TypedEventHandler<ContentIsland, ContentIslandStateChangedEventArgs> StateChanged
	{
		add => _stateChanged += value;
		remove => _stateChanged -= value;
	}

	public event ClosableNotifierHandler Closed
	{
		add => _closedHandlers += value;
		remove => _closedHandlers -= value;
	}

	public event ClosableNotifierHandler FrameworkClosed
	{
		add => _frameworkClosedHandlers += value;
		remove => _frameworkClosedHandlers -= value;
	}

	/// <summary>
	/// Holds back <see cref="StateChanged"/> until the returned deferral and every other one taken meanwhile are
	/// completed; the properties show the new state at once.
	/// </summary>
	public ContentDeferral GetStateChangeDeferral()
	{
		_deferrals++;
		return new ContentDeferral(() =>
		{
			_deferrals--;
			Raise();
		});
	}

	/// <summary>
	/// Tells the site the size the content would like. A link keeps it as <c>ContentSiteView.RequestedSize</c>; the
	/// site decides the size. The window of a <c>XamlRoot</c> does not resize for it: a GTK window is sized by the app.
	/// </summary>
	public void RequestSize(Vector2 size)
	{
		_requestedSize = size;
		_link?.NotifyRequestedSize();
	}

	internal Vector2 RequestedSize => _requestedSize;

	public void Dispose()
	{
		if (_closed)
			return;
		_closed = true;
		_link?.ContentClosed();
		foreach (var link in _children.ToArray())
			link.ParentClosed();
		CloseWindowBinding();
		lock (Gate)
			Islands.RemoveAll(w => !w.TryGetTarget(out var island) || ReferenceEquals(island, this));
		_frameworkClosedHandlers?.Invoke();
		_closedHandlers?.Invoke();
	}

	internal ChildSiteLink? Link => _link;

	internal void AttachLink(ChildSiteLink? link)
	{
		_link = link;
		Refresh();
	}

	internal void AddChild(ChildSiteLink link) => _children.Add(link);

	internal void RemoveChild(ChildSiteLink link) => _children.Remove(link);

	/// <summary>The window whose client area this island, or the island it hangs from, shows in.</summary>
	internal Xaml.Window? RootWindow => _window ?? _link?.Parent.RootWindow;

	internal IslandState State => _state;

	/// <summary>Recomputes the state from the window or the link, applies it to the root visual and notifies.</summary>
	internal void Refresh(bool environment = true)
	{
		if (_closed)
			return;
		var next = Compute();
		_pending |= Diff(_state, next);
		_state = next;
		if (environment)
			UpdateEnvironment();
		ApplyToVisual();
		Raise();
		foreach (var link in _children.ToArray())
			link.ConnectedIsland?.Refresh(environment);
	}

	IslandState Compute()
	{
		if (_window != null)
			return ComputeWindow();
		if (_link is { } link)
		{
			var parent = link.Parent;
			var toParent = link.LocalToParentTransformMatrix;
			return new IslandState(
				link.ActualSize, link.EffectiveDirection, link.SiteView.RasterizationScale,
				parent.IsIslandEnabled && parent.IsSiteEnabled && !link.Disabled,
				parent.IsIslandVisible && parent.IsSiteVisible && !link.Hidden,
				toParent * parent.LocalToClientTransformMatrix, toParent);
		}
		return IslandState.Default;
	}

	static IslandChanges Diff(IslandState a, IslandState b)
	{
		var changes = IslandChanges.None;
		if (a.ActualSize != b.ActualSize) changes |= IslandChanges.ActualSize;
		if (a.LayoutDirection != b.LayoutDirection) changes |= IslandChanges.LayoutDirection;
		if (a.RasterizationScale != b.RasterizationScale) changes |= IslandChanges.RasterizationScale;
		if (a.SiteEnabled != b.SiteEnabled) changes |= IslandChanges.SiteEnabled;
		if (a.SiteVisible != b.SiteVisible) changes |= IslandChanges.SiteVisible;
		if (a.LocalToClient != b.LocalToClient) changes |= IslandChanges.LocalToClient;
		if (a.LocalToParent != b.LocalToParent) changes |= IslandChanges.LocalToParent;
		return changes;
	}

	void UpdateEnvironment()
	{
		if (_window != null)
			UpdateWindowEnvironment();
		else if (_link is { } link)
			_environment.Update(
				link.EnvironmentSource.AppWindowId, link.EnvironmentSource.DisplayId, link.EnvironmentSource.DisplayScale);
		else
			_environment.Update(default, default, 1f);
	}

	void ApplyToVisual()
	{
		_root.IsVisible = _visible && (_window != null || _link == null || _state.SiteVisible);
		if (_window != null)
			_root.Size = _state.ActualSize;
		else if (_link != null)
		{
			_root.IsHitTestVisible = _link.ProcessesPointerInput;
			_root.TransformMatrix = _state.LocalToParent;
		}
	}

	void Raise()
	{
		if (_deferrals > 0 || _pending == IslandChanges.None)
			return;
		var changes = _pending;
		_pending = IslandChanges.None;
		_stateChanged?.Invoke(this, new ContentIslandStateChangedEventArgs(changes));
	}

	/// <summary>Puts back what a link did to the root visual when the island leaves it.</summary>
	internal void ResetVisual()
	{
		_root.IsHitTestVisible = true;
		_root.TransformMatrix = Matrix4x4.Identity;
	}
}

readonly struct IslandState
{
	public static readonly IslandState Default = new IslandState(
		Vector2.Zero, ContentLayoutDirection.LeftToRight, 1f, false, false, Matrix4x4.Identity, Matrix4x4.Identity);

	public IslandState(
		Vector2 actualSize, ContentLayoutDirection layoutDirection, float rasterizationScale, bool siteEnabled,
		bool siteVisible, Matrix4x4 localToClient, Matrix4x4 localToParent)
	{
		ActualSize = actualSize;
		LayoutDirection = layoutDirection;
		RasterizationScale = rasterizationScale;
		SiteEnabled = siteEnabled;
		SiteVisible = siteVisible;
		LocalToClient = localToClient;
		LocalToParent = localToParent;
	}

	public Vector2 ActualSize { get; }

	public ContentLayoutDirection LayoutDirection { get; }

	public float RasterizationScale { get; }

	public bool SiteEnabled { get; }

	public bool SiteVisible { get; }

	public Matrix4x4 LocalToClient { get; }

	public Matrix4x4 LocalToParent { get; }
}
