using System;
using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Windows.System;

namespace Microsoft.UI.Xaml.Input;

public enum StandardUICommandKind
{
	None = 0,
	Cut = 1,
	Copy = 2,
	Paste = 3,
	SelectAll = 4,
	Delete = 5,
	Share = 6,
	Save = 7,
	Open = 8,
	Close = 9,
	Pause = 10,
	Play = 11,
	Stop = 12,
	Forward = 13,
	Backward = 14,
	Undo = 15,
	Redo = 16,
}

public sealed class ExecuteRequestedEventArgs
{
	internal ExecuteRequestedEventArgs(object? parameter)
	{
		Parameter = parameter!;
	}

	public object Parameter { get; }
}

public sealed class CanExecuteRequestedEventArgs
{
	internal CanExecuteRequestedEventArgs(object? parameter, bool canExecute)
	{
		Parameter = parameter!;
		CanExecute = canExecute;
	}

	public bool CanExecute { get; set; }

	public object Parameter { get; }
}

/// <summary>
/// A command with the text and shortcuts a control shows for it. <see cref="Execute"/> raises
/// <see cref="ExecuteRequested"/> and then runs <see cref="Command"/> when one is set; <see cref="CanExecute"/>
/// starts from <see cref="Command"/> (true without one) and lets <see cref="CanExecuteRequested"/> handlers change it.
/// </summary>
public class XamlUICommand : DependencyObject, ICommand
{
	readonly List<KeyboardAccelerator> _accelerators = new List<KeyboardAccelerator>();
	EventHandler? _canExecuteChanged;
	TypedEventHandler<XamlUICommand, CanExecuteRequestedEventArgs>? _canExecuteRequested;
	TypedEventHandler<XamlUICommand, ExecuteRequestedEventArgs>? _executeRequested;
	ICommand? _watched;

	public XamlUICommand()
	{
		SetValue(KeyboardAcceleratorsProperty, _accelerators);
	}

	public static DependencyProperty AccessKeyProperty { get; } = DependencyProperty.Register(
		nameof(AccessKey), typeof(string), typeof(XamlUICommand), new PropertyMetadata(string.Empty));

	public static DependencyProperty CommandProperty { get; } = DependencyProperty.Register(
		nameof(Command), typeof(ICommand), typeof(XamlUICommand), new PropertyMetadata(null!));

	public static DependencyProperty DescriptionProperty { get; } = DependencyProperty.Register(
		nameof(Description), typeof(string), typeof(XamlUICommand), new PropertyMetadata(string.Empty));

	public static DependencyProperty IconSourceProperty { get; } = DependencyProperty.Register(
		nameof(IconSource), typeof(IconSource), typeof(XamlUICommand), new PropertyMetadata(null!));

	public static DependencyProperty KeyboardAcceleratorsProperty { get; } = DependencyProperty.Register(
		nameof(KeyboardAccelerators), typeof(IList<KeyboardAccelerator>), typeof(XamlUICommand),
		new PropertyMetadata(null!));

	public static DependencyProperty LabelProperty { get; } = DependencyProperty.Register(
		nameof(Label), typeof(string), typeof(XamlUICommand), new PropertyMetadata(string.Empty));

	public string AccessKey
	{
		get => (string)GetValue(AccessKeyProperty);
		set => SetValue(AccessKeyProperty, value);
	}

	public ICommand Command
	{
		get => (ICommand)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public string Description
	{
		get => (string)GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	public IconSource IconSource
	{
		get => (IconSource)GetValue(IconSourceProperty);
		set => SetValue(IconSourceProperty, value);
	}

	public IList<KeyboardAccelerator> KeyboardAccelerators => _accelerators;

	public string Label
	{
		get => (string)GetValue(LabelProperty);
		set => SetValue(LabelProperty, value);
	}

	public event EventHandler? CanExecuteChanged
	{
		add => _canExecuteChanged += value;
		remove => _canExecuteChanged -= value;
	}

	public event TypedEventHandler<XamlUICommand, CanExecuteRequestedEventArgs> CanExecuteRequested
	{
		add => _canExecuteRequested += value;
		remove => _canExecuteRequested -= value;
	}

	public event TypedEventHandler<XamlUICommand, ExecuteRequestedEventArgs> ExecuteRequested
	{
		add => _executeRequested += value;
		remove => _executeRequested -= value;
	}

	public void NotifyCanExecuteChanged() => _canExecuteChanged?.Invoke(this, EventArgs.Empty);

	public virtual bool CanExecute(object? parameter)
	{
		var args = new CanExecuteRequestedEventArgs(parameter, Command?.CanExecute(parameter) ?? true);
		_canExecuteRequested?.Invoke(this, args);
		return args.CanExecute;
	}

	public virtual void Execute(object? parameter)
	{
		_executeRequested?.Invoke(this, new ExecuteRequestedEventArgs(parameter));
		Command?.Execute(parameter);
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp != CommandProperty)
			return;
		if (_watched != null)
			_watched.CanExecuteChanged -= OnWrappedCanExecuteChanged;
		_watched = newValue as ICommand;
		if (_watched != null)
			_watched.CanExecuteChanged += OnWrappedCanExecuteChanged;
		NotifyCanExecuteChanged();
	}

	void OnWrappedCanExecuteChanged(object? sender, EventArgs e) => NotifyCanExecuteChanged();
}

/// <summary>
/// A <see cref="XamlUICommand"/> with the label and the usual shortcut of a platform command. The labels are English
/// and the descriptions and icons are left empty; the shortcuts are the Windows ones for Cut, Copy, Paste, SelectAll,
/// Delete, Save, Open, Undo and Redo.
/// </summary>
public class StandardUICommand : XamlUICommand
{
	public StandardUICommand()
	{
	}

