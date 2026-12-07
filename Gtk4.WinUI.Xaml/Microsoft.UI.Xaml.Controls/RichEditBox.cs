using System.Collections.Generic;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public sealed class RichEditBoxTextChangingEventArgs
{
	internal RichEditBoxTextChangingEventArgs(bool isContentChanging)
	{
		IsContentChanging = isContentChanging;
	}

	public bool IsContentChanging { get; }
}

/// <summary>
/// A multi-line text box with a <see cref="Document"/>. The text is edited in an inner
/// <see cref="TextBox"/> and exposed through <see cref="RichEditTextDocument.GetText"/> and SetText. Character and
/// paragraph formats are held per character by the document and drawn as GTK text tags (see ITextCharacterFormat); there
/// are no clipboard format choices, no RTF formatting and no list markers. The formats are drawn when the editor is a
/// multiline text view, which it is unless AcceptsReturn is false and TextWrapping is NoWrap. AcceptsReturn and
/// TextWrapping default to true and Wrap as in the real control. IsSpellCheckEnabled and IsTextPredictionEnabled
/// are stored only.
/// </summary>
public partial class RichEditBox : Control
{
	readonly StackPanel _root = new StackPanel();
	readonly ContentPresenter _header = new ContentPresenter { Visibility = Visibility.Collapsed };
	readonly TextBox _box = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
	readonly RichEditTextDocument _document;
	RoutedEventHandler? _textChanged;
	RoutedEventHandler? _selectionChanged;
	TypedEventHandler<RichEditBox, RichEditBoxTextChangingEventArgs>? _textChanging;

	public RichEditBox()
	{
		_document = new RichEditTextDocument(() => _box.Text, text => _box.SetTextRecorded(text));
		_document.AttachSelection(() => (_box.SelectionStart, _box.SelectionLength), (s, l) => _box.Select(s, l));
		_header.Margin = new Thickness(0, 0, 0, 4);
		_root.Children.Add(_header);
		_root.Children.Add(_box);
		InitializeFormats();
		_box.TextChanged += (s, e) => _textChanged?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
		_box.TextChanging += (s, e) =>
			_textChanging?.Invoke(this, new RichEditBoxTextChangingEventArgs(e.IsContentChanging));
		_box.SelectionChanged += (s, e) => _selectionChanged?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
		HookSelectionChanging();
		HookClipboard();
		InitMembers();
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		HorizontalAlignment = HorizontalAlignment.Stretch;
	}

	public static DependencyProperty AcceptsReturnProperty { get; } = DependencyProperty.Register(
		nameof(AcceptsReturn), typeof(bool), typeof(RichEditBox), new PropertyMetadata(true));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(RichEditBox), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(RichEditBox), new PropertyMetadata(null!));

	public static DependencyProperty IsReadOnlyProperty { get; } = DependencyProperty.Register(
		nameof(IsReadOnly), typeof(bool), typeof(RichEditBox), new PropertyMetadata(false));

	public static DependencyProperty IsSpellCheckEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsSpellCheckEnabled), typeof(bool), typeof(RichEditBox), new PropertyMetadata(true));

	public static DependencyProperty IsTextPredictionEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextPredictionEnabled), typeof(bool), typeof(RichEditBox), new PropertyMetadata(true));

	public static DependencyProperty MaxLengthProperty { get; } = DependencyProperty.Register(
		nameof(MaxLength), typeof(int), typeof(RichEditBox), new PropertyMetadata(0));

	public static DependencyProperty PlaceholderTextProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderText), typeof(string), typeof(RichEditBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty SelectionFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(SelectionFlyout), typeof(Primitives.FlyoutBase), typeof(RichEditBox), new PropertyMetadata(null!));

	public static DependencyProperty TextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(TextAlignment), typeof(TextAlignment), typeof(RichEditBox), new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty TextWrappingProperty { get; } = DependencyProperty.Register(
		nameof(TextWrapping), typeof(TextWrapping), typeof(RichEditBox), new PropertyMetadata(TextWrapping.Wrap));

	public bool AcceptsReturn
	{
		get => (bool)GetValue(AcceptsReturnProperty);
		set => SetValue(AcceptsReturnProperty, value);
	}

	public RichEditTextDocument Document => _document;

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public bool IsReadOnly
	{
		get => (bool)GetValue(IsReadOnlyProperty);
		set => SetValue(IsReadOnlyProperty, value);
	}

	public bool IsSpellCheckEnabled
	{
		get => (bool)GetValue(IsSpellCheckEnabledProperty);
		set => SetValue(IsSpellCheckEnabledProperty, value);
	}

	public bool IsTextPredictionEnabled
	{
		get => (bool)GetValue(IsTextPredictionEnabledProperty);
		set => SetValue(IsTextPredictionEnabledProperty, value);
	}

	/// <summary>The most characters the user can type, or 0 for no limit.</summary>
	public int MaxLength
	{
		get => (int)GetValue(MaxLengthProperty);
		set => SetValue(MaxLengthProperty, value);
	}

	public string PlaceholderText
	{
		get => (string)GetValue(PlaceholderTextProperty);
		set => SetValue(PlaceholderTextProperty, value ?? string.Empty);
	}

	/// <summary>Stored only: no selection flyout is shown.</summary>
	public Primitives.FlyoutBase SelectionFlyout
	{
		get => (Primitives.FlyoutBase)GetValue(SelectionFlyoutProperty);
		set => SetValue(SelectionFlyoutProperty, value);
	}

	public TextAlignment TextAlignment
	{
		get => (TextAlignment)GetValue(TextAlignmentProperty);
		set => SetValue(TextAlignmentProperty, value);
	}

	public RichEditTextDocument TextDocument => _document;

	public TextWrapping TextWrapping
	{
		get => (TextWrapping)GetValue(TextWrappingProperty);
		set => SetValue(TextWrappingProperty, value);
	}

	public event RoutedEventHandler SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	public event RoutedEventHandler TextChanged
	{
		add => _textChanged += value;
		remove => _textChanged -= value;
	}

	public event TypedEventHandler<RichEditBox, RichEditBoxTextChangingEventArgs> TextChanging
	{
		add => _textChanging += value;
		remove => _textChanging -= value;
	}

	/// <summary>The text box that edits the text.</summary>
	internal TextBox Editor => _box;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMembersToEditor(dp, value);
		if (dp == AcceptsReturnProperty) _box.AcceptsReturn = (bool)value!;
		else if (dp == IsReadOnlyProperty) _box.IsReadOnly = (bool)value!;
		else if (dp == MaxLengthProperty) _box.MaxLength = (int)value!;
		else if (dp == PlaceholderTextProperty) _box.PlaceholderText = (string)value!;
		else if (dp == TextAlignmentProperty) _box.TextAlignment = (TextAlignment)value!;
		else if (dp == TextWrappingProperty) _box.TextWrapping = (TextWrapping)value!;
		else if (dp == HeaderTemplateProperty) _header.ContentTemplate = (DataTemplate)value!;
		else if (dp == HeaderProperty)
		{
			_header.Content = value!;
			_header.Visibility = value == null ? Visibility.Collapsed : Visibility.Visible;
		}
	}
}
