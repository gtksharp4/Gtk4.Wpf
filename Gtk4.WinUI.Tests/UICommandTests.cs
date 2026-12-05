using System;
using System.Windows.Input;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>XamlUICommand, StandardUICommand and the context request arguments.</summary>
public class UICommandTests : GtkTestBase
{
	sealed class Recording : ICommand
	{
		public bool Allowed = true;
		public int Executed;
		public object? Last;

		public event EventHandler? CanExecuteChanged;

		public bool CanExecute(object? parameter) => Allowed;

		public void Execute(object? parameter)
		{
			Executed++;
			Last = parameter;
		}

		public void Raise() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
	}

	[Fact]
	public void Execute_raises_ExecuteRequested_with_the_parameter_then_runs_the_wrapped_command()
	{
		Run(() =>
		{
			var wrapped = new Recording();
			var command = new XamlUICommand { Command = wrapped, Label = "Do", Description = "Does", AccessKey = "D" };
			object? seen = null;
			command.ExecuteRequested += (s, e) => seen = e.Parameter;
			command.Execute("p");
			Assert.Equal("p", seen);
			Assert.Equal(1, wrapped.Executed);
			Assert.Equal("p", wrapped.Last);
			Assert.Equal("Do", command.Label);
			Assert.Equal("Does", command.Description);
			Assert.Equal("D", command.AccessKey);
		});
	}

	[Fact]
	public void CanExecute_starts_from_the_wrapped_command_and_handlers_can_override_it()
	{
		Run(() =>
		{
			var command = new XamlUICommand();
			Assert.True(command.CanExecute(null));
			var wrapped = new Recording { Allowed = false };
			command.Command = wrapped;
			Assert.False(command.CanExecute(null));
			command.CanExecuteRequested += (s, e) => e.CanExecute = e.Parameter is "yes";
			Assert.True(command.CanExecute("yes"));
			Assert.False(command.CanExecute("no"));
		});
	}

	[Fact]
	public void CanExecuteChanged_follows_NotifyCanExecuteChanged_and_the_wrapped_command()
	{
		Run(() =>
		{
			var wrapped = new Recording();
			var command = new XamlUICommand { Command = wrapped };
			int changes = 0;
			command.CanExecuteChanged += (s, e) => changes++;
			command.NotifyCanExecuteChanged();
			wrapped.Raise();
			Assert.Equal(2, changes);
			command.Command = null!;
			wrapped.Raise();
			Assert.Equal(3, changes);
		});
	}

	[Fact]
	public void A_Button_runs_a_XamlUICommand_through_its_Command()
	{
		Run(() =>
		{
			var command = new XamlUICommand();
			int runs = 0;
			command.ExecuteRequested += (s, e) => runs++;
			var button = new Button { Command = command };
			((System.Windows.Controls.Button)button.Peer).AutomationClick();
			Assert.Equal(1, runs);
		});
	}

	[Theory]
	[InlineData(StandardUICommandKind.Cut, "Cut", VirtualKey.X, VirtualKeyModifiers.Control)]
	[InlineData(StandardUICommandKind.Copy, "Copy", VirtualKey.C, VirtualKeyModifiers.Control)]
	[InlineData(StandardUICommandKind.Paste, "Paste", VirtualKey.V, VirtualKeyModifiers.Control)]
	[InlineData(StandardUICommandKind.SelectAll, "Select all", VirtualKey.A, VirtualKeyModifiers.Control)]
	[InlineData(StandardUICommandKind.Delete, "Delete", VirtualKey.Delete, VirtualKeyModifiers.None)]
	[InlineData(StandardUICommandKind.Undo, "Undo", VirtualKey.Z, VirtualKeyModifiers.Control)]
	[InlineData(StandardUICommandKind.Redo, "Redo", VirtualKey.Y, VirtualKeyModifiers.Control)]
	public void A_StandardUICommand_has_the_label_and_shortcut_of_its_kind(
		StandardUICommandKind kind, string label, VirtualKey key, VirtualKeyModifiers modifiers)
	{
		Run(() =>
		{
			var command = new StandardUICommand(kind);
			Assert.Equal(kind, command.Kind);
			Assert.Equal(label, command.Label);
			var accelerator = Assert.Single(command.KeyboardAccelerators);
			Assert.Equal(key, accelerator.Key);
			Assert.Equal(modifiers, accelerator.Modifiers);
		});
	}

	[Fact]
	public void StandardUICommand_without_a_kind_or_with_Share_has_no_shortcut_and_changing_the_kind_replaces_it()
	{
		Run(() =>
		{
			var command = new StandardUICommand();
			Assert.Equal(StandardUICommandKind.None, command.Kind);
			Assert.Empty(command.KeyboardAccelerators);
			command.Kind = StandardUICommandKind.Copy;
			command.Kind = StandardUICommandKind.Share;
			Assert.Empty(command.KeyboardAccelerators);
			Assert.Equal("Share", command.Label);
		});
	}

	[Fact]
	public void ContextRequestedEventArgs_has_no_position_for_a_key_press_and_converts_one_for_a_pointer()
	{
		Run(() =>
		{
			var args = new ContextRequestedEventArgs();
			Assert.False(args.Handled);
			Assert.False(args.TryGetPosition(new Canvas(), out _));
			var canvas = new Canvas();
			var rect = new Microsoft.UI.Xaml.Shapes.Rectangle { Width = 10, Height = 10 };
			Canvas.SetLeft(rect, 30);
			canvas.Children.Add(rect);
			var window = new Microsoft.UI.Xaml.Window { NoActivate = true, Content = canvas };
			window.Activate();
			Assert.True(Pump(() => rect.Peer.ActualWidth > 0 && rect.Peer.Widget.IsMapped));
			var pointer = new ContextRequestedEventArgs { Origin = rect, Position = new Windows.Foundation.Point(2, 3) };
			Assert.True(pointer.TryGetPosition(canvas, out var at));
			Assert.Equal(32, at.X, 3);
			Assert.Equal(3, at.Y, 3);
			window.Close();
		});
	}
}
