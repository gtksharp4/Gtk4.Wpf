using Microsoft.UI.Xaml.Input;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// Keyboard focus of a link. A link has no widget; GTK's label that shows it owns a focus link that Tab walks in
/// document order and that carries the focus rectangle. <see cref="Focus"/> steps that navigation to the link,
/// <see cref="GotFocus"/>, <see cref="LostFocus"/> and <see cref="FocusState"/> follow it (Tab, a programmatic
/// <see cref="Focus"/>, and the block losing the focus). Deviations: <see cref="TabIndex"/> and the XYFocus members
/// are stored (the links of one block are visited in document order and arrows do not move between links);
/// <see cref="IsTabStop"/> false on every link of a block takes the block out of the Tab order, but one link of
/// several cannot be skipped; <see cref="ElementSoundMode"/> is stored (the layer plays no element sounds).
/// </summary>
public sealed partial class Hyperlink
{
	RoutedEventHandler? _gotFocus;
	RoutedEventHandler? _lostFocus;
	WpfD.Hyperlink? _focusPeer;
	FocusState _requestedFocusState;

	public static DependencyProperty ElementSoundModeProperty { get; } = DependencyProperty.Register(
		nameof(ElementSoundMode), typeof(ElementSoundMode), typeof(Hyperlink), new PropertyMetadata(ElementSoundMode.Default));

	public static DependencyProperty FocusStateProperty { get; } = DependencyProperty.Register(
		nameof(FocusState), typeof(FocusState), typeof(Hyperlink), new PropertyMetadata(FocusState.Unfocused));

	public static DependencyProperty IsTabStopProperty { get; } = DependencyProperty.Register(
		nameof(IsTabStop), typeof(bool), typeof(Hyperlink),
		new PropertyMetadata(true));

	public static DependencyProperty TabIndexProperty { get; } = DependencyProperty.Register(
		nameof(TabIndex), typeof(int), typeof(Hyperlink), new PropertyMetadata(int.MaxValue));

