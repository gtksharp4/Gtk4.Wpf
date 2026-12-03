using System;
using System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public partial class ButtonBase
{
	ICommand? _watchedCommand;
	EventHandler? _canExecuteChanged;

	/// <summary>A command that cannot execute disables the button without touching the property.</summary>
	internal override bool EffectiveEnabled =>
		base.EffectiveEnabled && (Command == null || Command.CanExecute(CommandParameter));

	/// <summary>Follows the command's CanExecute: a change of it is a change of IsEnabled.</summary>
	void WatchCommand(ICommand? command)
	{
		if (_watchedCommand != null && _canExecuteChanged != null)
			_watchedCommand.CanExecuteChanged -= _canExecuteChanged;
		_watchedCommand = command;
		_canExecuteChanged = null;
		if (command != null)
		{
			_canExecuteChanged = (s, e) => OnEffectiveEnabledChanged();
			command.CanExecuteChanged += _canExecuteChanged;
		}
		OnEffectiveEnabledChanged();
	}
}
