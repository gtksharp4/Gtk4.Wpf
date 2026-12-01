using System;
using System.Globalization;

namespace System.Windows.Controls;

/// <summary>
/// A date-picker control: a text entry showing the selected date next to a
/// calendar-popover button.
/// <para>
/// GTK4 backing: one bordered horizontal <see cref="Gtk.Box"/> (WPF's Aero2 gradient border) containing a
/// <see cref="Gtk.Entry"/> (editable text, sized by an invisible label that measures the text or the watermark
/// as WPF's auto-sized text box does) and a chrome-less <see cref="Gtk.MenuButton"/> whose popover holds a
/// <see cref="Gtk.Calendar"/>. The text uses the short or long date pattern of the WPF culture rule.
/// </para>
/// Two-way: <see cref="SelectedDate"/> ↔ GTK calendar selection;
/// <see cref="Text"/> reflects the formatted date string.
/// </summary>
public class DatePicker : Control
{
	// SR.DatePickerTextBox_DefaultWatermarkText.
	const string Watermark = "Select a date";

	const string ChromeClass = "wpf-datepicker";

	// WPF's Aero2 DatePicker: a 1 px border fading from #617585 (top) to #A2ADB8, a white text box with a 4 px
	// text inset (1 px border + 3 px), the watermark in dark grey and the calendar button without chrome inside
	// the border. Priority 580 is below the per-element provider (600), so an explicit brush wins. Gap: the
	// calendar button shows the theme's symbolic calendar icon, not WPF's blue-header bitmap.
	static readonly Lazy<Gtk.CssProvider> _chrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			"box.wpf-datepicker { background-color: #fff; border: 1px solid #617585; border-radius: 0; " +
			"border-image: linear-gradient(to bottom, #617585, #A2ADB8) 1; } " +
			"entry.wpf-datepicker { border: none; border-radius: 0; background: none; box-shadow: none; " +
			"outline: none; min-height: 0; min-width: 0; padding: 4px 3px 0 3px; } " +
			"placeholder.wpf-datepicker { color: #333; opacity: 1; } " +
			"label.wpf-datepicker { padding: 0 3px; min-height: 24px; opacity: 0; } " +
			"button.wpf-datepicker { border: none; border-radius: 0; background: none; " +
			"box-shadow: none; min-width: 19px; min-height: 0; padding: 0; margin: 0; }");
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

	Gtk.Box? _box;
	Gtk.Entry? _entry;
	Gtk.Label? _sizer;
	Gtk.Calendar? _cal;
	bool _updating;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_box = new Gtk.Box(Gtk.Orientation.Horizontal, 0);
		ApplyChrome(_box);

		_entry = new Gtk.Entry();
		ApplyChrome(_entry);
		_entry.PlaceholderText = Watermark;
		for (var part = _entry.FirstChild?.FirstChild; part != null; part = part.NextSibling) ApplyChrome(part);
		_entry.Hexpand = true;
		_entry.Changed += OnEntryChanged;

		// The overlay is as wide as its invisible label, which holds the text (or the watermark) as the
		// auto-sized WPF text box measures it; the entry fills it.
		_sizer = new Gtk.Label(Watermark) { Xalign = 0f, CanTarget = false };
		ApplyChrome(_sizer);
		var overlay = new Gtk.Overlay { Hexpand = true, Child = _sizer };
		overlay.AddOverlay(_entry);

		_cal = new Gtk.Calendar();
		_cal.DaySelected += OnCalDaySelected;

		var popover = new Gtk.Popover();
		popover.Child = _cal;

		var btn = new Gtk.MenuButton();
		btn.Popover = popover;
		btn.IconName = "x-office-calendar-symbolic";
		ApplyChrome(btn);
		if (btn.FirstChild != null) ApplyChrome(btn.FirstChild);

		_box.Append(overlay);
		_box.Append(btn);

		ApplySelectedDate(SelectedDate);
		return _box;
	}

	void UpdateSizer()
	{
		if (_sizer == null) return;
		var text = _entry?.Text;
		_sizer.Text = string.IsNullOrEmpty(text) ? Watermark : text!;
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
