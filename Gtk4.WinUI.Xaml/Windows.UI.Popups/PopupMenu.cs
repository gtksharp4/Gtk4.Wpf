using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Windows.UI.Popups;

/// <summary>Where a pop-up menu goes relative to the selection it is shown for.</summary>
public enum Placement
{
	Default = 0,
	Above = 1,
	Below = 2,
	Left = 3,
	Right = 4,
}

/// <summary>A divider between the commands of a <see cref="PopupMenu"/>.</summary>
public sealed class UICommandSeparator : IUICommand
{
	public object Id { get; set; } = null!;

	public UICommandInvokedHandler Invoked { get; set; } = null!;

	public string Label { get; set; } = string.Empty;
}

/// <summary>What <see cref="PopupMenu"/> asks of the code that puts the menu on screen.</summary>
interface IPopupMenuPresenter
{
	/// <summary>Shows the commands; the result is the index of the chosen command or -1 when the menu was dismissed.</summary>
	Task<int> ShowAsync(IReadOnlyList<IUICommand> commands, Point point, Rect? selection, Placement placement);
}

/// <summary>
/// A context menu of up to six commands, shown as a <see cref="MenuFlyout"/> over the content of the current window
/// at a point (or next to a selection). The result is the chosen command, whose <c>Invoked</c> handler has run, or
/// null when the menu was dismissed.
/// </summary>
public sealed class PopupMenu
{
	const int MaxCommands = 6;

	static IPopupMenuPresenter? _presenter;

	readonly CommandList _commands = new CommandList();

	public PopupMenu()
	{
	}

	internal static IPopupMenuPresenter Presenter
	{
		get => _presenter ??= new FlyoutPopupMenuPresenter();
		set => _presenter = value;
	}

	public IList<IUICommand> Commands => _commands;

	public IAsyncOperation<IUICommand> ShowAsync(Point invocationPoint) =>
		Show(invocationPoint, null, Placement.Default);

	public IAsyncOperation<IUICommand> ShowForSelectionAsync(Rect selection) =>
		ShowForSelectionAsync(selection, Placement.Default);

	public IAsyncOperation<IUICommand> ShowForSelectionAsync(Rect selection, Placement preferredPlacement)
	{
		double x = preferredPlacement == Placement.Right ? selection.Right : selection.X;
		double y = preferredPlacement switch
		{
			Placement.Above => selection.Y,
			Placement.Left or Placement.Right => selection.Y,
			_ => selection.Bottom,
		};
		return Show(new Point(x, y), selection, preferredPlacement);
	}

	IAsyncOperation<IUICommand> Show(Point point, Rect? selection, Placement placement)
	{
		var commands = _commands.ToList();
		var presenter = Presenter;
		return UiThread.RunAsync(async () =>
		{
			int index = await presenter.ShowAsync(commands, point, selection, placement).ConfigureAwait(true);
			var chosen = index >= 0 && index < commands.Count ? commands[index] : null;
			chosen?.Invoked?.Invoke(chosen);
			return chosen!;
		}).AsAsyncOperation();
	}

	sealed class CommandList : Collection<IUICommand>
	{
		protected override void InsertItem(int index, IUICommand item)
		{
			if (item == null)
				throw new ArgumentNullException(nameof(item));
			if (Count >= MaxCommands)
				throw new InvalidOperationException("A pop-up menu has at most six commands.");
			base.InsertItem(index, item);
		}
	}
}

sealed class FlyoutPopupMenuPresenter : IPopupMenuPresenter
{
	/// <summary>The flyout of the last menu shown (for tests).</summary>
	internal MenuFlyout? Shown { get; private set; }

	public Task<int> ShowAsync(IReadOnlyList<IUICommand> commands, Point point, Rect? selection, Placement placement)
	{
		var anchor = Anchor();
		if (anchor == null || commands.Count == 0)
			return Task.FromResult(-1);
		var completion = new TaskCompletionSource<int>();
		int chosen = -1;
		var flyout = Shown = new MenuFlyout();
		for (int i = 0; i < commands.Count; i++)
		{
			if (commands[i] is UICommandSeparator)
			{
				flyout.Items.Add(new MenuFlyoutSeparator());
				continue;
			}
			int index = i;
			var item = new MenuFlyoutItem { Text = commands[i].Label ?? string.Empty };
			item.Click += (s, e) => chosen = index;
			flyout.Items.Add(item);
		}
		flyout.Closed += (s, e) => completion.TrySetResult(chosen);
		var options = new FlyoutShowOptions
		{
			Position = point,
			ExclusionRect = selection,
			Placement = placement switch
			{
				Placement.Above => FlyoutPlacementMode.Top,
				Placement.Below => FlyoutPlacementMode.Bottom,
				Placement.Left => FlyoutPlacementMode.Left,
				Placement.Right => FlyoutPlacementMode.Right,
				_ => FlyoutPlacementMode.Auto,
			},
		};
		flyout.ShowAt(anchor, options);
		return completion.Task;
	}

	static FrameworkElement? Anchor()
	{
		var window = Window.Current ?? WindowRegistry.Live().LastOrDefault(w => w.Content is FrameworkElement);
		return window?.Content as FrameworkElement;
	}
}
