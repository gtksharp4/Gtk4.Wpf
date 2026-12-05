namespace Microsoft.UI.Composition;

public sealed partial class Compositor
{
	public CompositionSurfaceBrush CreateSurfaceBrush() => new CompositionSurfaceBrush(this);

	public CompositionSurfaceBrush CreateSurfaceBrush(ICompositionSurface surface)
	{
		var brush = new CompositionSurfaceBrush(this);
		brush.Surface = surface;
		return brush;
	}

	public CompositionMaskBrush CreateMaskBrush() => new CompositionMaskBrush(this);

	public CompositionVisualSurface CreateVisualSurface() => new CompositionVisualSurface(this);
}
