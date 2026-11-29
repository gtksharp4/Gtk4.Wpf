using System;
using System.Windows.Input;

namespace System.Windows.Documents;

public partial class Hyperlink : ICommandSource
{
	/// <summary>Identifies <see cref="Command"/>.</summary>
	public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
		nameof(Command), typeof(ICommand), typeof(Hyperlink),
		new PropertyMetadata(null, (d, e) =>
			((Hyperlink)d).CommandHelper.OnCommandChanged(e.OldValue as ICommand, e.NewValue as ICommand)));

	/// <summary>Identifies <see cref="CommandParameter"/>.</summary>
	public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
		nameof(CommandParameter), typeof(object), typeof(Hyperlink), new PropertyMetadata(null));

	/// <summary>Identifies <see cref="CommandTarget"/>.</summary>
	public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
		nameof(CommandTarget), typeof(IInputElement), typeof(Hyperlink), new PropertyMetadata(null));

	/// <summary>Gets or sets the command run when the link is activated.</summary>
	public ICommand? Command
	{
		get => (ICommand?)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	/// <summary>Gets or sets the parameter passed to <see cref="Command"/>.</summary>
	public object? CommandParameter
	{
		get => GetValue(CommandParameterProperty);
		set => SetValue(CommandParameterProperty, value);
	}

	/// <summary>Gets or sets the element a <see cref="RoutedCommand"/> is routed to.</summary>
	public IInputElement? CommandTarget
	{
		get => (IInputElement?)GetValue(CommandTargetProperty);
		set => SetValue(CommandTargetProperty, value);
	}

	CommandSourceHelper? _commandHelper;
	CommandSourceHelper CommandHelper => _commandHelper ??= new CommandSourceHelper(this, () => { });

	/// <summary>The command target: CommandTarget, else the nearest UIElement up the logical parent chain.</summary>
	IInputElement? EffectiveCommandTarget
	{
		get
		{
			if (CommandTarget != null) return CommandTarget;
			DependencyObject? current = Parent;
			for (int steps = 0; current != null && steps < 1000; steps++)
			{
				if (current is UIElement ui) return ui;
				current = (current as FrameworkContentElement)?.Parent;
			}
			return null;
		}
	}

	/// <summary>
	/// Whether activation may proceed. Stands in for WPF's IsEnabledCore coercion (<c>base &amp;&amp; CanExecute</c>):
	/// ContentElement has no IsEnabled here, so a link whose command cannot execute simply ignores activation.
	/// </summary>
	internal bool CanActivate
	{
		get
		{
			var cmd = Command;
			if (cmd == null) return true;
			return cmd is RoutedCommand rc
				? rc.CanExecute(CommandParameter, EffectiveCommandTarget)
				: cmd.CanExecute(CommandParameter);
		}
	}

	void InvokeCommand()
	{
		var cmd = Command;
		if (cmd is RoutedCommand rc) rc.Execute(CommandParameter, EffectiveCommandTarget);
		else cmd?.Execute(CommandParameter);
	}
}
