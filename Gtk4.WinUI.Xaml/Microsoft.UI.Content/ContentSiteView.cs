using System;
using System.Numerics;
using Microsoft.UI.Dispatching;
using global::Windows.Graphics;

namespace Microsoft.UI.Content;

/// <summary>
/// What the content sees of its site: the state a <see cref="ChildSiteLink"/> gives the child it hosts. The scale of
/// the parent applies unless a bridge sets an override scale.
/// </summary>
public partial class ContentSiteView
{
	readonly ChildSiteLink _link;
	ContentSiteEnvironmentView? _environment;
	ContentCoordinateConverter? _converter;

	internal ContentSiteView(ChildSiteLink link)
	{
		_link = link;
	}

	ContentIsland Parent => _link.Parent;

	public Vector2 ActualSize => _link.ActualSize;

	/// <summary>The size in device pixels: <see cref="ActualSize"/> times <see cref="RasterizationScale"/>.</summary>
	public SizeInt32 ClientSize => new SizeInt32(
		(int)Math.Round(ActualSize.X * RasterizationScale), (int)Math.Round(ActualSize.Y * RasterizationScale));

	public ContentCoordinateConverter CoordinateConverter => _converter ??=
		new ContentCoordinateConverter(() => (Parent.RootWindow, LocalToClientTransformMatrix));

	public DispatcherQueue DispatcherQueue => _link.DispatcherQueue;

	public ContentSiteEnvironmentView EnvironmentView => _environment ??=
		new ContentSiteEnvironmentView(Parent.Environment);

	public bool IsConnected => !_link.IsClosed && _link.ConnectedIsland != null;

	public bool IsSiteEnabled => Parent.IsIslandEnabled && Parent.IsSiteEnabled && !_link.Disabled;

	public bool IsSiteVisible => Parent.IsIslandVisible && Parent.IsSiteVisible && !_link.Hidden;

	public ContentLayoutDirection LayoutDirection => _link.EffectiveDirection;

	public Matrix4x4 LocalToClientTransformMatrix => LocalToParentTransformMatrix * Parent.LocalToClientTransformMatrix;

	public Matrix4x4 LocalToParentTransformMatrix => _link.LocalToParentTransformMatrix;

	/// <summary>The scale a bridge overrides the parent scale with, or 0 for none.</summary>
	public float OverrideScale => _link.ScaleOverride;

	public float ParentScale => Parent.RasterizationScale;

	public bool ProcessesKeyboardInput => _link.ProcessesKeyboardInput;

	public bool ProcessesPointerInput => _link.ProcessesPointerInput;

	public float RasterizationScale => OverrideScale > 0f ? OverrideScale : ParentScale;

	/// <summary>The size the child asked for with <c>ContentIsland.RequestSize</c>.</summary>
	public Vector2 RequestedSize => _link.ConnectedIsland?.RequestedSize ?? Vector2.Zero;

	/// <summary>Always true: the child is drawn at the scale of the parent.</summary>
	public bool ShouldApplyRasterizationScale => true;
}
