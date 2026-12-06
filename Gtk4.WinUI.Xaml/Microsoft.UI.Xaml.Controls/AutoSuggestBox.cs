using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A text box with a suggestion list. The app fills the items (ItemsSource or Items) in its TextChanged handler for
/// UserInput changes; the list opens below the box while there are items and the user is editing, and closes on a
/// choice, Enter, Escape or when the box loses focus. Up and Down move through the suggestions (changing the text when
/// UpdateTextOnSelect is set), Enter and a tap on a suggestion submit the query. The list is not scrolled to the
/// highlighted suggestion; AutoMaximizeSuggestionArea, LightDismissOverlayMode and TextBoxStyle are stored only.
/// </summary>
public sealed class AutoSuggestBox : ItemsControl
{
	readonly Grid _root = new Grid();
	readonly ContentPresenter _header = new ContentPresenter { Visibility = Visibility.Collapsed };
	readonly ContentPresenter _description = new ContentPresenter { Visibility = Visibility.Collapsed };
	readonly Grid _input = new Grid();
	readonly TextBox _box = new TextBox();
	readonly Border _queryButton = new Border
	{
		Width = 32, Visibility = Visibility.Collapsed, Background = FluentBrush.Transparent,
	};
	readonly Popup _popup = new Popup { DesiredPlacement = PopupPlacementMode.Bottom };
	readonly Border _card = new Border
	{
		BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(0, 4, 0, 4),
	};
	readonly ScrollViewer _suggestScroll = new ScrollViewer();
	int _version;
	bool _writingBox;
	bool _userEditing;
	bool _listPressed;
	int _highlight = -1;
	string _typedText = string.Empty;
	AutoSuggestionBoxTextChangeReason _reasonForBox = AutoSuggestionBoxTextChangeReason.ProgrammaticChange;
	TypedEventHandler<AutoSuggestBox, AutoSuggestBoxQuerySubmittedEventArgs>? _querySubmitted;
	TypedEventHandler<AutoSuggestBox, AutoSuggestBoxSuggestionChosenEventArgs>? _suggestionChosen;
	TypedEventHandler<AutoSuggestBox, AutoSuggestBoxTextChangedEventArgs>? _textChanged;

