using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Raised when the user accepts a <see cref="PickerFlyout"/>.</summary>
public sealed class PickerConfirmedEventArgs : DependencyObject
{
	public PickerConfirmedEventArgs()
	{
	}
}

/// <summary>
/// A picker flyout that shows any content, with accept and dismiss buttons unless
/// <see cref="ConfirmationButtonsVisible"/> is false (then the content closes the flyout with <c>Hide</c>).
/// <see cref="ShowAtAsync"/> completes with true when the user accepted and false when the flyout closed without it.
/// </summary>
[Markup.ContentProperty(Name = "Content")]
public sealed class PickerFlyout : PickerFlyoutBase
{
	TypedEventHandler<PickerFlyout, PickerConfirmedEventArgs>? _confirmed;

	public PickerFlyout()
	{
	}

	public static DependencyProperty ConfirmationButtonsVisibleProperty { get; } = DependencyProperty.Register(
		nameof(ConfirmationButtonsVisible), typeof(bool), typeof(PickerFlyout), new PropertyMetadata(true));

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(PickerFlyout), new PropertyMetadata(null!));

	public bool ConfirmationButtonsVisible
	{
		get => (bool)GetValue(ConfirmationButtonsVisibleProperty);
		set => SetValue(ConfirmationButtonsVisibleProperty, value);
	}

	public UIElement Content
	{
		get => (UIElement)GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	/// <summary>Raised when the user accepts the picker.</summary>
	public event TypedEventHandler<PickerFlyout, PickerConfirmedEventArgs> Confirmed
	{
		add => _confirmed += value;
		remove => _confirmed -= value;
	}

	/// <summary>Shows the flyout at <paramref name="target"/>; completes with true when accepted.</summary>
	public IAsyncOperation<bool> ShowAtAsync(FrameworkElement target) =>
		global::Windows.Foundation.Async.FromTask(ShowAsyncCore<bool>(target, () => true));

	protected override bool ShouldShowConfirmationButtons() => ConfirmationButtonsVisible;

	protected override Control CreatePresenter() => new PickerFlyoutPresenter { Content = Content };

	internal override void OnPresenterClosed()
	{
		base.OnPresenterClosed();
		if (Presenter is PickerFlyoutPresenter presenter)
			presenter.Content = null!;
	}

	protected override void OnConfirmed() => _confirmed?.Invoke(this, new PickerConfirmedEventArgs());
}
