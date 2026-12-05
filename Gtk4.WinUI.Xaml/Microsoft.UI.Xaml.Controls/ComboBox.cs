using System;
using System.Reflection;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A drop-down list. The selection box and the editable text sit in the Fluent template; the list is a
/// <see cref="Popup"/> in the template that shows the items below the box (WinUI places the selected item over the box;
/// that carousel placement is not reproduced). Keyboard: Up/Down/Home/End select while closed; F4, Alt+Up/Down, Space
/// and Enter open; while open the arrows move the highlight, Enter or Space commits it and Escape closes.
/// </summary>
public partial class ComboBox : Selector
{
	readonly ComboBoxTemplateSettings _settings = new ComboBoxTemplateSettings();
	EventHandler<object>? _opened;
	EventHandler<object>? _closed;
	TypedEventHandler<ComboBox, ComboBoxTextSubmittedEventArgs>? _textSubmitted;
	Popup? _popup;
	ContentPresenter? _selectionPresenter;
	TextBox? _editor;
	FrameworkElement? _dropDownGlyph;
	int _highlight = -1;
	bool _syncingText;
	string? _submittedText;
	string _search = string.Empty;
	DateTime _searchTime;

	public ComboBox()
	{
		// The list lives in the template's popup, not in the peer.
		ContentHost.Set(this, (WpfC.ContentControl)Peer, null);
		SelectionChanged += (s, e) => OnSelectionChangedCore();
		Loaded += (s, e) => SyncPopup();
		RefreshStyle();
	}

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(ComboBox), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(ComboBox), new PropertyMetadata(null!));

	public static DependencyProperty DescriptionProperty { get; } = DependencyProperty.Register(
		nameof(Description), typeof(object), typeof(ComboBox), new PropertyMetadata(null!));

	public static DependencyProperty PlaceholderTextProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderText), typeof(string), typeof(ComboBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty PlaceholderForegroundProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderForeground), typeof(Brush), typeof(ComboBox), new PropertyMetadata(null!));

	public static DependencyProperty IsDropDownOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsDropDownOpen), typeof(bool), typeof(ComboBox), new PropertyMetadata(false, OnIsDropDownOpenChanged));

	public static DependencyProperty IsEditableProperty { get; } = DependencyProperty.Register(
		nameof(IsEditable), typeof(bool), typeof(ComboBox), new PropertyMetadata(false, OnIsEditableChanged));

	public static DependencyProperty IsTextSearchEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextSearchEnabled), typeof(bool), typeof(ComboBox), new PropertyMetadata(true));

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(ComboBox),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	public static DependencyProperty MaxDropDownHeightProperty { get; } = DependencyProperty.Register(
		nameof(MaxDropDownHeight), typeof(double), typeof(ComboBox), new PropertyMetadata(504.0));

	public static DependencyProperty SelectionChangedTriggerProperty { get; } = DependencyProperty.Register(
		nameof(SelectionChangedTrigger), typeof(ComboBoxSelectionChangedTrigger), typeof(ComboBox),
		new PropertyMetadata(ComboBoxSelectionChangedTrigger.Committed));

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(ComboBox), new PropertyMetadata(string.Empty, OnTextChanged));

	public static DependencyProperty TextBoxStyleProperty { get; } = DependencyProperty.Register(
		nameof(TextBoxStyle), typeof(Style), typeof(ComboBox), new PropertyMetadata(null!));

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

	public object Description
	{
		get => GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	/// <summary>The hint shown while nothing is selected.</summary>
	public string PlaceholderText
	{
		get => (string)GetValue(PlaceholderTextProperty);
		set => SetValue(PlaceholderTextProperty, value ?? string.Empty);
	}

	public Brush PlaceholderForeground
	{
		get => (Brush)GetValue(PlaceholderForegroundProperty);
		set => SetValue(PlaceholderForegroundProperty, value);
	}

	public bool IsDropDownOpen
	{
		get => (bool)GetValue(IsDropDownOpenProperty);
		set => SetValue(IsDropDownOpenProperty, value);
	}

	public bool IsEditable
	{
		get => (bool)GetValue(IsEditableProperty);
		set => SetValue(IsEditableProperty, value);
	}

	public bool IsTextSearchEnabled
	{
		get => (bool)GetValue(IsTextSearchEnabledProperty);
		set => SetValue(IsTextSearchEnabledProperty, value);
	}

	public LightDismissOverlayMode LightDismissOverlayMode
	{
		get => (LightDismissOverlayMode)GetValue(LightDismissOverlayModeProperty);
		set => SetValue(LightDismissOverlayModeProperty, value);
	}

	public double MaxDropDownHeight
	{
		get => (double)GetValue(MaxDropDownHeightProperty);
		set => SetValue(MaxDropDownHeightProperty, value);
	}

	public ComboBoxSelectionChangedTrigger SelectionChangedTrigger
	{
		get => (ComboBoxSelectionChangedTrigger)GetValue(SelectionChangedTriggerProperty);
		set => SetValue(SelectionChangedTriggerProperty, value);
	}

	/// <summary>The text of an editable box; for a fixed box the text of the selected item.</summary>
	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value ?? string.Empty);
	}

	public Style TextBoxStyle
	{
		get => (Style)GetValue(TextBoxStyleProperty);
		set => SetValue(TextBoxStyleProperty, value);
	}

	public ComboBoxTemplateSettings TemplateSettings => _settings;

	/// <summary>Whether the selection box is drawn highlighted: focused, not editable, drop-down closed.</summary>
	public bool IsSelectionBoxHighlighted => FocusState != FocusState.Unfocused && !IsEditable && !IsDropDownOpen;

	/// <summary>What the selection box shows: the selected item's content, display path value or the item.</summary>
	public object SelectionBoxItem => SelectionBox(out _)!;

	public DataTemplate SelectionBoxItemTemplate
	{
		get
		{
			SelectionBox(out var template);
			return template!;
		}
	}

	public event EventHandler<object> DropDownOpened
	{
		add => _opened += value;
		remove => _opened -= value;
	}

	public event EventHandler<object> DropDownClosed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	/// <summary>Raised when the user submits the text of an editable box (Enter).</summary>
	public event TypedEventHandler<ComboBox, ComboBoxTextSubmittedEventArgs> TextSubmitted
	{
		add => _textSubmitted += value;
		remove => _textSubmitted -= value;
	}

	protected virtual void OnDropDownOpened(object e) => _opened?.Invoke(this, e);

	protected virtual void OnDropDownClosed(object e) => _closed?.Invoke(this, e);

	/// <summary>The index the keyboard is on while the drop-down is open; -1 otherwise.</summary>
	internal int HighlightIndex => _highlight;

	internal Popup? PopupPart => _popup;

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren =>
		TemplateChildren ?? Array.Empty<DependencyObject>();

	protected override bool IsItemItsOwnContainerOverride(object item) => item is ComboBoxItem;

	protected override DependencyObject GetContainerForItemOverride() => new ComboBoxItem();

	internal override void OnContainerAdded(DependencyObject container, object item, int index)
	{
		base.OnContainerAdded(container, item, index);
		((UIElement)container).Tapped += OnItemTapped;
	}

	protected override void ClearContainerForItemOverride(DependencyObject element, object item)
	{
		((UIElement)element).Tapped -= OnItemTapped;
		base.ClearContainerForItemOverride(element, item);
	}

	void OnItemTapped(object sender, TappedRoutedEventArgs e)
	{
		int index = IndexFromContainer((DependencyObject)sender);
		if (index < 0)
			return;
		e.Handled = true;
		Commit(index);
	}

	protected override void OnApplyTemplate()
	{
		base.OnApplyTemplate();
		_popup = GetTemplateChild("Popup") as Popup;
		_selectionPresenter = GetTemplateChild("ContentPresenter") as ContentPresenter;
		_editor = GetTemplateChild("EditableText") as TextBox;
		_dropDownGlyph = GetTemplateChild("DropDownGlyph") as FrameworkElement;
		if (_popup != null)
		{
			_popup.Opened += (s, e) => OnDropDownOpened(e);
			_popup.Closed += OnPopupClosed;
		}
		if (_editor != null)
		{
			_editor.KeyDown += OnEditorKeyDown;
			_editor.LostFocus += (s, e) => CommitText();
		}
		UpdateSelectionBox();
		UpdateEditableParts();
		SyncPopup();
	}

	void OnPopupClosed(object? sender, object e)
	{
		if (IsDropDownOpen)
			SetValue(IsDropDownOpenProperty, false);
		SetHighlight(-1);
		OnDropDownClosed(e);
		RefreshVisualState(true);
	}

	static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var box = (ComboBox)d;
		if ((bool)e.NewValue)
			box.SetHighlight(Math.Max(box.SelectedIndex, box.Items.Count > 0 ? 0 : -1));
		box.SyncPopup();
		box.RefreshVisualState(true);
	}

	static void OnIsEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ComboBox)d).UpdateEditableParts();

	static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var box = (ComboBox)d;
		if (!box._syncingText)
			box._submittedText = null;
	}

	// Commit of the typed text (Enter, or leaving the editor): text that matches an item selects it and raises nothing;
	// other text is submitted once to TextSubmitted and leaves the selection as it is.
	void CommitText()
	{
		if (!IsEditable)
			return;
		string text = Text;
		int match = IndexOfText(text);
		if (match >= 0)
		{
			_submittedText = null;
			if (match != SelectedIndex)
				SelectedIndex = match;
			return;
		}
		if (text == _submittedText)
			return;
		_submittedText = text;
		_textSubmitted?.Invoke(this, new ComboBoxTextSubmittedEventArgs(text));
	}

	int IndexOfText(string text)
	{
		for (int i = 0; i < Items.Count; i++)
			if (string.Equals(TextOf(Items[i]), text, StringComparison.CurrentCultureIgnoreCase))
				return i;
		return -1;
	}

	void SyncPopup()
	{
		var popup = _popup;
		if (popup == null || popup.IsOpen == IsDropDownOpen)
			return;
		if (!IsDropDownOpen)
		{
			popup.IsOpen = false;
			return;
		}
		if (popup.XamlRoot == null)
			return;
		popup.PlacementTarget = this;
		_settings.DropDownContentMinWidth = ActualWidth;
		_settings.DropDownOpenedHeight = Math.Min(MaxDropDownHeight, Items.Count * 40.0);
		if (GetTemplateChild("ScrollViewer") is FrameworkElement scroll)
		{
			scroll.MinWidth = ActualWidth;
			scroll.MaxHeight = MaxDropDownHeight;
		}
		popup.IsOpen = true;
	}

	void UpdateEditableParts()
	{
		if (_editor != null)
			_editor.Visibility = IsEditable ? Visibility.Visible : Visibility.Collapsed;
		if (_selectionPresenter != null)
			_selectionPresenter.Visibility = IsEditable ? Visibility.Collapsed : Visibility.Visible;
		if (GetTemplateChild("DropDownOverlay") is FrameworkElement overlay)
			overlay.Visibility = IsEditable ? Visibility.Visible : Visibility.Collapsed;
	}

	void OnSelectionChangedCore()
	{
		UpdateSelectionBox();
		_syncingText = true;
		try { Text = SelectedIndex >= 0 ? TextOf(SelectedItem) : (IsEditable ? Text : string.Empty); }
		finally { _syncingText = false; }
		if (IsDropDownOpen && SelectedIndex >= 0)
			SetHighlight(SelectedIndex);
	}

	object? SelectionBox(out DataTemplate? template)
	{
		template = null;
		object item = SelectedItem;
		if (item == null)
			return null;
		if (item is ComboBoxItem container)
		{
			template = container.ContentTemplate;
			return container.Content is UIElement ? null : container.Content;
		}
		string path = DisplayMemberPath;
		if (!string.IsNullOrEmpty(path))
			return item.GetType().GetProperty(path, BindingFlags.Public | BindingFlags.Instance)?.GetValue(item);
		template = ItemTemplate;
		return item;
	}

	void UpdateSelectionBox()
	{
		var presenter = _selectionPresenter;
		if (presenter == null)
			return;
		var content = SelectionBox(out var template);
		if (SelectedItem == null)
		{
			presenter.ContentTemplate = null!;
			presenter.Content = PlaceholderPart!;
			return;
		}
		presenter.ContentTemplate = template!;
		presenter.Content = content!;
	}

	/// <summary>The placeholder text block of the applied template, shown while nothing is selected.</summary>
	internal TextBlock? PlaceholderPart { get; set; }

	/// <summary>The text of an item: a string, the display path value or the item's own text.</summary>
	internal string TextOf(object item)
	{
		if (item == null)
			return string.Empty;
		if (item is ComboBoxItem container)
			return container.Content?.ToString() ?? string.Empty;
		string path = DisplayMemberPath;
		if (!string.IsNullOrEmpty(path))
			return item.GetType().GetProperty(path, BindingFlags.Public | BindingFlags.Instance)?.GetValue(item)?.ToString()
				?? string.Empty;
		return item.ToString() ?? string.Empty;
	}

	void SetHighlight(int index)
	{
		if (_highlight == index)
			return;
		if (ContainerFromIndex(_highlight) is SelectorItem old)
			old.Highlighted = false;
		_highlight = index;
		if (ContainerFromIndex(index) is SelectorItem now)
			now.Highlighted = true;
	}

	/// <summary>Selects <paramref name="index"/> and closes the drop-down.</summary>
	internal void Commit(int index)
	{
		if (index >= 0 && index < Items.Count)
			SelectedIndex = index;
		IsDropDownOpen = false;
	}

	internal override void UpdateVisualState(bool useTransitions)
	{
		if (VisualStateRoot == null)
			return;
		string common = !IsEnabled ? "Disabled" : PressedCore && PointerOverCore ? "Pressed"
			: PointerOverCore ? "PointerOver" : "Normal";
		VisualStateManager.GoToState(this, common, useTransitions);
		bool focused = IsEnabled && FocusState != FocusState.Unfocused;
		string focus = !focused ? "Unfocused" : IsDropDownOpen ? "FocusedDropDown"
			: FocusState == FocusState.Pointer ? (PressedCore ? "FocusedPressed" : "PointerFocused")
			: PressedCore ? "FocusedPressed" : "Focused";
		VisualStateManager.GoToState(this, focus, useTransitions);
		VisualStateManager.GoToState(this, IsDropDownOpen ? "Opened" : "Closed", useTransitions);
	}

}
