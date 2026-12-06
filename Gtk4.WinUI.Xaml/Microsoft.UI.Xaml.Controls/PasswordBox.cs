using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class PasswordBox : Control
{
	RoutedEventHandler? _passwordChanged;
	TypedEventHandler<PasswordBox, PasswordBoxPasswordChangingEventArgs>? _passwordChanging;
	bool _pushing;

	public PasswordBox()
	{
		HorizontalContentAlignment = HorizontalAlignment.Left;
		((WpfC.PasswordBox)Peer).PasswordChanged += (s, e) => OnPeerPasswordChanged();
		HookClipboard();
		ApplyFluentLook(ThemeResources.LookupTheme);
	}

	public static DependencyProperty PasswordProperty { get; } = DependencyProperty.Register(
		nameof(Password), typeof(string), typeof(PasswordBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty PasswordCharProperty { get; } = DependencyProperty.Register(
		nameof(PasswordChar), typeof(string), typeof(PasswordBox), new PropertyMetadata("\u25CF"));

	public static DependencyProperty PasswordRevealModeProperty { get; } = DependencyProperty.Register(
		nameof(PasswordRevealMode), typeof(PasswordRevealMode), typeof(PasswordBox),
		new PropertyMetadata(PasswordRevealMode.Peek));

	public static DependencyProperty IsPasswordRevealButtonEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsPasswordRevealButtonEnabled), typeof(bool), typeof(PasswordBox), new PropertyMetadata(true));

	public static DependencyProperty MaxLengthProperty { get; } = DependencyProperty.Register(
		nameof(MaxLength), typeof(int), typeof(PasswordBox), new PropertyMetadata(0));

	public static DependencyProperty PlaceholderTextProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderText), typeof(string), typeof(PasswordBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(PasswordBox), new PropertyMetadata(null!));

	public string Password
	{
		get => (string)GetValue(PasswordProperty);
		set => SetValue(PasswordProperty, value ?? string.Empty);
	}

	/// <summary>Stored: the GTK password entry masks with its own character.</summary>
	public string PasswordChar
	{
		get => (string)GetValue(PasswordCharProperty);
		set => SetValue(PasswordCharProperty, value);
	}

	/// <summary>Peek shows the reveal button, Hidden does not; Visible (plain text) is unsupported by GTK.</summary>
	public PasswordRevealMode PasswordRevealMode
	{
		get => (PasswordRevealMode)GetValue(PasswordRevealModeProperty);
		set => SetValue(PasswordRevealModeProperty, value);
	}

	public bool IsPasswordRevealButtonEnabled
	{
		get => (bool)GetValue(IsPasswordRevealButtonEnabledProperty);
		set => SetValue(IsPasswordRevealButtonEnabledProperty, value);
	}

	public int MaxLength
	{
		get => (int)GetValue(MaxLengthProperty);
		set => SetValue(MaxLengthProperty, value);
	}

	/// <summary>Stored: the GTK password entry has no placeholder.</summary>
	public string PlaceholderText
	{
		get => (string)GetValue(PlaceholderTextProperty);
		set => SetValue(PlaceholderTextProperty, value ?? string.Empty);
	}

	/// <summary>Stored; the header is drawn by the control template.</summary>
	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public event RoutedEventHandler PasswordChanged
	{
		add => _passwordChanged += value;
		remove => _passwordChanged -= value;
	}

	public event TypedEventHandler<PasswordBox, PasswordBoxPasswordChangingEventArgs> PasswordChanging
	{
		add => _passwordChanging += value;
		remove => _passwordChanging -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new RevealPasswordBox();

	void OnPeerPasswordChanged()
	{
		if (_pushing)
			return;
		string password = ((WpfC.PasswordBox)Peer).Password ?? string.Empty;
		if (password == Password)
			return;
		SetValue(PasswordProperty, password);
		RaiseChanged(true);
	}

	void RaiseChanged(bool contentChanging)
	{
		_passwordChanging?.Invoke(this, new PasswordBoxPasswordChangingEventArgs(contentChanging));
		_passwordChanged?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (RevealPasswordBox)Peer;
		if (dp == PasswordProperty)
		{
			if (peer.Password != (string?)value)
			{
				_pushing = true;
				try { peer.Password = (string?)value ?? string.Empty; }
				finally { _pushing = false; }
				RaiseChanged(false);
			}
		}
		else if (dp == MaxLengthProperty) peer.MaxLength = (int)value!;
		else if (dp == PasswordRevealModeProperty || dp == IsPasswordRevealButtonEnabledProperty)
			peer.ShowPeek = IsPasswordRevealButtonEnabled && PasswordRevealMode == PasswordRevealMode.Peek;
	}

	internal override void ApplyFluentLook(ElementTheme theme)
	{
		if (IsEnabled)
			ApplyLook(
				theme, "TextFillColorPrimaryBrush", "ControlFillColorDefaultBrush",
				"ControlStrongStrokeColorDefaultBrush");
		else
			ApplyLook(
				theme, "TextFillColorDisabledBrush", "ControlFillColorDisabledBrush",
				"ControlStrokeColorDefaultBrush");
	}
}
