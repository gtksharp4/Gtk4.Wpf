using Windows.Foundation;
using WpfI = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Focus engagement: a control with <see cref="IsFocusEngagementEnabled"/> takes the arrow and other keys for itself only
/// once the user engages it with Enter (the keyboard stands in for the gamepad A button); Escape or
/// <see cref="RemoveFocusEngagement"/> disengages it, and so does focus leaving the control. Setting IsFocusEngaged on a
/// control whose engagement is not enabled has no effect. <see cref="RequiresPointer"/> is stored: the engine has no
/// virtual pointer to hand out.
/// </summary>
public partial class Control
{
	TypedEventHandler<Control, FocusEngagedEventArgs>? _focusEngaged;
	TypedEventHandler<Control, FocusDisengagedEventArgs>? _focusDisengaged;
	bool _engagementHooked;

	public static DependencyProperty IsFocusEngagementEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsFocusEngagementEnabled), typeof(bool), typeof(Control),
		new PropertyMetadata(false, OnEngagementEnabledChanged));

	public static DependencyProperty IsFocusEngagedProperty { get; } = DependencyProperty.Register(
		nameof(IsFocusEngaged), typeof(bool), typeof(Control), new PropertyMetadata(false, OnEngagedChanged));

	public static DependencyProperty RequiresPointerProperty { get; } = DependencyProperty.Register(
		nameof(RequiresPointer), typeof(RequiresPointer), typeof(Control), new PropertyMetadata(RequiresPointer.Never));

	public bool IsFocusEngagementEnabled
	{
		get => (bool)GetValue(IsFocusEngagementEnabledProperty);
		set => SetValue(IsFocusEngagementEnabledProperty, value);
	}

	public bool IsFocusEngaged
	{
		get => (bool)GetValue(IsFocusEngagedProperty);
		set => SetValue(IsFocusEngagedProperty, value);
	}

	public RequiresPointer RequiresPointer
	{
		get => (RequiresPointer)GetValue(RequiresPointerProperty);
		set => SetValue(RequiresPointerProperty, value);
	}

	/// <summary>Raised when the control becomes engaged.</summary>
	public event TypedEventHandler<Control, FocusEngagedEventArgs> FocusEngaged
	{
		add => _focusEngaged += value;
		remove => _focusEngaged -= value;
	}

	/// <summary>Raised when the control stops being engaged.</summary>
	public event TypedEventHandler<Control, FocusDisengagedEventArgs> FocusDisengaged
	{
		add => _focusDisengaged += value;
		remove => _focusDisengaged -= value;
	}

	public void RemoveFocusEngagement() => IsFocusEngaged = false;

	static void OnEngagementEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var control = (Control)d;
		if ((bool)e.NewValue)
			control.HookEngagement();
		else
			control.IsFocusEngaged = false;
	}

	static void OnEngagedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var control = (Control)d;
		if ((bool)e.NewValue)
		{
			if (!control.IsFocusEngagementEnabled)
			{
				control.SetValue(IsFocusEngagedProperty, false);
				return;
			}
			control._focusEngaged?.Invoke(control, new FocusEngagedEventArgs { OriginalSource = control });
		}
		else
			control._focusDisengaged?.Invoke(control, new FocusDisengagedEventArgs { OriginalSource = control });
	}

	void HookEngagement()
	{
		if (_engagementHooked)
			return;
		_engagementHooked = true;
		Peer.KeyDown += (s, e) =>
		{
			if (!IsFocusEngagementEnabled || e.Handled)
				return;
			if (e.Key == WpfI.Key.Enter && !IsFocusEngaged && ReferenceEquals(e.OriginalSource, Peer))
			{
				IsFocusEngaged = true;
				e.Handled = true;
			}
			else if (e.Key == WpfI.Key.Escape && IsFocusEngaged)
			{
				IsFocusEngaged = false;
				e.Handled = true;
			}
		};
		Peer.IsKeyboardFocusWithinChanged += (s, e) =>
		{
			if (!Peer.IsKeyboardFocusWithin)
				IsFocusEngaged = false;
		};
	}
}
