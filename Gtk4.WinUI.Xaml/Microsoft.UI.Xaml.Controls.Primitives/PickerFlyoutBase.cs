using System;
using System.Threading.Tasks;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The base of the picker flyouts: a flyout with a title (<see cref="SetTitle"/>) and, for the pickers that need it,
/// accept and dismiss buttons under the content. A derived flyout shows its own control through
/// <c>CreatePresenter</c>; when <see cref="ShouldShowConfirmationButtons"/> is true the buttons are added under it,
/// and accepting calls <see cref="OnConfirmed"/> and closes the flyout.
/// </summary>
public class PickerFlyoutBase : FlyoutBase
{
	WpfC.Grid? _wrapper;

	protected PickerFlyoutBase()
	{
	}

	public static DependencyProperty TitleProperty { get; } = DependencyProperty.RegisterAttached(
		"Title", typeof(string), typeof(PickerFlyoutBase), new PropertyMetadata(string.Empty));

	public static string GetTitle(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (string)element.GetValue(TitleProperty);
	}

	public static void SetTitle(DependencyObject element, string value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(TitleProperty, value ?? string.Empty);
	}

	/// <summary>Called when the user accepts the picker, before the flyout closes.</summary>
	protected virtual void OnConfirmed()
	{
	}

	/// <summary>Whether the accept and dismiss buttons are shown. A picker that has none closes as it picks.</summary>
	protected virtual bool ShouldShowConfirmationButtons() => false;

	/// <summary>True from the accept of the user until the flyout closed.</summary>
	internal bool WasConfirmed { get; private set; }

	internal bool ShowsConfirmationButtons => ShouldShowConfirmationButtons();

	/// <summary>The accept button of a presenter was pressed.</summary>
	internal void Confirm()
	{
		WasConfirmed = true;
		OnConfirmed();
		Hide();
		// A Closing handler that cancelled the close leaves the flyout open and the pick undone.
		if (IsOpen)
			WasConfirmed = false;
	}

	/// <summary>The dismiss button of a presenter was pressed.</summary>
	internal void Dismiss()
	{
		WasConfirmed = false;
		Hide();
	}

	/// <summary>
	/// Shows the flyout and completes with <paramref name="picked"/> when the user accepted, with the default value when
	/// the flyout closed without it.
	/// </summary>
	internal Task<T> ShowAsyncCore<T>(FrameworkElement target, Func<T> picked)
	{
		if (target == null) throw new ArgumentNullException(nameof(target));
		if (IsOpen)
			Hide();
		var completion = new TaskCompletionSource<T>();
		EventHandler<object>? closed = null;
		closed = (s, e) =>
		{
			Closed -= closed;
			completion.TrySetResult(WasConfirmed ? picked() : default!);
		};
		WasConfirmed = false;
		Closed += closed;
		try
		{
			ShowAt(target);
		}
		catch
		{
			Closed -= closed;
			throw;
		}
		return completion.Task;
	}

	internal override Wpf.FrameworkElement BuildPresenter(FrameworkElement target)
	{
		var card = base.BuildPresenter(target);
		bool buttons = ShouldShowConfirmationButtons();
		if (PickerSurface.Of(Presenter) is { } surface)
			surface.Attach(this, buttons);
		else if (buttons)
		{
			var wrapper = new WpfC.Grid();
			wrapper.RowDefinitions.Add(new WpfC.RowDefinition { Height = Wpf.GridLength.Auto });
			wrapper.RowDefinitions.Add(new WpfC.RowDefinition { Height = Wpf.GridLength.Auto });
			wrapper.Children.Add(card);
			var row = PickerButtons.Create(this, out _, out _);
			WpfC.Grid.SetRow(row.Peer, 1);
			wrapper.Children.Add(row.Peer);
			_wrapper = wrapper;
			card = wrapper;
		}
		return card;
	}

	internal override void OnPresenterClosed()
	{
		_wrapper?.Children.Clear();
		_wrapper = null;
	}
}

/// <summary>The accept (check) and dismiss (cross) buttons of the pickers.</summary>
static class PickerButtons
{
	public static Grid Create(PickerFlyoutBase flyout, out Button accept, out Button dismiss)
	{
		var row = new Grid();
		row.ColumnDefinitions.Add(new ColumnDefinition());
		row.ColumnDefinitions.Add(new ColumnDefinition());
		accept = new Button
		{
			Name = "AcceptButton", Content = "\u2713", HorizontalAlignment = HorizontalAlignment.Stretch,
			Margin = new Thickness(0, 8, 2, 0),
		};
		dismiss = new Button
		{
			Name = "DismissButton", Content = "\u2715", HorizontalAlignment = HorizontalAlignment.Stretch,
			Margin = new Thickness(2, 8, 0, 0),
		};
		Grid.SetColumn(dismiss, 1);
		row.Children.Add(accept);
		row.Children.Add(dismiss);
		accept.Click += (s, e) => flyout.Confirm();
		dismiss.Click += (s, e) => flyout.Dismiss();
		return row;
	}
}
