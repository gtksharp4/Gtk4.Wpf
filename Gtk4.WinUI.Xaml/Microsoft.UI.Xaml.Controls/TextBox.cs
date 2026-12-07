using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public partial class TextBox : Control
{
	TextChangedEventHandler? _textChanged;
	TypedEventHandler<TextBox, TextBoxTextChangingEventArgs>? _textChanging;
	TypedEventHandler<TextBox, TextBoxBeforeTextChangingEventArgs>? _beforeTextChanging;
	RoutedEventHandler? _selectionChanged;
	bool _pushing;

	public TextBox()
	{
		HorizontalContentAlignment = HorizontalAlignment.Left;
		var peer = (WpfC.TextBox)Peer;
		peer.TextChanged += (s, e) => OnPeerTextChanged();
		peer.SelectionChanged += (s, e) => OnPeerSelectionChanged();
		HookClipboard();
		InitMembers();
		ApplyFluentLook(ThemeResources.LookupTheme);
	}

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(TextBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty PlaceholderTextProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderText), typeof(string), typeof(TextBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty PlaceholderForegroundProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderForeground), typeof(Media.Brush), typeof(TextBox), new PropertyMetadata(null!));

	public static DependencyProperty AcceptsReturnProperty { get; } = DependencyProperty.Register(
		nameof(AcceptsReturn), typeof(bool), typeof(TextBox), new PropertyMetadata(false));

	public static DependencyProperty TextWrappingProperty { get; } = DependencyProperty.Register(
		nameof(TextWrapping), typeof(TextWrapping), typeof(TextBox), new PropertyMetadata(TextWrapping.NoWrap));

	public static DependencyProperty TextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(TextAlignment), typeof(TextAlignment), typeof(TextBox), new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty IsReadOnlyProperty { get; } = DependencyProperty.Register(
		nameof(IsReadOnly), typeof(bool), typeof(TextBox), new PropertyMetadata(false));

	public static DependencyProperty MaxLengthProperty { get; } = DependencyProperty.Register(
		nameof(MaxLength), typeof(int), typeof(TextBox), new PropertyMetadata(0));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(TextBox), new PropertyMetadata(null!));

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value ?? string.Empty);
	}

	/// <summary>The hint shown while the box is empty (a single-line box; the multi-line view has none).</summary>
	public string PlaceholderText
	{
		get => (string)GetValue(PlaceholderTextProperty);
		set => SetValue(PlaceholderTextProperty, value ?? string.Empty);
	}

	/// <summary>Stored; the placeholder takes the theme colour of the widget.</summary>
	public Media.Brush PlaceholderForeground
	{
		get => (Media.Brush)GetValue(PlaceholderForegroundProperty);
		set => SetValue(PlaceholderForegroundProperty, value);
	}

	public bool AcceptsReturn
	{
		get => (bool)GetValue(AcceptsReturnProperty);
		set => SetValue(AcceptsReturnProperty, value);
	}

	public TextWrapping TextWrapping
	{
		get => (TextWrapping)GetValue(TextWrappingProperty);
		set => SetValue(TextWrappingProperty, value);
	}

	public TextAlignment TextAlignment
	{
		get => (TextAlignment)GetValue(TextAlignmentProperty);
		set => SetValue(TextAlignmentProperty, value);
	}

	public bool IsReadOnly
	{
		get => (bool)GetValue(IsReadOnlyProperty);
		set => SetValue(IsReadOnlyProperty, value);
	}

	/// <summary>The most characters the box takes; 0 is no limit.</summary>
	public int MaxLength
	{
		get => (int)GetValue(MaxLengthProperty);
		set => SetValue(MaxLengthProperty, value);
	}

	/// <summary>Stored; the header is drawn by the control template.</summary>
	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public int SelectionStart
	{
		get => ((WpfC.TextBox)Peer).SelectionStart;
		set => ((WpfC.TextBox)Peer).SelectionStart = value;
	}

	public int SelectionLength
	{
		get => ((WpfC.TextBox)Peer).SelectionLength;
		set => ((WpfC.TextBox)Peer).SelectionLength = value;
	}

	public string SelectedText
	{
		get => ((WpfC.TextBox)Peer).SelectedText;
		set => ((WpfC.TextBox)Peer).SelectedText = value ?? string.Empty;
	}

	public void Select(int start, int length) => ((WpfC.TextBox)Peer).Select(start, length);

	public void SelectAll() => ((WpfC.TextBox)Peer).SelectAll();

	/// <summary>Raised after the text changed, by the user or by code.</summary>
	public event TextChangedEventHandler TextChanged
	{
		add => _textChanged += value;
		remove => _textChanged -= value;
	}

	/// <summary>Raised synchronously, before TextChanged, once the text has changed.</summary>
	public event TypedEventHandler<TextBox, TextBoxTextChangingEventArgs> TextChanging
	{
		add => _textChanging += value;
		remove => _textChanging -= value;
	}

	/// <summary>Raised for a change the user makes; setting Cancel puts the previous text back.</summary>
	public event TypedEventHandler<TextBox, TextBoxBeforeTextChangingEventArgs> BeforeTextChanging
	{
		add => _beforeTextChanging += value;
		remove => _beforeTextChanging -= value;
	}

	public event RoutedEventHandler SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new PlaceholderTextBox();

	void OnPeerTextChanged()
	{
		if (_pushing)
			return;
		var peer = (WpfC.TextBox)Peer;
		string text = peer.Text ?? string.Empty;
		if (text == Text)
			return;
		if (_beforeTextChanging != null)
		{
			var before = new TextBoxBeforeTextChangingEventArgs(text);
			_beforeTextChanging(this, before);
			if (before.Cancel)
			{
				Push(peer, Text);
				return;
			}
		}
		text = OnUserTextChange(peer, text);
		_recordingUserChange = true;
		try { SetValue(TextProperty, text); }
		finally { _recordingUserChange = false; }
		UpdateUndoState();
		RaiseChanged(true);
	}

	void RaiseChanged(bool contentChanging)
	{
		_textChanging?.Invoke(this, new TextBoxTextChangingEventArgs(contentChanging));
		_textChanged?.Invoke(this, new TextChangedEventArgs { OriginalSource = this });
	}

	// Writes the text to the peer without it counting as a change typed by the user.
	void Push(WpfC.TextBox peer, string text)
	{
		_pushing = true;
		try { peer.Text = text; }
		finally { _pushing = false; }
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (PlaceholderTextBox)Peer;
		if (dp == TextProperty)
		{
			// The peer already holds the text when the change came from the user.
			OnCodeTextChange();
			if (peer.Text != (string?)value)
			{
				Push(peer, (string?)value ?? string.Empty);
				RaiseChanged(false);
			}
		}
		else if (dp == PlaceholderTextProperty) peer.PlaceholderText = (string?)value ?? string.Empty;
		else if (dp == AcceptsReturnProperty) peer.AcceptsReturn = (bool)value!;
		else if (dp == TextWrappingProperty) peer.TextWrapping = ((TextWrapping)value!).ToWpf();
		else if (dp == TextAlignmentProperty) peer.TextAlignment = ((TextAlignment)value!).ToWpf();
		else if (dp == IsReadOnlyProperty) peer.IsReadOnly = (bool)value!;
		else if (dp == MaxLengthProperty) peer.MaxLength = (int)value!;
		ApplyMembersToPeer(dp, value);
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
