using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A month, year and decade calendar with date selection. Gregorian only: CalendarIdentifier is stored, and the
/// culture supplies month and day names and the default first day of the week. Day cells are
/// <see cref="CalendarViewDayItem"/>s; year and decade cells are plain labels. Keyboard navigation and the scrolling
/// animation are not provided; the item styling properties are in CalendarView.Styling.cs and CalendarView.State.cs.
/// </summary>
public partial class CalendarView : Control
{
	internal static object DefaultMax() => CalendarDates.At(new DateTime(DateTime.Today.Year + 100, 12, 31));

	internal static object DefaultMin() => CalendarDates.At(new DateTime(DateTime.Today.Year - 100, 1, 1));

	readonly StackPanel _root = new StackPanel();
	readonly Grid _header = new Grid();
	readonly Button _title = new Button { HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Button _previous = new Button { Content = "\u25B2", Width = 36, Height = 32 };
	readonly Button _next = new Button { Content = "\u25BC", Width = 36, Height = 32 };
	readonly Grid _grid = new Grid();
	readonly SelectedDatesList _selected;
	readonly List<CalendarViewDayItem> _days = new List<CalendarViewDayItem>();
	readonly List<(Border Frame, TextBlock Label, DateTime Date)> _cells =
		new List<(Border, TextBlock, DateTime)>();
	readonly List<CellMeta> _cellMeta = new List<CellMeta>();
	TypedEventHandler<CalendarView, CalendarViewDayItemChangingEventArgs>? _dayItemChanging;
	TypedEventHandler<CalendarView, CalendarViewSelectedDatesChangedEventArgs>? _selectedDatesChanged;
	DateTime _display = DateTime.Today;
	bool _building;

	public CalendarView()
	{
		_selected = new SelectedDatesList(this);
		HorizontalAlignment = HorizontalAlignment.Left;
		_header.ColumnDefinitions.Add(new ColumnDefinition());
		_header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_previous, 1);
		Grid.SetColumn(_next, 2);
		_header.Children.Add(_title);
		_header.Children.Add(_previous);
		_header.Children.Add(_next);
		_root.Children.Add(_header);
		_root.Children.Add(_grid);
		_title.Click += (s, e) => ZoomOut();
		_previous.Click += (s, e) => Navigate(-1);
		_next.Click += (s, e) => Navigate(1);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		SetValue(SelectedDatesProperty, _selected);
		Rebuild();
	}

	public static DependencyProperty CalendarIdentifierProperty { get; } = DependencyProperty.Register(
		nameof(CalendarIdentifier), typeof(string), typeof(CalendarView), new PropertyMetadata("GregorianCalendar"));

	public static DependencyProperty DayOfWeekFormatProperty { get; } = DependencyProperty.Register(
		nameof(DayOfWeekFormat), typeof(string), typeof(CalendarView),
		new PropertyMetadata("{dayofweek.abbreviated(2)}"));

	public static DependencyProperty DisplayModeProperty { get; } = DependencyProperty.Register(
		nameof(DisplayMode), typeof(CalendarViewDisplayMode), typeof(CalendarView),
		new PropertyMetadata(CalendarViewDisplayMode.Month));

	public static DependencyProperty FirstDayOfWeekProperty { get; } = DependencyProperty.Register(
		nameof(FirstDayOfWeek), typeof(global::Windows.Globalization.DayOfWeek), typeof(CalendarView),
		PropertyMetadata.Create(() => (object)(global::Windows.Globalization.DayOfWeek)CalendarDates.CultureFirstDay));

