namespace Microsoft.UI.Xaml.Data;

public enum RelativeSourceMode
{
	None = 0,
	TemplatedParent = 1,
	Self = 2,
}

public sealed class RelativeSource : DependencyObject
{
	public RelativeSource()
	{
	}

	public RelativeSourceMode Mode { get; set; }
}
