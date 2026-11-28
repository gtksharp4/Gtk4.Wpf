namespace System.Windows;

public partial class ResourceDictionary
{
	// A Type-keyed Style added to an element's dictionary may now apply to elements already below it.
	void NotifyImplicitStyleKey(object? key)
	{
		if (key is Type && Owner is FrameworkElement owner) owner.RefreshImplicitStylesInSubtree();
	}
}
