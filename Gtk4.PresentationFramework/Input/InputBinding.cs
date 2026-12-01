using System;

namespace System.Windows.Input;

/// <summary>
/// Associates an <see cref="InputGesture"/> with an <see cref="ICommand"/>. When the gesture fires the command is
/// executed (if <see cref="ICommand.CanExecute"/>). As in WPF it is a <see cref="Freezable"/>: the element whose
/// <see cref="UIElement.InputBindings"/> hold it is its inheritance context, so <c>Command="{Binding ...}"</c>
/// resolves against that element's DataContext and ancestors.
/// </summary>
public class InputBinding : Freezable
{
	/// <summary>Identifies <see cref="Command"/>.</summary>
	public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
		nameof(Command), typeof(ICommand), typeof(InputBinding), new PropertyMetadata(null));

	/// <summary>Identifies <see cref="CommandParameter"/>.</summary>
	public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
		nameof(CommandParameter), typeof(object), typeof(InputBinding), new PropertyMetadata(null));

	/// <summary>Identifies <see cref="CommandTarget"/>.</summary>
	public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
		nameof(CommandTarget), typeof(UIElement), typeof(InputBinding), new PropertyMetadata(null));

	InputGesture? _gesture;

	/// <summary>Creates a binding with no command or gesture (XAML sets them).</summary>
	protected InputBinding() { }

	/// <param name="command">The command.</param>
	/// <param name="gesture">The gesture that triggers it.</param>
	public InputBinding(ICommand command, InputGesture gesture)
	{
		Command = command ?? throw new ArgumentNullException(nameof(command));
		_gesture = gesture ?? throw new ArgumentNullException(nameof(gesture));
	}

	/// <summary>The gesture that triggers this binding.</summary>
	public virtual InputGesture? Gesture
	{
		get => _gesture;
		set
		{
			ThrowIfFrozen();
			_gesture = value ?? throw new ArgumentNullException(nameof(value));
		}
	}

	/// <summary>The command to execute when the gesture matches.</summary>
	public ICommand? Command
	{
		get => (ICommand?)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	/// <summary>Optional parameter passed to <see cref="ICommand.Execute"/>.</summary>
	public object? CommandParameter
	{
		get => GetValue(CommandParameterProperty);
		set => SetValue(CommandParameterProperty, value);
	}

	/// <summary>Optional explicit command target (may be used by routing).</summary>
	public UIElement? CommandTarget
	{
		get => (UIElement?)GetValue(CommandTargetProperty);
		set => SetValue(CommandTargetProperty, value);
	}

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => (Freezable)Activator.CreateInstance(GetType(), true)!;

	/// <inheritdoc/>
	protected override void CloneOverride(Freezable destination, bool currentValueOnly)
	{
		base.CloneOverride(destination, currentValueOnly);
		((InputBinding)destination)._gesture = _gesture;
	}
}

/// <summary>Associates a <see cref="KeyGesture"/> with an <see cref="ICommand"/>.</summary>
public class KeyBinding : InputBinding
{
	/// <summary>Creates a binding with no command or key (XAML sets <see cref="Key"/> or the gesture).</summary>
	public KeyBinding() { }

	/// <param name="command">The command.</param>
	/// <param name="gesture">The key gesture.</param>
	public KeyBinding(ICommand command, KeyGesture gesture)
		: base(command, gesture) { }

	/// <param name="command">The command.</param>
	/// <param name="key">The key.</param>
	/// <param name="modifiers">Modifiers.</param>
	public KeyBinding(ICommand command, Key key, ModifierKeys modifiers)
		: base(command, new KeyGesture(key, modifiers)) { }

	/// <summary>Returns the gesture cast as <see cref="KeyGesture"/>.</summary>
	public KeyGesture? KeyGesture => (KeyGesture?)Gesture;

	/// <summary>The gesture, which must be a <see cref="Input.KeyGesture"/>.</summary>
	public override InputGesture? Gesture
	{
		get => base.Gesture;
		set => base.Gesture = value as KeyGesture
			?? throw new ArgumentException("A KeyBinding takes a KeyGesture.", nameof(value));
	}

	/// <summary>The key of the gesture (<see cref="Key.None"/> while there is none).</summary>
	public Key Key
	{
		get => KeyGesture?.Key ?? Key.None;
		set => Gesture = new KeyGesture(value, Modifiers);
	}

	/// <summary>The modifiers of the gesture.</summary>
	public ModifierKeys Modifiers
	{
		get => KeyGesture?.Modifiers ?? ModifierKeys.None;
		set => Gesture = new KeyGesture(Key, value);
	}
}

/// <summary>Associates a <see cref="MouseGesture"/> with an <see cref="ICommand"/>.</summary>
public class MouseBinding : InputBinding
{
	/// <summary>Creates a binding with no command or action (XAML sets <see cref="MouseAction"/> or the gesture).</summary>
	public MouseBinding() { }

	/// <param name="command">The command.</param>
	/// <param name="gesture">The mouse gesture.</param>
	public MouseBinding(ICommand command, MouseGesture gesture)
		: base(command, gesture) { }

	/// <summary>Returns the gesture cast as <see cref="MouseGesture"/>.</summary>
	public MouseGesture? MouseGesture => (MouseGesture?)Gesture;

	/// <summary>The gesture, which must be a <see cref="Input.MouseGesture"/>.</summary>
	public override InputGesture? Gesture
	{
		get => base.Gesture;
		set => base.Gesture = value as MouseGesture
			?? throw new ArgumentException("A MouseBinding takes a MouseGesture.", nameof(value));
	}

	/// <summary>The mouse action of the gesture (<see cref="MouseAction.None"/> while there is none).</summary>
	public MouseAction MouseAction
	{
		get => MouseGesture?.MouseAction ?? MouseAction.None;
		set => Gesture = new MouseGesture(value, MouseGesture?.Modifiers ?? ModifierKeys.None);
	}
}
