using System.Windows.Input;
using Wpf = System.Windows;
using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public class ButtonBase : ContentControl
{
	RoutedEventHandler? _click;
	bool _hooked;

	protected ButtonBase()
	{
	}

	public static DependencyProperty CommandProperty { get; } = DependencyProperty.Register(
		nameof(Command), typeof(ICommand), typeof(ButtonBase), new PropertyMetadata(null!));

	public static DependencyProperty CommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(CommandParameter), typeof(object), typeof(ButtonBase), new PropertyMetadata(null!));

	public ICommand Command
	{
		get => (ICommand)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public object CommandParameter
	{
		get => GetValue(CommandParameterProperty);
		set => SetValue(CommandParameterProperty, value);
	}

	public event RoutedEventHandler Click
	{
		add
		{
			_click += value;
			if (_hooked) return;
			_hooked = true;
			((WpfP.ButtonBase)Peer).Click += (s, e) => _click?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
		}
		remove => _click -= value;
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == CommandProperty) ((WpfP.ButtonBase)Peer).Command = (ICommand?)value;
		else if (dp == CommandParameterProperty) ((WpfP.ButtonBase)Peer).CommandParameter = value;
	}
}