	public static DependencyProperty IsGroupLabelVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsGroupLabelVisible), typeof(bool), typeof(CalendarView), new PropertyMetadata(false));

	public static DependencyProperty IsOutOfScopeEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsOutOfScopeEnabled), typeof(bool), typeof(CalendarView), new PropertyMetadata(true));

	public static DependencyProperty IsTodayHighlightedProperty { get; } = DependencyProperty.Register(
		nameof(IsTodayHighlighted), typeof(bool), typeof(CalendarView), new PropertyMetadata(true));

	public static DependencyProperty MaxDateProperty { get; } = DependencyProperty.Register(
		nameof(MaxDate), typeof(DateTimeOffset), typeof(CalendarView),
		PropertyMetadata.Create(DefaultMax));

	public static DependencyProperty MinDateProperty { get; } = DependencyProperty.Register(
		nameof(MinDate), typeof(DateTimeOffset), typeof(CalendarView),
		PropertyMetadata.Create(DefaultMin));

	public static DependencyProperty NumberOfWeeksInViewProperty { get; } = DependencyProperty.Register(
		nameof(NumberOfWeeksInView), typeof(int), typeof(CalendarView), new PropertyMetadata(6));

	public static DependencyProperty SelectionModeProperty { get; } = DependencyProperty.Register(
		nameof(SelectionMode), typeof(CalendarViewSelectionMode), typeof(CalendarView),
		new PropertyMetadata(CalendarViewSelectionMode.Single));

	public static DependencyProperty CalendarItemBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(CalendarItemBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public static DependencyProperty CalendarItemForegroundProperty { get; } = DependencyProperty.Register(
		nameof(CalendarItemForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public static DependencyProperty OutOfScopeForegroundProperty { get; } = DependencyProperty.Register(
		nameof(OutOfScopeForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public static DependencyProperty BlackoutForegroundProperty { get; } = DependencyProperty.Register(
		nameof(BlackoutForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public static DependencyProperty SelectedBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public static DependencyProperty TodayBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(TodayBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public static DependencyProperty TodayForegroundProperty { get; } = DependencyProperty.Register(
		nameof(TodayForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	/// <summary>Stored: only the Gregorian calendar is drawn.</summary>
	public string CalendarIdentifier
	{
		get => (string)GetValue(CalendarIdentifierProperty);
		set => SetValue(CalendarIdentifierProperty, value);
	}

	/// <summary>Stored: the weekday headings are the culture's shortest day names.</summary>
	public string DayOfWeekFormat
	{
		get => (string)GetValue(DayOfWeekFormatProperty);
		set => SetValue(DayOfWeekFormatProperty, value);
	}

	public CalendarViewDisplayMode DisplayMode
	{
		get => (CalendarViewDisplayMode)GetValue(DisplayModeProperty);
		set => SetValue(DisplayModeProperty, value);
	}

	/// <summary>The weekday of the first column; the culture's first day until set.</summary>
	public global::Windows.Globalization.DayOfWeek FirstDayOfWeek
	{
		get => (global::Windows.Globalization.DayOfWeek)GetValue(FirstDayOfWeekProperty);
		set => SetValue(FirstDayOfWeekProperty, value);
	}

	/// <summary>Shows the month name on the first day of a month, the year on January and the decade on the first year of a decade.</summary>
	public bool IsGroupLabelVisible
	{
		get => (bool)GetValue(IsGroupLabelVisibleProperty);
		set => SetValue(IsGroupLabelVisibleProperty, value);
	}

	/// <summary>Whether days of the neighbouring months are dimmed (they stay selectable).</summary>
	public bool IsOutOfScopeEnabled
	{
		get => (bool)GetValue(IsOutOfScopeEnabledProperty);
		set => SetValue(IsOutOfScopeEnabledProperty, value);
	}

	public bool IsTodayHighlighted
	{
		get => (bool)GetValue(IsTodayHighlightedProperty);
		set => SetValue(IsTodayHighlightedProperty, value);
	}

	/// <summary>The last selectable date; a day after it is shown disabled. Default: 31 Dec of this year + 100.</summary>
	public DateTimeOffset MaxDate
	{
		get => (DateTimeOffset)GetValue(MaxDateProperty);
		set => SetValue(MaxDateProperty, value);
	}

	/// <summary>The first selectable date. Default: 1 Jan of this year - 100.</summary>
	public DateTimeOffset MinDate
	{
		get => (DateTimeOffset)GetValue(MinDateProperty);
		set => SetValue(MinDateProperty, value);
	}

	/// <summary>The week rows of the month view, 2 to 8; default 6.</summary>
	public int NumberOfWeeksInView
	{
		get => (int)GetValue(NumberOfWeeksInViewProperty);
		set
		{
			if (value < 2 || value > 8)
				throw new ArgumentException("NumberOfWeeksInView must be from 2 to 8.", nameof(value));
			SetValue(NumberOfWeeksInViewProperty, value);
		}
	}

	public CalendarViewSelectionMode SelectionMode
	{
		get => (CalendarViewSelectionMode)GetValue(SelectionModeProperty);
		set => SetValue(SelectionModeProperty, value);
	}

	/// <summary>
	/// The selected dates. Adding, removing or clearing raises <see cref="SelectedDatesChanged"/>. The list follows
	/// SelectionMode: Add throws in None mode, in Single mode when a date is selected, and for a blackout day. Dates
	/// outside MinDate..MaxDate are kept; duplicates are dropped.
	/// </summary>
	public IList<DateTimeOffset> SelectedDates => _selected;

	public Brush CalendarItemBackground
	{
		get => (Brush)GetValue(CalendarItemBackgroundProperty);
		set => SetValue(CalendarItemBackgroundProperty, value);
	}

	public Brush CalendarItemForeground
	{
		get => (Brush)GetValue(CalendarItemForegroundProperty);
		set => SetValue(CalendarItemForegroundProperty, value);
	}

	public Brush OutOfScopeForeground
	{
		get => (Brush)GetValue(OutOfScopeForegroundProperty);
		set => SetValue(OutOfScopeForegroundProperty, value);
	}

	public Brush BlackoutForeground
	{
		get => (Brush)GetValue(BlackoutForegroundProperty);
		set => SetValue(BlackoutForegroundProperty, value);
	}

	public Brush SelectedBorderBrush
	{
		get => (Brush)GetValue(SelectedBorderBrushProperty);
		set => SetValue(SelectedBorderBrushProperty, value);
	}

	public Brush TodayBackground
	{
		get => (Brush)GetValue(TodayBackgroundProperty);
		set => SetValue(TodayBackgroundProperty, value);
	}

	public Brush TodayForeground
	{
		get => (Brush)GetValue(TodayForegroundProperty);
		set => SetValue(TodayForegroundProperty, value);
	}

	public event TypedEventHandler<CalendarView, CalendarViewDayItemChangingEventArgs> CalendarViewDayItemChanging
	{
		add => _dayItemChanging += value;
		remove => _dayItemChanging -= value;
	}

	public event TypedEventHandler<CalendarView, CalendarViewSelectedDatesChangedEventArgs> SelectedDatesChanged
	{
		add => _selectedDatesChanged += value;
		remove => _selectedDatesChanged -= value;
	}

	/// <summary>Shows the month (or year, or decade, by DisplayMode) that contains <paramref name="date"/>.</summary>
	public void SetDisplayDate(DateTimeOffset date)
	{
		_display = CalendarDates.Clamp(date.Date, Min, Max);
		Rebuild();
	}

	/// <summary>Stored: year and decade views are always four columns of three rows.</summary>
	public void SetYearDecadeDisplayDimensions(int columns, int rows)
	{
		if (columns < 1 || rows < 1)
			throw new ArgumentOutOfRangeException(columns < 1 ? nameof(columns) : nameof(rows));
	}

	/// <summary>Replaces the selection without the checks of <see cref="SelectedDates"/> (for the date picker).</summary>
	internal void ForceSelection(DateTimeOffset? date) =>
		_selected.Force(date.HasValue ? new[] { date.Value } : Array.Empty<DateTimeOffset>());

	internal DateTime Min => MinDate.Date;

	internal DateTime Max => MaxDate.Date;

	internal DateTime Displayed => _display;

	internal Button HeaderButton => _title;

	internal Button PreviousButton => _previous;

	internal Button NextButton => _next;

	/// <summary>The day cells of the month view, in grid order (tests).</summary>
	internal IReadOnlyList<CalendarViewDayItem> DayItems => _days;

	/// <summary>The year or decade cells (tests): the element to tap and the date it stands for.</summary>
	internal IReadOnlyList<(Border Frame, TextBlock Label, DateTime Date)> Cells => _cells;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Rebuild();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (_building)
			return;
		if (dp == NumberOfWeeksInViewProperty)
		{
			int weeks = (int)value!;
			int clamped = Math.Max(2, Math.Min(8, weeks));
			if (clamped != weeks)
			{
				SetValue(NumberOfWeeksInViewProperty, clamped);
				return;
			}
			Rebuild();
		}
		else if (dp == SelectionModeProperty)
			_selected.Reconcile();
		else if (dp == MinDateProperty || dp == MaxDateProperty)
		{
			_display = CalendarDates.Clamp(_display, Min, Max);
			_selected.Reconcile();
		}
		else if (dp == DisplayModeProperty || dp == FirstDayOfWeekProperty || dp == IsOutOfScopeEnabledProperty
				|| dp == IsTodayHighlightedProperty)
			Rebuild();
		else if (IsStylingProperty(dp))
			RefreshStyling();
	}

	internal void RaiseSelectedDatesChanged(IReadOnlyList<DateTimeOffset> added, IReadOnlyList<DateTimeOffset> removed)
	{
		RefreshStates();
		_selectedDatesChanged?.Invoke(this, new CalendarViewSelectedDatesChangedEventArgs(added, removed));
	}

	/// <summary>The dates list; every mutation goes through <see cref="CalendarView"/> so it can enforce the mode.</summary>
	sealed class SelectedDatesList : IList<DateTimeOffset>
	{
		readonly CalendarView _owner;
		List<DateTimeOffset> _items = new List<DateTimeOffset>();

		public SelectedDatesList(CalendarView owner)
		{
			_owner = owner;
		}

		public int Count => _items.Count;

		public bool IsReadOnly => false;

		public DateTimeOffset this[int index]
		{
			get => _items[index];
			set
			{
				var target = new List<DateTimeOffset>(_items);
				target[index] = value;
				Commit(target);
			}
		}

		public void Add(DateTimeOffset item) => Commit(new List<DateTimeOffset>(_items) { item });

		public void Insert(int index, DateTimeOffset item)
		{
			var target = new List<DateTimeOffset>(_items);
			target.Insert(index, item);
			Commit(target);
		}

		public void RemoveAt(int index)
		{
			var target = new List<DateTimeOffset>(_items);
			target.RemoveAt(index);
			Commit(target);
		}

		public bool Remove(DateTimeOffset item)
		{
			int index = IndexOf(item);
			if (index < 0)
				return false;
			RemoveAt(index);
			return true;
		}

		public void Clear() => Commit(new List<DateTimeOffset>());

		public bool Contains(DateTimeOffset item) => IndexOf(item) >= 0;

		public int IndexOf(DateTimeOffset item) => _items.FindIndex(d => d.Date == item.Date);

		public void CopyTo(DateTimeOffset[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

		public IEnumerator<DateTimeOffset> GetEnumerator() => _items.GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		/// <summary>Re-applies the selection mode (None clears, Single keeps the first date).</summary>
		public void Reconcile() => Commit(new List<DateTimeOffset>(_items), false);

		/// <summary>Replaces the selection without the WinUI insert checks (used by the control itself).</summary>
		internal void Force(IEnumerable<DateTimeOffset> dates) => Commit(new List<DateTimeOffset>(dates), false);

		void Commit(List<DateTimeOffset> target, bool validate = true)
		{
			var mode = _owner.SelectionMode;
			var normalised = new List<DateTimeOffset>();
			foreach (var d in target)
				if (!normalised.Any(n => n.Date == d.Date))
					normalised.Add(d);
			var added = normalised.Where(n => !_items.Any(o => o.Date == n.Date)).ToList();
			if (validate && added.Count > 0)
			{
				if (mode == CalendarViewSelectionMode.None)
					throw new InvalidOperationException("SelectedDates cannot get a date while SelectionMode is None.");
				if (mode == CalendarViewSelectionMode.Single && normalised.Count > 1)
					throw new InvalidOperationException("SelectedDates holds one date while SelectionMode is Single.");
				foreach (var d in added)
					if (_owner._days.Any(i => i.IsBlackout && i.Date.Date == d.Date))
						throw new InvalidOperationException("A blackout date cannot be selected.");
			}
			if (mode == CalendarViewSelectionMode.None)
				normalised.Clear();
			else if (mode == CalendarViewSelectionMode.Single && normalised.Count > 1)
				normalised.RemoveRange(1, normalised.Count - 1);
			added = normalised.Where(n => !_items.Any(o => o.Date == n.Date)).ToList();
			var removed = _items.Where(o => !normalised.Any(n => n.Date == o.Date)).ToList();
			_items = normalised;
			if (added.Count == 0 && removed.Count == 0)
				return;
			_owner.RaiseSelectedDatesChanged(added, removed);
		}
	}
}
