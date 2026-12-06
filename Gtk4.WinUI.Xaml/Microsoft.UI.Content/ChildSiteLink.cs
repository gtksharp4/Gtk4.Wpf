using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;

namespace Microsoft.UI.Content;

/// <summary>
/// A site inside a parent island that hosts a child island. <see cref="Connect"/> puts the root visual of the child
/// at the top of the placement visual's children, so the child shows wherever that visual is drawn; the link gives the
/// child its <see cref="ActualSize"/> and <see cref="LocalToParentTransformMatrix"/> (applied to the child's root
/// visual) and the scale, direction, enabled and visible state of the parent.
/// Not supported: <c>CreateForSystemVisual</c>. The automation provider requests are answered by handlers; no native
/// UI Automation client reads them.
/// </summary>
public sealed partial class ChildSiteLink : IDisposable, IClosableNotifier, IContentSiteAutomation, IContentSiteInput,
	IContentSiteLink
{
	readonly ContentIsland _parent;
	readonly ContainerVisual _placement;
	ContentIsland? _child;
	ContentSiteView? _view;
	Vector2 _actualSize;
	Matrix4x4 _localToParent = Matrix4x4.Identity;
	bool _processesKeyboard = true;
	bool _processesPointer = true;
	bool _closed;
	ClosableNotifierHandler? _closedHandlers;
	ClosableNotifierHandler? _frameworkClosedHandlers;

	ChildSiteLink(ContentIsland parent, ContainerVisual placement)
	{
		_parent = parent;
		_placement = placement;
	}

	/// <summary>Creates a link in <paramref name="parent"/> that places its child in <paramref name="placementVisual"/>.</summary>
	public static ChildSiteLink Create(ContentIsland parent, ContainerVisual placementVisual)
	{
		if (parent == null)
			throw new ArgumentNullException(nameof(parent));
		if (placementVisual == null)
			throw new ArgumentNullException(nameof(placementVisual));
		if (parent.IsClosed)
			throw new InvalidOperationException("The parent island is closed.");
		var link = new ChildSiteLink(parent, placementVisual);
		parent.AddChild(link);
		return link;
	}

	internal ContentIsland? ConnectedIsland => _child;

	public Vector2 ActualSize
	{
		get => _actualSize;
		set
		{
			_actualSize = value;
			_child?.Refresh(false);
		}
	}

	public DispatcherQueue DispatcherQueue => _parent.DispatcherQueue;

	public bool IsClosed => _closed;

	public Matrix4x4 LocalToParentTransformMatrix
	{
		get => _localToParent;
		set
		{
			_localToParent = value;
			_child?.Refresh(false);
		}
	}

	public ContentIsland Parent => _parent;

	/// <summary>Recorded and reported by the child island; a composition visual takes no keyboard focus.</summary>
	public bool ProcessesKeyboardInput
	{
		get => _processesKeyboard;
		set
		{
			_processesKeyboard = value;
			_child?.Refresh(false);
		}
	}

	/// <summary>Whether the child's root visual takes part in hit testing (<c>IsHitTestVisible</c>).</summary>
	public bool ProcessesPointerInput
	{
		get => _processesPointer;
		set
		{
			_processesPointer = value;
			_child?.Refresh(false);
		}
	}

	public ContentSiteView SiteView => _view ??= new ContentSiteView(this);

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

	/// <summary>Hosts <paramref name="content"/>; a child hosted before leaves the link.</summary>
	public void Connect(ContentIsland content)
	{
		if (content == null)
			throw new ArgumentNullException(nameof(content));
		if (_closed)
			throw new InvalidOperationException("The link is closed.");
		if (content.IsClosed)
			throw new InvalidOperationException("The island is closed.");
		if (ReferenceEquals(content, _child))
			return;
		if (content.IsConnected)
			throw new InvalidOperationException("The island is already connected to a site.");
		for (var island = _parent; island != null; island = island.Link?.Parent)
			if (ReferenceEquals(island, content))
				throw new InvalidOperationException("An island cannot host itself or one of its ancestors.");
		Disconnect();
		_child = content;
		_placement.Children.InsertAtTop(content.Root);
		content.AttachLink(this);
	}

	public void Dispose()
	{
		if (_closed)
			return;
		_closed = true;
		Disconnect();
		_parent.RemoveChild(this);
		_frameworkClosedHandlers?.Invoke();
		_closedHandlers?.Invoke();
	}

	/// <summary>The hosted island was closed.</summary>
	internal void ContentClosed()
	{
		if (_child == null)
			return;
		_placement.Children.Remove(_child.Root);
		_child.ResetVisual();
		_child = null;
	}

	/// <summary>The parent island was closed: the child leaves, and the link closes with its parent.</summary>
	internal void ParentClosed() => Dispose();

	void Disconnect()
	{
		var child = _child;
		if (child == null)
			return;
		_child = null;
		_placement.Children.Remove(child.Root);
		child.ResetVisual();
		child.AttachLink(null);
	}
}
