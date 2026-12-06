using System;
using Microsoft.UI.Dispatching;
using global::Windows.Foundation;
using global::Windows.Graphics;

namespace Microsoft.UI.Content;

/// <summary>
/// A site that shows an island as a popup of a parent island, placed in screen pixels. The popup is shown inside the
/// window the parent island is in (GTK cannot give an app a separate popup window to place on the screen), so the
/// part of a popup that would leave its window is clipped. <see cref="AnchoringBehavior"/> and
/// <see cref="AnchoringPixelAlignment"/> are kept and read back, but the layer does not move a popup when its
/// anchor moves.
/// </summary>
public sealed class DesktopPopupSiteBridge : IClosableNotifier, IContentSiteAutomation, IContentSiteBridge,
	IContentSiteLink, IDisposable
{
	readonly SiteBridgeCore _core;

	internal SiteBridgeCore Core => _core;
	ContentSiteView? _view;

	DesktopPopupSiteBridge(SiteBridgeCore core, ContentIsland parent)
	{
		_core = core;
		Parent = parent;
		parent.AddPopup(this);
		core.Closed += () =>
		{
			parent.RemovePopup(this);
			FrameworkClosed?.Invoke();
			Closed?.Invoke();
		};
		core.Link.ParentAutomationProviderRequested += (s, e) => ParentAutomationProviderRequested?.Invoke(this, e);
		core.Link.NextSiblingAutomationProviderRequested += (s, e) => NextSiblingAutomationProviderRequested?.Invoke(this, e);
		core.Link.PreviousSiblingAutomationProviderRequested +=
			(s, e) => PreviousSiblingAutomationProviderRequested?.Invoke(this, e);
		core.Link.FragmentRootAutomationProviderRequested +=
			(s, e) => FragmentRootAutomationProviderRequested?.Invoke(this, e);
	}

	/// <exception cref="InvalidOperationException">The parent island is closed or is not shown in a window.</exception>
	public static DesktopPopupSiteBridge Create(ContentIsland parent)
	{
		if (parent == null)
			throw new ArgumentNullException(nameof(parent));
		if (parent.IsClosed)
			throw new InvalidOperationException("The parent island is closed.");
		return new DesktopPopupSiteBridge(SiteBridgeCore.ForIsland(parent), parent);
	}

	public ContentIsland Parent { get; }

	public PopupAnchor AnchoringBehavior { get; set; }

	public ContentCoordinateRoundingMode AnchoringPixelAlignment { get; set; }

	public ContentAutomationOptions AutomationOption
	{
		get => _core.Link.AutomationOption;
		set => _core.Link.AutomationOption = value;
	}

	public object AutomationProvider => _core.Link.AutomationProvider;

	public DispatcherQueue DispatcherQueue => _core.DispatcherQueue;

	public bool IsClosed => _core.IsClosed;

	public bool IsEnabled => _core.IsEnabled;

	public bool IsVisible => _core.IsVisible;

	public ContentLayoutDirection? LayoutDirectionOverride
	{
		get => _core.DirectionOverride;
		set => _core.SetDirectionOverride(value);
	}

	public float OverrideScale
	{
		get => _core.ScaleOverride;
		set => _core.SetScaleOverride(value);
	}

	public ContentSiteView SiteView => _view ??= new ContentSiteView(_core.Link);

	public WindowId WindowId => new WindowId(_core.Id);

	public event ClosableNotifierHandler? Closed;

	public event ClosableNotifierHandler? FrameworkClosed;

	public event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>?
		FragmentRootAutomationProviderRequested;

	public event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>?
		NextSiblingAutomationProviderRequested;

	public event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>?
		ParentAutomationProviderRequested;

	public event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>?
		PreviousSiblingAutomationProviderRequested;

	public void Connect(ContentIsland content) => _core.Connect(content);

	public void Disable() => _core.Disable();

	public void Enable() => _core.Enable();

	public void Hide() => _core.Hide();

	/// <summary>Places the popup at <paramref name="rect"/> in screen pixels (converted with the parent's converter).</summary>
	public void MoveAndResize(RectInt32 rect)
	{
		var local = Parent.CoordinateConverter.ConvertScreenToLocal(rect);
		float scale = Math.Max(_core.Window.DisplayScale, 0.01f);
		// The core takes pixels of the parent's client area; the local rectangle is in dips of the parent island.
		_core.MoveAndResize(new RectInt32(
			(int)Math.Round(local.X * scale), (int)Math.Round(local.Y * scale),
			(int)Math.Round(local.Width * scale), (int)Math.Round(local.Height * scale)));
	}

	public void MoveInZOrderAtBottom() => _core.MoveInZOrderAtBottom();

	public void MoveInZOrderAtTop() => _core.MoveInZOrderAtTop();

	public void MoveInZOrderBelow(WindowId windowId) => _core.MoveInZOrderBelow(windowId);

	public void Show() => _core.Show();

	public void Dispose() => _core.Close();
}
