namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The <see cref="ISemanticZoomInformation"/> of ListView and GridView, for use as a view of a
/// <see cref="SemanticZoom"/>. The view fills the source location with its selected item when the zoom did not name one
/// and scrolls the destination item into view; mapping an item of one view to an item of the other is up to the
/// SemanticZoom.ViewChangeStarted handler (there are no grouped collection views). While it is the active zoomed-out
/// view of a SemanticZoom, a tap on an item zooms in from it instead of selecting it.
/// </summary>
public partial class ListViewBase : ISemanticZoomInformation
{
	public static DependencyProperty IsActiveViewProperty { get; } = DependencyProperty.Register(
		nameof(IsActiveView), typeof(bool), typeof(ListViewBase), new PropertyMetadata(false));

	public static DependencyProperty IsZoomedInViewProperty { get; } = DependencyProperty.Register(
		nameof(IsZoomedInView), typeof(bool), typeof(ListViewBase), new PropertyMetadata(true));

	public static DependencyProperty SemanticZoomOwnerProperty { get; } = DependencyProperty.Register(
		nameof(SemanticZoomOwner), typeof(SemanticZoom), typeof(ListViewBase), new PropertyMetadata(null!));

	public bool IsActiveView
	{
		get => (bool)GetValue(IsActiveViewProperty);
		set => SetValue(IsActiveViewProperty, value);
	}

	public bool IsZoomedInView
	{
		get => (bool)GetValue(IsZoomedInViewProperty);
		set => SetValue(IsZoomedInViewProperty, value);
	}

	public SemanticZoom SemanticZoomOwner
	{
		get => (SemanticZoom)GetValue(SemanticZoomOwnerProperty);
		set => SetValue(SemanticZoomOwnerProperty, value);
	}

	public void InitializeViewChange()
	{
	}

	public void CompleteViewChange()
	{
	}

	public void MakeVisible(SemanticZoomLocation item)
	{
		if (item?.Item == null)
			return;
		object target = item.Item;
		ScrollIntoView(target, ScrollIntoViewAlignment.Leading);
		// A view that was hidden until now is laid out only after this call: scroll again once it is.
		Peer.Dispatcher.BeginInvoke(
			new global::System.Action(() => ScrollIntoView(target, ScrollIntoViewAlignment.Leading)),
			global::System.Windows.Threading.DispatcherPriority.ApplicationIdle);
	}

	public void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination)
	{
		if (source != null && source.Item == null && SelectedItem != null)
			source.Item = SelectedItem;
	}

	public void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination)
	{
	}

	public void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination)
	{
	}

	public void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination)
	{
	}
}
