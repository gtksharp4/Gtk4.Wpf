using System.Windows.Input;
using Wpf = System.Windows;
using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public partial class ButtonBase : ContentControl
{
	RoutedEventHandler? _click;

	/// <summary>The peer of a bare ButtonBase subclass; derived controls override it with their own.</summary>
	internal override Wpf.FrameworkElement CreatePeer() => new Wpf.Controls.Button();

	protected ButtonBase()
	{
		HookPressState();
		// The look is the default template of the layer, drawn over the native button.
		((WpfP.ButtonBase)Peer).HostsTemplate = true;
		((WpfP.ButtonBase)Peer).Click += (s, e) =>
		{
			_click?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
			AfterClick();
		};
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
		add => _click += value;
		remove => _click -= value;
	}

	/// <summary>Runs after the Click handlers: a derived button acts on the click here.</summary>
	internal virtual void AfterClick()
	{
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == CommandProperty)
		{
			((WpfP.ButtonBase)Peer).Command = (ICommand?)value;
			WatchCommand((ICommand?)value);
		}
		else if (dp == CommandParameterProperty)
		{
			((WpfP.ButtonBase)Peer).CommandParameter = value;
			OnEffectiveEnabledChanged();
		}
		else ApplyStateToPeer(dp, value);
	}
}
