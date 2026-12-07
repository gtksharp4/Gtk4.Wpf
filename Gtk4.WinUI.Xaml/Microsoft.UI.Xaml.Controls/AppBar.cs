using System;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>An element that can be a member of a command bar.</summary>
public interface ICommandBarElement
{
	bool IsCompact { get; set; }
#if !GTK4_UWP

	int DynamicOverflowOrder { get; set; }

	bool IsInOverflow { get; }
#endif
}

#if GTK4_UWP
/// <summary>The overflow members of a command bar element (UWP splits them from <see cref="ICommandBarElement"/>).</summary>
public interface ICommandBarElement2
{
	int DynamicOverflowOrder { get; set; }

	bool IsInOverflow { get; }
}
#endif

/// <summary>The base of the command bar: a bar with an open (expanded) state. Template settings are not implemented.</summary>
public partial class AppBar : ContentControl
{
	EventHandler<object>? _opening;
	EventHandler<object>? _opened;
	EventHandler<object>? _closing;
	EventHandler<object>? _closed;

	public AppBar()
	{
	}

	public static DependencyProperty IsOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsOpen), typeof(bool), typeof(AppBar), new PropertyMetadata(false, OnIsOpenChanged));

	public static DependencyProperty IsStickyProperty { get; } = DependencyProperty.Register(
		nameof(IsSticky), typeof(bool), typeof(AppBar), new PropertyMetadata(false));

	public static DependencyProperty ClosedDisplayModeProperty { get; } = DependencyProperty.Register(
		nameof(ClosedDisplayMode), typeof(AppBarClosedDisplayMode), typeof(AppBar),
		new PropertyMetadata(AppBarClosedDisplayMode.Compact));

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(AppBar),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	/// <summary>Whether the bar is expanded: for a command bar, its overflow of secondary commands is shown.</summary>
	public bool IsOpen
	{
		get => (bool)GetValue(IsOpenProperty);
		set => SetValue(IsOpenProperty, value);
	}

	public bool IsSticky
	{
		get => (bool)GetValue(IsStickyProperty);
		set => SetValue(IsStickyProperty, value);
	}

	public AppBarClosedDisplayMode ClosedDisplayMode
	{
		get => (AppBarClosedDisplayMode)GetValue(ClosedDisplayModeProperty);
		set => SetValue(ClosedDisplayModeProperty, value);
	}

	public LightDismissOverlayMode LightDismissOverlayMode
	{
		get => (LightDismissOverlayMode)GetValue(LightDismissOverlayModeProperty);
		set => SetValue(LightDismissOverlayModeProperty, value);
	}

	public event EventHandler<object> Opening
	{
		add => _opening += value;
		remove => _opening -= value;
	}

	public event EventHandler<object> Opened
	{
		add => _opened += value;
		remove => _opened -= value;
	}

	public event EventHandler<object> Closing
	{
		add => _closing += value;
		remove => _closing -= value;
	}

	public event EventHandler<object> Closed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	protected virtual void OnOpening(object e) => _opening?.Invoke(this, e);

	protected virtual void OnOpened(object e) => _opened?.Invoke(this, e);

	protected virtual void OnClosing(object e) => _closing?.Invoke(this, e);

	protected virtual void OnClosed(object e) => _closed?.Invoke(this, e);

	/// <summary>Shows the expanded state; called when IsOpen becomes true.</summary>
	internal virtual void Expand()
	{
	}

	/// <summary>Hides the expanded state; called when IsOpen becomes false.</summary>
	internal virtual void Collapse()
	{
	}

	/// <summary>Sets IsOpen from the expanded state (a dismissed overflow), without expanding again.</summary>
	internal void SetOpenFromState(bool open)
	{
		if (IsOpen == open)
			return;
		_syncing = true;
		try
		{
			SetValue(IsOpenProperty, open);
		}
		finally
		{
			_syncing = false;
		}
	}

	bool _syncing;

	static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var bar = (AppBar)d;
		if (bar._syncing)
			return;
		if ((bool)e.NewValue)
		{
			bar.OnOpening(bar);
			bar.Expand();
			bar.OnOpened(bar);
		}
		else
		{
			bar.OnClosing(bar);
			bar.Collapse();
			bar.OnClosed(bar);
		}
	}
}
