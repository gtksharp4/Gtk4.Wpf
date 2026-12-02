using System;
using System.Globalization;

namespace System.Windows.Controls;

/// <summary>
/// A date-picker control: a text entry showing the selected date next to a
/// calendar-popover button.
/// <para>
/// GTK4 backing, WPF's Aero2 template: a horizontal <see cref="Gtk.Box"/> with the 1 px gradient border and 2 px of
/// transparent padding, holding a white text-box <see cref="Gtk.Box"/> (an <see cref="Gtk.Entry"/> with its text
/// aligned to the top, sized by an invisible label that measures the text or the watermark as WPF's auto-sized text
/// box does) and a 20 px <see cref="Gtk.MenuButton"/> with a 3 px margin on each side, whose popover holds a
/// <see cref="Gtk.Calendar"/> and whose face is the template's calendar drawing (<see cref="DatePickerButtonArt"/>).
/// The text uses the short or long date pattern of the WPF culture rule.
/// </para>
/// Two-way: <see cref="SelectedDate"/> ↔ GTK calendar selection;
/// <see cref="Text"/> reflects the formatted date string.
/// </summary>
public class DatePicker : Control
{
	// SR.DatePickerTextBox_DefaultWatermarkText.
	const string Watermark = "Select a date";

	const string FilledClass = "wpf-datepicker-filled";

	const string ChromeClass = "wpf-datepicker";

