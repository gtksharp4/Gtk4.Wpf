using System;
using System.Numerics;
using Microsoft.UI.Dispatching;
using global::Windows.Graphics;

namespace Microsoft.UI.Content;

/// <summary>
/// The site end of a <see cref="ChildSiteLink"/>: the state a site sets on the island it hosts (size, transform,
/// visibility, enabled, scale, direction, input) and what it hears from it (<see cref="RequestedStateChanged"/>). The
/// bridges of the layer create one around their link; it cannot be created by an app.
/// </summary>
public class ContentSite : IDisposable, IClosableNotifier
{
	readonly ChildSiteLink _link;
	ContentSiteEnvironment? _environment;
	bool _applyScale = true;
	Vector2 _lastRequested;

	internal ContentSite(ChildSiteLink link)
	{
		_link = link;
		link.RequestedSizeChanged += OnRequestedSize;
		link.Closed += () => _closedHandlers?.Invoke();
		link.FrameworkClosed += () => _frameworkClosedHandlers?.Invoke();
	}

	ClosableNotifierHandler? _closedHandlers;
	ClosableNotifierHandler? _frameworkClosedHandlers;

	public Vector2 ActualSize
	{
		get => _link.ActualSize;
		set => _link.ActualSize = value;
	}

	/// <summary>The size in device pixels (<see cref="ActualSize"/> times <see cref="RasterizationScale"/>).</summary>
	public SizeInt32 ClientSize
	{
		get => View.ClientSize;
		set
		{
			float scale = Math.Max(RasterizationScale, 0.01f);
			_link.ActualSize = new Vector2(value.Width / scale, value.Height / scale);
		}
	}

	public ContentCoordinateConverter CoordinateConverter => View.CoordinateConverter;

	public DispatcherQueue DispatcherQueue => _link.DispatcherQueue;

	public ContentSiteEnvironment Environment
	{
		get
		{
			if (_environment == null)
			{
				_environment = new ContentSiteEnvironment(_link.Parent.Environment);
				_environment.Changed = () => _link.SetEnvironmentOverride(_environment.Island);
				_environment.SettingNotifier = s => _link.ConnectedIsland?.Environment.RaiseSettingChanged(s);
				_link.SetEnvironmentOverride(_environment.Island);
			}
			return _environment;
		}
	}

	public bool IsClosed => _link.IsClosed;

	public bool IsConnected => View.IsConnected;

	public bool IsSiteEnabled
	{
		get => View.IsSiteEnabled;
		set => _link.SetSiteState(disabled: !value);
	}

	public bool IsSiteVisible
	{
		get => View.IsSiteVisible;
		set => _link.SetSiteState(hidden: !value);
	}

	public ContentLayoutDirection LayoutDirection
	{
		get => View.LayoutDirection;
		set => _link.SetDirectionOverride(value);
	}

	public Matrix4x4 LocalToClientTransformMatrix => View.LocalToClientTransformMatrix;

	public Matrix4x4 LocalToParentTransformMatrix
	{
		get => _link.LocalToParentTransformMatrix;
		set => _link.LocalToParentTransformMatrix = value;
	}

	public float OverrideScale
	{
		get => _link.ScaleOverride;
		set => _link.SetScaleOverride(value);
	}

	public float ParentScale => View.ParentScale;

	public bool ProcessesKeyboardInput
	{
		get => _link.ProcessesKeyboardInput;
		set => _link.ProcessesKeyboardInput = value;
	}

	public bool ProcessesPointerInput
	{
		get => _link.ProcessesPointerInput;
		set => _link.ProcessesPointerInput = value;
	}

	public float RasterizationScale => View.RasterizationScale;

	public Vector2 RequestedSize => View.RequestedSize;

	/// <summary>Kept and read back; the layer always draws content at the rasterization scale.</summary>
	public bool ShouldApplyRasterizationScale
	{
		get => _applyScale;
		set => _applyScale = value;
	}

	public ContentSiteView View => _link.SiteView;

	public event global::Windows.Foundation.TypedEventHandler<ContentSite, ContentSiteRequestedStateChangedEventArgs>?
		RequestedStateChanged;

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

	/// <summary>Holds back the state notifications of the hosted island until the deferral completes.</summary>
	public ContentDeferral GetIslandStateChangeDeferral() =>
		_link.ConnectedIsland?.GetStateChangeDeferral() ?? new ContentDeferral(() => { });

	public void Dispose() => _link.Dispose();

	void OnRequestedSize()
	{
		var now = RequestedSize;
		bool changed = now != _lastRequested;
		_lastRequested = now;
		RequestedStateChanged?.Invoke(this, new ContentSiteRequestedStateChangedEventArgs(changed));
	}
}
