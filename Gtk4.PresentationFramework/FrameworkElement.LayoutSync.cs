namespace System.Windows;

public abstract partial class FrameworkElement
{
	// The size request and alignment are pushed to the GTK widget when it is created; a later Width/Height or
	// MinWidth/MinHeight change (a binding or style that resolves after layout) must re-push them. The request is
	// cleared only when this code had set it, so a request another owner placed on the widget is left alone.
	void SyncLayoutToWidget(DependencyPropertyChangedEventArgs e)
	{
		if (!HasBackingWidget || this is Window) return;
		if (e.Property != WidthProperty && e.Property != HeightProperty
			&& e.Property != MinWidthProperty && e.Property != MinHeightProperty) return;
		ApplyLayoutToWidget(Widget);
		InvalidateMeasure();
	}
}
