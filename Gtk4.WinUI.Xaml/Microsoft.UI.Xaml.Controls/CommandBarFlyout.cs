using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation.Collections;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A flyout that shows a <see cref="CommandBar"/>: the primary commands in a row, the secondary commands in the
/// overflow menu of the bar, opened by its "more" button, or open from the start with <see cref="AlwaysExpanded"/>.
/// A click on a command closes the flyout, as in WinUI. The bar is the flyout's own (a template part in WinUI), so the
/// commands are held by the flyout, not by a bar the app creates.
/// </summary>
[Markup.ContentProperty(Name = "PrimaryCommands")]
public class CommandBarFlyout : FlyoutBase
{
	readonly CommandBar _bar = new CommandBarFlyoutCommandBar { IsDynamicOverflowEnabled = false };
	readonly HashSet<object> _hooked = new HashSet<object>();

	public CommandBarFlyout()
	{
		_bar.PrimaryCommands.VectorChanged += (s, e) => SyncClicks();
		_bar.SecondaryCommands.VectorChanged += (s, e) => SyncClicks();
		Opened += (s, e) =>
		{
			if (AlwaysExpanded && _bar.SecondaryCommands.Count > 0)
				_bar.IsOpen = true;
		};
	}

	/// <summary>Whether the secondary commands are open from the start (and the "more" button is moot).</summary>
	public bool AlwaysExpanded { get; set; }

	public IObservableVector<ICommandBarElement> PrimaryCommands => _bar.PrimaryCommands;

	public IObservableVector<ICommandBarElement> SecondaryCommands => _bar.SecondaryCommands;

	/// <summary>The bar the flyout shows (tests).</summary>
	internal CommandBar Bar => _bar;

	/// <summary>Hooks the commands now in the bar and unhooks those that were removed.</summary>
	void SyncClicks()
	{
		var current = new HashSet<object>();
		foreach (var element in _bar.PrimaryCommands)
			current.Add(element);
		foreach (var element in _bar.SecondaryCommands)
			current.Add(element);
		foreach (var element in current)
			if (AppBarCommandRef.Of(element) is { } button && _hooked.Add(element))
				button.AddClick(OnCommandClick);
		_hooked.RemoveWhere(element =>
		{
			if (current.Contains(element))
				return false;
			AppBarCommandRef.Of(element)?.RemoveClick(OnCommandClick);
			return true;
		});
	}

	void OnCommandClick(object sender, RoutedEventArgs e) => Hide();

	internal override Wpf.FrameworkElement BuildPresenter(FrameworkElement target)
	{
		var chrome = NewChrome(OverlaySurface.ThemeOf(target), new Wpf.Thickness(0));
		chrome.Child = _bar.Peer;
		_bar.SetParentCore(target);
		return chrome;
	}

	internal override void OnPresenterClosed()
	{
		_bar.IsOpen = false;
		if (_bar.Peer.Parent is WpfC.Border chrome)
			chrome.Child = null;
		_bar.SetParentCore(null);
	}
}