	public StandardUICommand(StandardUICommandKind kind)
	{
		Kind = kind;
	}

	public static DependencyProperty KindProperty { get; } = DependencyProperty.Register(
		nameof(Kind), typeof(StandardUICommandKind), typeof(StandardUICommand),
		new PropertyMetadata(StandardUICommandKind.None));

	public StandardUICommandKind Kind
	{
		get => (StandardUICommandKind)GetValue(KindProperty);
		set => SetValue(KindProperty, value);
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		base.OnPropertyChangedCore(dp, oldValue, newValue);
		if (dp != KindProperty)
			return;
		var kind = (StandardUICommandKind)newValue!;
		Label = LabelOf(kind);
		KeyboardAccelerators.Clear();
		var (key, modifiers) = ShortcutOf(kind);
		if (key != VirtualKey.None)
			KeyboardAccelerators.Add(new KeyboardAccelerator { Key = key, Modifiers = modifiers });
	}

	static string LabelOf(StandardUICommandKind kind) => kind switch
	{
		StandardUICommandKind.None => string.Empty,
		StandardUICommandKind.SelectAll => "Select all",
		StandardUICommandKind.Backward => "Back",
		_ => kind.ToString(),
	};

	static (VirtualKey, VirtualKeyModifiers) ShortcutOf(StandardUICommandKind kind) => kind switch
	{
		StandardUICommandKind.Cut => (VirtualKey.X, VirtualKeyModifiers.Control),
		StandardUICommandKind.Copy => (VirtualKey.C, VirtualKeyModifiers.Control),
		StandardUICommandKind.Paste => (VirtualKey.V, VirtualKeyModifiers.Control),
		StandardUICommandKind.SelectAll => (VirtualKey.A, VirtualKeyModifiers.Control),
		StandardUICommandKind.Delete => (VirtualKey.Delete, VirtualKeyModifiers.None),
		StandardUICommandKind.Save => (VirtualKey.S, VirtualKeyModifiers.Control),
		StandardUICommandKind.Open => (VirtualKey.O, VirtualKeyModifiers.Control),
		StandardUICommandKind.Undo => (VirtualKey.Z, VirtualKeyModifiers.Control),
		StandardUICommandKind.Redo => (VirtualKey.Y, VirtualKeyModifiers.Control),
		_ => (VirtualKey.None, VirtualKeyModifiers.None),
	};
}

/// <summary>The arguments of a context request (right-click, or the keyboard menu key).</summary>
public sealed class ContextRequestedEventArgs : RoutedEventArgs
{
	public ContextRequestedEventArgs()
	{
	}

	public bool Handled { get; set; }

	/// <summary>Where the request happened in the coordinates of <see cref="Origin"/>; null for a key press.</summary>
	internal Point? Position { get; set; }

	/// <summary>The element that <see cref="Position"/> is relative to.</summary>
	internal UIElement? Origin { get; set; }

	/// <summary>The request position relative to <paramref name="relativeTo"/>; false when there is none (a key press).</summary>
	public bool TryGetPosition(UIElement relativeTo, out Point point)
	{
		point = default;
		if (Position is not { } at || Origin == null)
			return false;
		point = relativeTo == null ? Origin.TransformToVisual(null!).TransformPoint(at)
			: Origin.TransformToVisual(relativeTo).TransformPoint(at);
		return true;
	}
}
