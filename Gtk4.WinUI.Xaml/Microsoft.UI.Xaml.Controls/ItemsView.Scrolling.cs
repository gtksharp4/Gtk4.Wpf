using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

public partial class ItemsView
{
	readonly ScrollView _scrollView = new ScrollView();

	public static DependencyProperty ScrollViewProperty { get; } = DependencyProperty.Register(
		nameof(ScrollView), typeof(ScrollView), typeof(ItemsView), new PropertyMetadata(null!));

	public static DependencyProperty VerticalScrollControllerProperty { get; } = DependencyProperty.Register(
		nameof(VerticalScrollController), typeof(IScrollController), typeof(ItemsView), new PropertyMetadata(null!));

	/// <summary>The scroll view the items are in (its content orientation is Vertical, as in WinUI).</summary>
	public ScrollView ScrollView => _scrollView;

	/// <summary>The controller that scrolls the items vertically (set on the presenter of <see cref="ScrollView"/>).</summary>
	public IScrollController VerticalScrollController
	{
		get => _scrollView.ScrollPresenter.VerticalScrollController;
		set
		{
			_scrollView.ScrollPresenter.VerticalScrollController = value;
			SetValue(VerticalScrollControllerProperty, value);
		}
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == VerticalScrollControllerProperty)
			_scrollView.ScrollPresenter.VerticalScrollController = (IScrollController)value!;
	}
}