	public static DependencyProperty XYFocusDownProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusDown), typeof(DependencyObject), typeof(Hyperlink), new PropertyMetadata(null!));

	public static DependencyProperty XYFocusDownNavigationStrategyProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusDownNavigationStrategy), typeof(XYFocusNavigationStrategy), typeof(Hyperlink),
		new PropertyMetadata(XYFocusNavigationStrategy.Auto));

	public static DependencyProperty XYFocusLeftProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusLeft), typeof(DependencyObject), typeof(Hyperlink), new PropertyMetadata(null!));

	public static DependencyProperty XYFocusLeftNavigationStrategyProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusLeftNavigationStrategy), typeof(XYFocusNavigationStrategy), typeof(Hyperlink),
		new PropertyMetadata(XYFocusNavigationStrategy.Auto));

	public static DependencyProperty XYFocusRightProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusRight), typeof(DependencyObject), typeof(Hyperlink), new PropertyMetadata(null!));

	public static DependencyProperty XYFocusRightNavigationStrategyProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusRightNavigationStrategy), typeof(XYFocusNavigationStrategy), typeof(Hyperlink),
		new PropertyMetadata(XYFocusNavigationStrategy.Auto));

	public static DependencyProperty XYFocusUpProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusUp), typeof(DependencyObject), typeof(Hyperlink), new PropertyMetadata(null!));

	public static DependencyProperty XYFocusUpNavigationStrategyProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusUpNavigationStrategy), typeof(XYFocusNavigationStrategy), typeof(Hyperlink),
		new PropertyMetadata(XYFocusNavigationStrategy.Auto));

	/// <summary>Stored: the layer plays no element sounds.</summary>
	public ElementSoundMode ElementSoundMode
	{
		get => (ElementSoundMode)GetValue(ElementSoundModeProperty);
		set => SetValue(ElementSoundModeProperty, value);
	}

	/// <summary>Unfocused, or how the link got the focus; Keyboard when it arrived by Tab.</summary>
	public FocusState FocusState => (FocusState)GetValue(FocusStateProperty);

	/// <summary>False on every link of a block takes the block out of the Tab order.</summary>
	public bool IsTabStop
	{
		get => (bool)GetValue(IsTabStopProperty);
		set => SetValue(IsTabStopProperty, value);
	}

	/// <summary>Stored: GTK walks the links of a block in document order.</summary>
	public int TabIndex
	{
		get => (int)GetValue(TabIndexProperty);
		set => SetValue(TabIndexProperty, value);
	}

	/// <summary>Stored: the arrow keys do not move the focus between links.</summary>
	public DependencyObject XYFocusDown
	{
		get => (DependencyObject)GetValue(XYFocusDownProperty);
		set => SetValue(XYFocusDownProperty, value);
	}

	public XYFocusNavigationStrategy XYFocusDownNavigationStrategy
	{
		get => (XYFocusNavigationStrategy)GetValue(XYFocusDownNavigationStrategyProperty);
		set => SetValue(XYFocusDownNavigationStrategyProperty, value);
	}

	public DependencyObject XYFocusLeft
	{
		get => (DependencyObject)GetValue(XYFocusLeftProperty);
		set => SetValue(XYFocusLeftProperty, value);
	}

	public XYFocusNavigationStrategy XYFocusLeftNavigationStrategy
	{
		get => (XYFocusNavigationStrategy)GetValue(XYFocusLeftNavigationStrategyProperty);
		set => SetValue(XYFocusLeftNavigationStrategyProperty, value);
	}

	public DependencyObject XYFocusRight
	{
		get => (DependencyObject)GetValue(XYFocusRightProperty);
		set => SetValue(XYFocusRightProperty, value);
	}

	public XYFocusNavigationStrategy XYFocusRightNavigationStrategy
	{
		get => (XYFocusNavigationStrategy)GetValue(XYFocusRightNavigationStrategyProperty);
		set => SetValue(XYFocusRightNavigationStrategyProperty, value);
	}

	public DependencyObject XYFocusUp
	{
		get => (DependencyObject)GetValue(XYFocusUpProperty);
		set => SetValue(XYFocusUpProperty, value);
	}

	public XYFocusNavigationStrategy XYFocusUpNavigationStrategy
	{
		get => (XYFocusNavigationStrategy)GetValue(XYFocusUpNavigationStrategyProperty);
		set => SetValue(XYFocusUpNavigationStrategyProperty, value);
	}

	public event RoutedEventHandler GotFocus
	{
		add => _gotFocus += value;
		remove => _gotFocus -= value;
	}

	public event RoutedEventHandler LostFocus
	{
		add => _lostFocus += value;
		remove => _lostFocus -= value;
	}

	/// <summary>
	/// Moves keyboard focus to the link. False when the link is not shown in a laid-out text block or
	/// <paramref name="value"/> is Unfocused (not a state a caller can ask for).
	/// </summary>
	public bool Focus(FocusState value)
	{
		if (value == FocusState.Unfocused || _focusPeer == null)
			return false;
		_requestedFocusState = value;
		if (_focusPeer.FocusLink(value != FocusState.Pointer))
			return true;
		_requestedFocusState = FocusState.Unfocused;
		return false;
	}

	void HookFocusPeer(WpfD.Hyperlink link)
	{
		// The block rebuilt its inlines: the new peer takes over the focus of the old one without events. The text
		// block clears it again (and the link raises LostFocus) when the link no longer has the focus.
		if (_focusPeer != null && _focusPeer.IsLinkFocused)
			link.SetLinkFocused(true);
		_focusPeer = link;
		link.LinkIsTabStop = IsTabStop;
		link.LinkFocusChanged += focused =>
		{
			// Only the current peer counts; one replaced by a rebuild is ignored.
			if (!ReferenceEquals(link, _focusPeer)) return;
			var args = new RoutedEventArgs { OriginalSource = this };
			if (focused)
			{
				if (FocusState != FocusState.Unfocused) return;
				SetValue(FocusStateProperty,
					_requestedFocusState != FocusState.Unfocused ? _requestedFocusState : FocusState.Keyboard);
				_gotFocus?.Invoke(this, args);
			}
			else
			{
				_requestedFocusState = FocusState.Unfocused;
				SetValue(FocusStateProperty, FocusState.Unfocused);
				_lostFocus?.Invoke(this, args);
			}
		};
	}

	/// <summary>The focus members do not touch the text, so a change of one keeps the inlines (and the focus).</summary>
	internal override bool RebuildsPeer(DependencyProperty dp)
	{
		if (dp == IsTabStopProperty)
		{
			ApplyIsTabStop();
			return false;
		}
		return !IsAccessKeyMember(dp) && dp != FocusStateProperty && dp != TabIndexProperty && dp != ElementSoundModeProperty
			&& dp != XYFocusUpProperty && dp != XYFocusDownProperty && dp != XYFocusLeftProperty
			&& dp != XYFocusRightProperty && dp != XYFocusUpNavigationStrategyProperty
			&& dp != XYFocusDownNavigationStrategyProperty && dp != XYFocusLeftNavigationStrategyProperty
			&& dp != XYFocusRightNavigationStrategyProperty;
	}

	void ApplyIsTabStop()
	{
		if (_focusPeer != null)
			_focusPeer.LinkIsTabStop = IsTabStop;
	}
}