	public AutoSuggestBox()
	{
		_input.ColumnDefinitions.Add(new ColumnDefinition());
		_input.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_queryButton, 1);
		_input.Children.Add(_box);
		_input.Children.Add(_queryButton);
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		Grid.SetRow(_input, 1);
		Grid.SetRow(_description, 2);
		_root.Children.Add(_header);
		_root.Children.Add(_input);
		_root.Children.Add(_description);
		_root.Children.Add(_popup);
		_suggestScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
		_suggestScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		_card.Child = _suggestScroll;
		_popup.Child = _card;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		_suggestScroll.Content = Presenter;
		_box.TextChanged += OnBoxTextChanged;
		_box.KeyDown += OnBoxKeyDown;
		_box.LostFocus += (s, e) =>
		{
			if (_listPressed)
				return;
			_userEditing = false;
			IsSuggestionListOpen = false;
		};
		_queryButton.Tapped += (s, e) =>
		{
			e.Handled = true;
			SubmitQuery(null);
		};
		_card.PointerPressed += (s, e) => _listPressed = true;
		_card.PointerReleased += (s, e) => _listPressed = false;
		Loaded += (s, e) => ApplyPopup();
		HorizontalAlignment = HorizontalAlignment.Stretch;
		UpdateLook();
	}

	public static DependencyProperty AutoMaximizeSuggestionAreaProperty { get; } = DependencyProperty.Register(
		nameof(AutoMaximizeSuggestionArea), typeof(bool), typeof(AutoSuggestBox), new PropertyMetadata(true));

	public static DependencyProperty DescriptionProperty { get; } = DependencyProperty.Register(
		nameof(Description), typeof(object), typeof(AutoSuggestBox), new PropertyMetadata(null!));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(AutoSuggestBox), new PropertyMetadata(null!));

	public static DependencyProperty IsSuggestionListOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsSuggestionListOpen), typeof(bool), typeof(AutoSuggestBox), new PropertyMetadata(false));

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(AutoSuggestBox),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	public static DependencyProperty MaxSuggestionListHeightProperty { get; } = DependencyProperty.Register(
		nameof(MaxSuggestionListHeight), typeof(double), typeof(AutoSuggestBox),
		new PropertyMetadata(double.PositiveInfinity));

	public static DependencyProperty PlaceholderTextProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderText), typeof(string), typeof(AutoSuggestBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty QueryIconProperty { get; } = DependencyProperty.Register(
		nameof(QueryIcon), typeof(IconElement), typeof(AutoSuggestBox), new PropertyMetadata(null!));

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(AutoSuggestBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty TextBoxStyleProperty { get; } = DependencyProperty.Register(
		nameof(TextBoxStyle), typeof(Style), typeof(AutoSuggestBox), new PropertyMetadata(null!));

	public static DependencyProperty TextMemberPathProperty { get; } = DependencyProperty.Register(
		nameof(TextMemberPath), typeof(string), typeof(AutoSuggestBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty UpdateTextOnSelectProperty { get; } = DependencyProperty.Register(
		nameof(UpdateTextOnSelect), typeof(bool), typeof(AutoSuggestBox), new PropertyMetadata(true));

	/// <summary>Stored only.</summary>
	public bool AutoMaximizeSuggestionArea
	{
		get => (bool)GetValue(AutoMaximizeSuggestionAreaProperty);
		set => SetValue(AutoMaximizeSuggestionAreaProperty, value);
	}

	public object Description
	{
		get => GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public bool IsSuggestionListOpen
	{
		get => (bool)GetValue(IsSuggestionListOpenProperty);
		set => SetValue(IsSuggestionListOpenProperty, value);
	}

	/// <summary>Stored only.</summary>
	public LightDismissOverlayMode LightDismissOverlayMode
	{
		get => (LightDismissOverlayMode)GetValue(LightDismissOverlayModeProperty);
		set => SetValue(LightDismissOverlayModeProperty, value);
	}

	public double MaxSuggestionListHeight
	{
		get => (double)GetValue(MaxSuggestionListHeightProperty);
		set => SetValue(MaxSuggestionListHeightProperty, value);
	}

	public string PlaceholderText
	{
		get => (string)GetValue(PlaceholderTextProperty);
		set => SetValue(PlaceholderTextProperty, value);
	}

	public IconElement QueryIcon
	{
		get => (IconElement)GetValue(QueryIconProperty);
		set => SetValue(QueryIconProperty, value);
	}

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	/// <summary>Stored only.</summary>
	public Style TextBoxStyle
	{
		get => (Style)GetValue(TextBoxStyleProperty);
		set => SetValue(TextBoxStyleProperty, value);
	}

	/// <summary>The property of a suggestion that is its text (else its ToString).</summary>
	public string TextMemberPath
	{
		get => (string)GetValue(TextMemberPathProperty);
		set => SetValue(TextMemberPathProperty, value);
	}

	public bool UpdateTextOnSelect
	{
		get => (bool)GetValue(UpdateTextOnSelectProperty);
		set => SetValue(UpdateTextOnSelectProperty, value);
	}

	public event TypedEventHandler<AutoSuggestBox, AutoSuggestBoxQuerySubmittedEventArgs> QuerySubmitted
	{
		add => _querySubmitted += value;
		remove => _querySubmitted -= value;
	}

	public event TypedEventHandler<AutoSuggestBox, AutoSuggestBoxSuggestionChosenEventArgs> SuggestionChosen
	{
		add => _suggestionChosen += value;
		remove => _suggestionChosen -= value;
	}

	public event TypedEventHandler<AutoSuggestBox, AutoSuggestBoxTextChangedEventArgs> TextChanged
	{
		add => _textChanged += value;
		remove => _textChanged -= value;
	}

	internal int TextVersion => _version;

	/// <summary>The text box the user types in (tests type through it).</summary>
	internal TextBox InnerTextBox => _box;

	internal Popup SuggestionPopup => _popup;

	internal UIElement QueryButton => _queryButton;

	internal int HighlightedIndex => _highlight;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => UpdateLook();

	protected override DependencyObject GetContainerForItemOverride() => new ListViewItem();

	protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
	{
		base.PrepareContainerForItemOverride(element, item);
		if (element is ContentControl control && !ReferenceEquals(element, item) && ItemTemplate == null
			&& ItemTemplateSelector == null && !string.IsNullOrEmpty(TextMemberPath))
			control.Content = TextOf(item);
	}

	protected override void OnItemsChanged(object e)
	{
		base.OnItemsChanged(e);
		_highlight = -1;
		UpdateListOpen();
	}

	internal override void OnContainerAdded(DependencyObject container, object item, int index)
	{
		base.OnContainerAdded(container, item, index);
		((UIElement)container).Tapped += OnSuggestionTapped;
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TextProperty)
			OnTextPropertyChanged((string?)value ?? string.Empty);
		else if (dp == HeaderProperty)
		{
			_header.Content = value!;
			_header.Visibility = value != null ? Visibility.Visible : Visibility.Collapsed;
		}
		else if (dp == DescriptionProperty)
		{
			_description.Content = value!;
			_description.Visibility = value != null ? Visibility.Visible : Visibility.Collapsed;
		}
		else if (dp == PlaceholderTextProperty)
			_box.PlaceholderText = (string)value!;
		else if (dp == QueryIconProperty)
		{
			_queryButton.Child = (IconElement)value!;
			_queryButton.Visibility = value != null ? Visibility.Visible : Visibility.Collapsed;
		}
		else if (dp == IsSuggestionListOpenProperty)
			ApplyPopup();
		else if (dp == MaxSuggestionListHeightProperty)
			ApplyListHeight();
	}

	// Text -----------------------------------------------------------------------------------------------------

	void OnTextPropertyChanged(string text)
	{
		_version++;
		if (_box.Text != text)
		{
			_writingBox = true;
			try
			{
				_box.Text = text;
			}
			finally
			{
				_writingBox = false;
			}
		}
		if (_internalChange)
			return;
		RaiseTextChanged(_reasonForBox);
	}

	bool _internalChange;

	void OnBoxTextChanged(object sender, TextChangedEventArgs e)
	{
		if (_writingBox)
			return;
		// The user typed: the property follows the box and the app hears about a UserInput change.
		_internalChange = true;
		try
		{
			Text = _box.Text;
		}
		finally
		{
			_internalChange = false;
		}
		_typedText = Text;
		_userEditing = true;
		_highlight = -1;
		RaiseTextChanged(AutoSuggestionBoxTextChangeReason.UserInput);
		UpdateListOpen();
	}

	void RaiseTextChanged(AutoSuggestionBoxTextChangeReason reason) =>
		_textChanged?.Invoke(this, new AutoSuggestBoxTextChangedEventArgs
		{
			Reason = reason, Owner = this, Version = _version,
		});

	string TextOf(object item)
	{
		string path = TextMemberPath;
		if (!string.IsNullOrEmpty(path))
		{
			var property = item.GetType().GetProperty(path, BindingFlags.Public | BindingFlags.Instance);
			if (property != null)
				return property.GetValue(item)?.ToString() ?? string.Empty;
		}
		return item.ToString() ?? string.Empty;
	}

	void SetTextFromSuggestion(object item)
	{
		_reasonForBox = AutoSuggestionBoxTextChangeReason.SuggestionChosen;
		try
		{
			Text = TextOf(item);
		}
		finally
		{
			_reasonForBox = AutoSuggestionBoxTextChangeReason.ProgrammaticChange;
		}
	}

	// Suggestions ------------------------------------------------------------------------------------------------

	void UpdateListOpen()
	{
		if (Items.Count == 0)
			IsSuggestionListOpen = false;
		else if (_userEditing)
			IsSuggestionListOpen = true;
	}

	void ApplyPopup()
	{
		bool open = IsSuggestionListOpen && Items.Count > 0;
		if (!open)
		{
			_popup.IsOpen = false;
			_highlight = -1;
			UpdateHighlight();
			return;
		}
		if (XamlRoot == null || _popup.IsOpen)
			return;
		_popup.PlacementTarget = this;
		_card.MinWidth = ActualWidth;
		ApplyListHeight();
		_popup.IsOpen = true;
	}

	void ApplyListHeight()
	{
		double max = MaxSuggestionListHeight;
		_suggestScroll.MaxHeight = double.IsInfinity(max) || double.IsNaN(max) ? 360 : max;
	}

	void OnSuggestionTapped(object sender, TappedRoutedEventArgs e)
	{
		_listPressed = false;
		if (!IsEnabled)
			return;
		int index = IndexFromContainer((DependencyObject)sender);
		if (index < 0)
			return;
		e.Handled = true;
		Choose(Items[index]);
	}

	/// <summary>The user chose a suggestion: SuggestionChosen, the text, then QuerySubmitted and the list closes.</summary>
	internal void Choose(object item)
	{
		RaiseSuggestionChosen(item);
		if (UpdateTextOnSelect)
			SetTextFromSuggestion(item);
		SubmitQuery(item);
	}

	void RaiseSuggestionChosen(object item) =>
		_suggestionChosen?.Invoke(this, new AutoSuggestBoxSuggestionChosenEventArgs { SelectedItem = item });

	/// <summary>Submits the typed text as the query (the automation Invoke): QuerySubmitted, then the list closes.</summary>
	internal void SubmitTypedQuery() => SubmitQuery(null);

	void SubmitQuery(object? chosen)
	{
		_querySubmitted?.Invoke(this, new AutoSuggestBoxQuerySubmittedEventArgs
		{
			ChosenSuggestion = chosen!, QueryText = Text,
		});
		_userEditing = false;
		IsSuggestionListOpen = false;
	}

	void OnBoxKeyDown(object sender, KeyRoutedEventArgs e)
	{
		switch (e.Key)
		{
			case VirtualKey.Down:
			case VirtualKey.Up:
				if (!IsSuggestionListOpen || Items.Count == 0)
					return;
				int step = e.Key == VirtualKey.Down ? 1 : -1;
				// -1 stands for the typed text, one step before the first suggestion.
				int next = _highlight + step;
				if (next >= Items.Count)
					next = -1;
				else if (next < -1)
					next = Items.Count - 1;
				Highlight(next);
				e.Handled = true;
				break;
			case VirtualKey.Enter:
				SubmitQuery(_highlight >= 0 && _highlight < Items.Count ? Items[_highlight] : null);
				e.Handled = true;
				break;
			case VirtualKey.Escape:
				if (IsSuggestionListOpen)
				{
					if (_highlight >= 0 && UpdateTextOnSelect)
					{
						_reasonForBox = AutoSuggestionBoxTextChangeReason.ProgrammaticChange;
						Text = _typedText;
					}
					_userEditing = false;
					IsSuggestionListOpen = false;
					e.Handled = true;
				}
				break;
		}
	}

	void Highlight(int index)
	{
		_highlight = index;
		UpdateHighlight();
		if (index >= 0)
		{
			var item = Items[index];
			RaiseSuggestionChosen(item);
			if (UpdateTextOnSelect)
				SetTextFromSuggestion(item);
		}
		else if (UpdateTextOnSelect)
		{
			_reasonForBox = AutoSuggestionBoxTextChangeReason.ProgrammaticChange;
			Text = _typedText;
		}
	}

	void UpdateHighlight()
	{
		for (int i = 0; i < Containers.Count; i++)
			if (Containers[i] is SelectorItem container)
				container.SetSelectedFromOwner(i == _highlight);
	}

	void UpdateLook()
	{
		_card.Background = FluentBrush.Get(this, "SolidBackgroundFillColorSecondaryBrush");
		_card.BorderBrush = FluentBrush.Get(this, "SurfaceStrokeColorFlyoutBrush");
	}
}
