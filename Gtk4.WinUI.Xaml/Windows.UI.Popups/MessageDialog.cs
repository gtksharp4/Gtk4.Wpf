using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using WinRT.Interop;
using Wpf = System.Windows;

namespace Windows.UI.Popups;

public delegate void UICommandInvokedHandler(IUICommand command);

/// <summary>Whether a message dialog accepts input at once or after a short delay.</summary>
public enum MessageDialogOptions : uint
{
	None = 0,
	AcceptUserInputAfterDelay = 1,
}

public interface IUICommand
{
	object Id { get; set; }

	UICommandInvokedHandler Invoked { get; set; }

	string Label { get; set; }
}

/// <summary>A command of a <see cref="MessageDialog"/>: a button with a label and the code it runs.</summary>
public sealed class UICommand : IUICommand
{
	public UICommand()
		: this(string.Empty, null!, null!)
	{
	}

	public UICommand(string label)
		: this(label, null!, null!)
	{
	}

	public UICommand(string label, UICommandInvokedHandler action)
		: this(label, action, null!)
	{
	}

	public UICommand(string label, UICommandInvokedHandler action, object commandId)
	{
		Label = label ?? string.Empty;
		Invoked = action;
		Id = commandId;
	}

	public object Id { get; set; }

	public UICommandInvokedHandler Invoked { get; set; }

	public string Label { get; set; }
}

/// <summary>What a presenter shows for one message dialog.</summary>
sealed class MessageDialogRequest
{
	public string Title { get; set; } = string.Empty;

	public string Content { get; set; } = string.Empty;

	public IReadOnlyList<string> Labels { get; set; } = Array.Empty<string>();

	public int DefaultIndex { get; set; }

	public int CancelIndex { get; set; } = -1;

	public Wpf.Window? Owner { get; set; }
}

/// <summary>Shows a message dialog and returns the index of the button pressed, or -1 when it was dismissed.</summary>
interface IMessageDialogPresenter
{
	Task<int> ShowAsync(MessageDialogRequest request);
}

/// <summary>
/// A modal message with up to three buttons, shown as a GTK alert dialog over the window set with
/// <see cref="InitializeWithWindow"/> (or on its own without one). <see cref="ShowAsync"/> completes with the
/// command the user pressed after running its <see cref="IUICommand.Invoked"/> handler. Without commands a "Close"
/// command is added and returned. A dialog dismissed with the Escape key or by closing it completes with the
/// command at <see cref="CancelCommandIndex"/> (null when it is not set). A fourth command throws
/// <see cref="InvalidOperationException"/> when it is added, as in Windows. <see cref="Options"/> is stored: GTK
/// dialogs need no input delay. Several dialogs may be pending; they stack as modal dialogs do.
/// </summary>
public sealed class MessageDialog
{
	const int MaxCommands = 3;

	static IMessageDialogPresenter? _presenter;

	readonly CommandList _commands = new CommandList();

	public MessageDialog(string content)
		: this(content, string.Empty)
	{
	}

	public MessageDialog(string content, string title)
	{
		Content = content ?? string.Empty;
		Title = title ?? string.Empty;
	}

	internal static IMessageDialogPresenter Presenter
	{
		get => _presenter ??= new GtkMessageDialogPresenter();
		set => _presenter = value;
	}

	public uint CancelCommandIndex { get; set; } = uint.MaxValue;

	public IList<IUICommand> Commands => _commands;

	public string Content { get; set; }

	public uint DefaultCommandIndex { get; set; }

	public MessageDialogOptions Options { get; set; }

	public string Title { get; set; }

	public IAsyncOperation<IUICommand> ShowAsync()
	{
		var commands = _commands.ToList();
		bool implicitClose = commands.Count == 0;
		if (implicitClose)
			commands.Add(new UICommand("Close"));
		var request = new MessageDialogRequest
		{
			Title = Title,
			Content = Content,
			Labels = commands.Select(c => c.Label ?? string.Empty).ToList(),
			DefaultIndex = DefaultCommandIndex < commands.Count ? (int)DefaultCommandIndex : 0,
			CancelIndex = !implicitClose && CancelCommandIndex < commands.Count ? (int)CancelCommandIndex : -1,
		};
		var handle = InitializeWithWindow.HandleOf(this);
		var resolver = PlatformServices.WindowResolver;
		var presenter = Presenter;
		return UiThread.RunAsync(async () =>
		{
			request.Owner = handle == IntPtr.Zero ? null : resolver((ulong)(long)handle);
			int index = await presenter.ShowAsync(request).ConfigureAwait(true);
			if (index < 0)
				index = request.CancelIndex;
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
				throw new InvalidOperationException("A message dialog has at most three commands.");
			base.InsertItem(index, item);
		}
	}
}

/// <summary>Shows the dialog as a <c>Gtk.AlertDialog</c>; needs a display, so no test runs it.</summary>
sealed class GtkMessageDialogPresenter : IMessageDialogPresenter
{
	static readonly HashSet<object> _pending = new HashSet<object>();

	public Task<int> ShowAsync(MessageDialogRequest request)
	{
		var completion = new TaskCompletionSource<int>();
		bool hasTitle = request.Title.Length > 0;
		var dialog = new Gtk.AlertDialog
		{
			Message = hasTitle ? request.Title : request.Content,
			Detail = hasTitle ? request.Content : string.Empty,
			Buttons = request.Labels.ToArray(),
			DefaultButton = request.DefaultIndex,
			CancelButton = request.CancelIndex,
			Modal = true,
		};
		GLib.AsyncReadyCallback? done = null;
		done = (source, result, data) =>
		{
			lock (_pending)
				_pending.Remove(done!);
			try { completion.TrySetResult(dialog.ChooseFinish(result)); }
			catch (GLib.GException) { completion.TrySetResult(-1); }
		};
		lock (_pending)
			_pending.Add(done);
		dialog.Choose(request.Owner?.Widget as Gtk.Window, null!, done);
		return completion.Task;
	}
}