	// WPF's Aero2 DatePicker: 1 px of border (painted by <see cref="DatePickerBox"/>) around 2 px of transparent
	// padding, a white 20 px text box whose text sits at the top with a 1 px inset in the style's #333333 Foreground
	// (an explicit Foreground wins: priority 580 is below the per-element provider, 600), the watermark in the same
	// grey, and a 20 px calendar button without chrome.
	static readonly Lazy<Gtk.CssProvider> _chrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			"box.wpf-datepicker { background: none; border: 1px solid transparent; border-radius: 0; padding: 2px; " +
			"color: #333; } " +
			"box.wpf-datepicker-text { background: none; border: none; padding: 0; } " +
			"entry.wpf-datepicker { border: none; border-radius: 0; background: none; box-shadow: none; " +
			"outline: none; min-height: 0; min-width: 0; padding: 1px 1px 3px 1px; color: inherit; } " +
			"entry.wpf-datepicker-filled { padding: 0 1px 4px 2px; } " +
			"placeholder.wpf-datepicker { color: #333; opacity: 1; } " +
			"label.wpf-datepicker { padding: 0 1px; min-height: 20px; opacity: 0; } " +
			"button.wpf-datepicker { border: none; border-radius: 0; background: none; " +
			"box-shadow: none; min-width: 20px; min-height: 20px; padding: 0; margin: 0 3px; }");
		return provider;
	});

	const uint ChromePriority = 580;

	// A GTK 4 style provider reaches only the widget it is added to, so every part carries it.
	static void ApplyChrome(Gtk.Widget widget)
	{
		widget.StyleContext.AddProvider(_chrome.Value, ChromePriority);
		widget.AddCssClass(ChromeClass);
	}

	// WPF's DateTimeHelper.GetCulture: the current culture, unless Language is set on the picker or an ancestor.
	CultureInfo GetCulture()
	{
		for (DependencyObject? current = this; current != null;
			current = (current as UIElement)?.LogicalParent ?? current.InheritanceParent)
		{
			if (!ReferenceEquals(current.ReadLocalValue(LanguageProperty), DependencyProperty.UnsetValue))
			{
				try { return Language.GetSpecificCulture(); }
				catch (InvalidOperationException) { break; }
			}
		}
		return CultureInfo.CurrentCulture;
	}

	string FormatDate(DateTime date) =>
		date.ToString(SelectedDateFormat == DatePickerFormat.Long ? "D" : "d", GetCulture());

	bool TryParseDate(string text, out DateTime date) =>
		DateTime.TryParse(text, GetCulture(), DateTimeStyles.None, out date);

	// ── SelectedDateFormat DP ────────────────────────────────────────────────

	/// <summary>Identifies the <see cref="SelectedDateFormat"/> property (default <see cref="DatePickerFormat.Short"/>).</summary>
	public static readonly DependencyProperty SelectedDateFormatProperty =
		DependencyProperty.Register(
			nameof(SelectedDateFormat),
			typeof(DatePickerFormat),
			typeof(DatePicker),
			new FrameworkPropertyMetadata(DatePickerFormat.Short, (d, e) => ((DatePicker)d).Reformat()));

	/// <summary>Gets or sets the date pattern used to show <see cref="SelectedDate"/>.</summary>
	public DatePickerFormat SelectedDateFormat
	{
		get => (DatePickerFormat)GetValue(SelectedDateFormatProperty)!;
		set => SetValue(SelectedDateFormatProperty, value);
	}

	void Reformat() => ApplySelectedDate(SelectedDate);

	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == LanguageProperty) Reformat();
	}

	// ── SelectedDate DP ──────────────────────────────────────────────────────

	/// <summary>The selected date, or <c>null</c> when none is selected.</summary>
	public static readonly DependencyProperty SelectedDateProperty =
		DependencyProperty.Register(
			nameof(SelectedDate),
			typeof(DateTime?),
			typeof(DatePicker),
			new FrameworkPropertyMetadata(null,
				FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedDateChanged));

	static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var dp = (DatePicker)d;
		dp.ApplySelectedDate((DateTime?)e.NewValue);
		// Every change (set in code, typed, or picked in the calendar) raises the event once, as in WPF.
		dp.RaiseEvent(new SelectionChangedEventArgs(
			SelectedDateChangedEvent, ItemList(e.OldValue), ItemList(e.NewValue)) { Source = dp });
	}

	static System.Collections.IList ItemList(object? date) =>
		date == null ? Array.Empty<object>() : new object[] { date };

	/// <summary>Gets or sets the selected date.</summary>
	public DateTime? SelectedDate
	{
		get => (DateTime?)GetValue(SelectedDateProperty);
		set => SetValue(SelectedDateProperty, value);
	}

	// ── Text DP ──────────────────────────────────────────────────────────────

	/// <summary>Text representation of the selected date, in the short or long pattern of the culture.</summary>
	public static readonly DependencyProperty TextProperty =
		DependencyProperty.Register(
			nameof(Text),
			typeof(string),
			typeof(DatePicker),
			new PropertyMetadata(string.Empty));

	/// <summary>Gets the formatted date text.</summary>
	public string Text
	{
		get => (string?)GetValue(TextProperty) ?? string.Empty;
		set => SetValue(TextProperty, value);
	}

	// ── SelectedDateChanged event ─────────────────────────────────────────────

	/// <summary>Identifies the <see cref="SelectedDateChanged"/> routed event (direct).</summary>
	public static readonly RoutedEvent SelectedDateChangedEvent = EventManager.RegisterRoutedEvent(
		nameof(SelectedDateChanged), RoutingStrategy.Direct, typeof(EventHandler<SelectionChangedEventArgs>),
		typeof(DatePicker));

	/// <summary>Raised when <see cref="SelectedDate"/> changes: the added and removed items are the new and old date.</summary>
	public event EventHandler<SelectionChangedEventArgs> SelectedDateChanged
	{
		add => AddHandler(SelectedDateChangedEvent, value);
		remove => RemoveHandler(SelectedDateChangedEvent, value);
	}

	// ── GTK backing ──────────────────────────────────────────────────────────

	DatePickerBox? _box;
	Gtk.Entry? _entry;
	Gtk.Label? _sizer;
	Gtk.Label? _watermarkSizer;
	Gtk.Calendar? _cal;
	bool _updating;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_box = new DatePickerBox(RightDeficit, () => !string.IsNullOrEmpty(_entry?.Text));
		ApplyChrome(_box);

		_entry = new RasterEntry();
		ApplyChrome(_entry);
		_entry.PlaceholderText = Watermark;
		for (var part = _entry.FirstChild?.FirstChild; part != null; part = part.NextSibling) ApplyChrome(part);
		_entry.Hexpand = true;
		_entry.Changed += OnEntryChanged;

		// The overlay is as wide as its invisible label, which holds the text (or the watermark) as the
		// auto-sized WPF text box measures it; the entry fills it.
		// WPF always measures the watermark, so the column is as wide as the longer of watermark and text.
		_watermarkSizer = new Gtk.Label(Watermark) { Xalign = 0f, CanTarget = false };
		ApplyChrome(_watermarkSizer);
		_sizer = new Gtk.Label(string.Empty) { Xalign = 0f, CanTarget = false };
		ApplyChrome(_sizer);
		var sizers = new Gtk.Grid { Hexpand = true };
		sizers.Attach(_watermarkSizer, 0, 0, 1, 1);
		sizers.Attach(_sizer, 0, 0, 1, 1);
		var overlay = new Gtk.Overlay { Hexpand = true, Child = sizers };
		overlay.AddOverlay(_entry);

		var textBox = new Gtk.Box(Gtk.Orientation.Horizontal, 0) { Hexpand = true };
		textBox.StyleContext.AddProvider(_chrome.Value, ChromePriority);
		textBox.AddCssClass("wpf-datepicker-text");
		textBox.Append(overlay);

		_cal = new Gtk.Calendar();
		_cal.DaySelected += OnCalDaySelected;

		var popover = new Gtk.Popover();
		popover.Child = _cal;

		// The 20 px column is empty: the box paints the 19x18 calendar drawing (see DatePickerBox), at WPF's fractional x.
		var btn = new Gtk.MenuButton
		{
			Popover = popover, Child = new Gtk.Box(Gtk.Orientation.Horizontal, 0), Valign = Gtk.Align.Start,
		};
		ApplyChrome(btn);
		if (btn.FirstChild != null) ApplyChrome(btn.FirstChild);

		_box.Append(textBox);
		_box.Append(btn);

		ApplySelectedDate(SelectedDate);
		return _box;
	}

	// WPF does not round the text width: the picker is the watermark's (or text's) fractional width plus the chrome. GTK
	// allocates the ceiling, so the box draws its right edge that far (< 1 px) in; 0 when the picker is wider than
	// its natural size (an explicit or stretched width is whole pixels).
	internal double RightDeficit()
	{
		if (_box == null || _sizer == null || _watermarkSizer == null || !double.IsNaN(Width)) return 0;
		var widest = _watermarkSizer;
		var widestSize = FractionalTextWidth.Size(_watermarkSizer);
		if (FractionalTextWidth.Size(_sizer) is { } own && (widestSize == null || own.Width > widestSize.Value.Width))
		{
			widest = _sizer;
			widestSize = own;
		}
		if (widestSize == null) return 0;
		widest.Layout.GetPixelSize(out int ceiled, out _);
		_box.Measure(Gtk.Orientation.Horizontal, -1, out _, out int natural, out _, out _);
		if (_box.AllocatedBoxWidth > natural) return 0;
		return ceiled - widestSize.Value.Width;
	}

	void UpdateSizer()
	{
		if (_sizer == null) return;
		var text = _entry?.Text;
		_sizer.Text = text ?? string.Empty;
		// WPF sets typed text 1 px right of and above the watermark.
		if (string.IsNullOrEmpty(text)) _entry!.RemoveCssClass(FilledClass);
		else _entry!.AddCssClass(FilledClass);
	}

	void ApplySelectedDate(DateTime? date)
	{
		if (_updating) return;
		_updating = true;
		try
		{
			var text = date.HasValue ? FormatDate(date.Value) : string.Empty;
			SetValue(TextProperty, text);
			if (_entry != null) _entry.Text = text;
			UpdateSizer();
			if (_cal != null && date.HasValue)
				_cal.SelectDay(GLib.DateTime.NewUtc(
					date.Value.Year, date.Value.Month, date.Value.Day, 0, 0, 0.0));
		}
		finally { _updating = false; }
	}

	void OnCalDaySelected(object? sender, EventArgs e)
	{
		if (_updating) return;
		_updating = true;
		try
		{
			var newDate = new DateTime(_cal!.Year, _cal.Month + 1, _cal.Day);
			var text = FormatDate(newDate);
			SetValue(SelectedDateProperty, (object?)newDate);
			SetValue(TextProperty, text);
			if (_entry != null) _entry.Text = text;
			UpdateSizer();
		}
		finally { _updating = false; }
	}

	void OnEntryChanged(object? sender, EventArgs e)
	{
		if (_updating) return;
		var text = _entry?.Text ?? string.Empty;
		UpdateSizer();
		if (TryParseDate(text, out var dt))
		{
			_updating = true;
			try
			{
				SetValue(SelectedDateProperty, (object?)dt);
				SetValue(TextProperty, text);
				if (_cal != null)
					_cal.SelectDay(GLib.DateTime.NewUtc(dt.Year, dt.Month, dt.Day, 0, 0, 0.0));
			}
			finally { _updating = false; }
		}
	}
}
