using System;
using System.Collections.Generic;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Base of the glyph and image descriptions of a rating item.</summary>
public class RatingItemInfo : DependencyObject
{
	public RatingItemInfo()
	{
	}
}

/// <summary>Glyphs (text) that draw the items of a <see cref="RatingControl"/>.</summary>
public class RatingItemFontInfo : RatingItemInfo
{
	public RatingItemFontInfo()
	{
	}

	public static DependencyProperty DisabledGlyphProperty { get; } = DependencyProperty.Register(
		nameof(DisabledGlyph), typeof(string), typeof(RatingItemFontInfo), new PropertyMetadata(string.Empty));

	public static DependencyProperty GlyphProperty { get; } = DependencyProperty.Register(
		nameof(Glyph), typeof(string), typeof(RatingItemFontInfo), new PropertyMetadata(string.Empty));

	public static DependencyProperty PlaceholderGlyphProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderGlyph), typeof(string), typeof(RatingItemFontInfo), new PropertyMetadata(string.Empty));

	public static DependencyProperty PointerOverGlyphProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverGlyph), typeof(string), typeof(RatingItemFontInfo), new PropertyMetadata(string.Empty));

	public static DependencyProperty PointerOverPlaceholderGlyphProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverPlaceholderGlyph), typeof(string), typeof(RatingItemFontInfo),
		new PropertyMetadata(string.Empty));

	public static DependencyProperty UnsetGlyphProperty { get; } = DependencyProperty.Register(
		nameof(UnsetGlyph), typeof(string), typeof(RatingItemFontInfo), new PropertyMetadata(string.Empty));

	public string DisabledGlyph
	{
		get => (string)GetValue(DisabledGlyphProperty);
		set => SetValue(DisabledGlyphProperty, value ?? string.Empty);
	}

	/// <summary>The glyph of a set item.</summary>
	public string Glyph
	{
		get => (string)GetValue(GlyphProperty);
		set => SetValue(GlyphProperty, value ?? string.Empty);
	}

	public string PlaceholderGlyph
	{
		get => (string)GetValue(PlaceholderGlyphProperty);
		set => SetValue(PlaceholderGlyphProperty, value ?? string.Empty);
	}

	public string PointerOverGlyph
	{
		get => (string)GetValue(PointerOverGlyphProperty);
		set => SetValue(PointerOverGlyphProperty, value ?? string.Empty);
	}

	public string PointerOverPlaceholderGlyph
	{
		get => (string)GetValue(PointerOverPlaceholderGlyphProperty);
		set => SetValue(PointerOverPlaceholderGlyphProperty, value ?? string.Empty);
	}

	/// <summary>The glyph of an item that is not set.</summary>
	public string UnsetGlyph
	{
		get => (string)GetValue(UnsetGlyphProperty);
		set => SetValue(UnsetGlyphProperty, value ?? string.Empty);
	}
}

/// <summary>
/// A row of stars: tap one to set <see cref="Value"/> (1 to MaxRating), tap the current value again to clear it
/// (when <see cref="IsClearEnabled"/>). Value -1 means no rating. Items are text glyphs (a star by default, or the
/// <see cref="RatingItemFontInfo"/> in <see cref="ItemInfo"/>), or the images of a <see cref="RatingItemImageInfo"/>. A fractional
/// PlaceholderValue is rounded to whole items.
/// </summary>
public partial class RatingControl : Control
{
	const string FilledStar = "\u2605";
	const string EmptyStar = "\u2606";

	readonly StackPanel _row = new StackPanel { Orientation = Orientation.Horizontal };
	readonly StackPanel _outer = new StackPanel { Orientation = Orientation.Horizontal };
	readonly TextBlock _caption = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
	readonly List<TextBlock> _items = new List<TextBlock>();
	readonly List<Image> _images = new List<Image>();
	RatingItemImageInfo? _hookedInfo;
	TypedEventHandler<RatingControl, object>? _valueChanged;
	int _hover = -1;
	bool _coercing;

	public RatingControl()
	{
		HorizontalAlignment = HorizontalAlignment.Left;
		_caption.Margin = new Thickness(8, 0, 0, 0);
		_caption.Visibility = Visibility.Collapsed;
		_outer.Children.Add(_row);
		_outer.Children.Add(_caption);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _outer);
		Rebuild();
		Loaded += (s, e) => OnRatingLoaded();
		Unloaded += (s, e) => UnhookInfo();
	}

	public static DependencyProperty CaptionProperty { get; } = DependencyProperty.Register(
		nameof(Caption), typeof(string), typeof(RatingControl), new PropertyMetadata(string.Empty));

	public static DependencyProperty InitialSetValueProperty { get; } = DependencyProperty.Register(
		nameof(InitialSetValue), typeof(int), typeof(RatingControl), new PropertyMetadata(1));

	public static DependencyProperty IsClearEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsClearEnabled), typeof(bool), typeof(RatingControl), new PropertyMetadata(true));

	public static DependencyProperty IsReadOnlyProperty { get; } = DependencyProperty.Register(
		nameof(IsReadOnly), typeof(bool), typeof(RatingControl), new PropertyMetadata(false));

	public static DependencyProperty ItemInfoProperty { get; } = DependencyProperty.Register(
		nameof(ItemInfo), typeof(RatingItemInfo), typeof(RatingControl), new PropertyMetadata(null!));

	public static DependencyProperty MaxRatingProperty { get; } = DependencyProperty.Register(
		nameof(MaxRating), typeof(int), typeof(RatingControl), new PropertyMetadata(5));

	public static DependencyProperty PlaceholderValueProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderValue), typeof(double), typeof(RatingControl), new PropertyMetadata(-1.0));

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(double), typeof(RatingControl), new PropertyMetadata(-1.0));

	public string Caption
	{
		get => (string)GetValue(CaptionProperty);
		set => SetValue(CaptionProperty, value ?? string.Empty);
	}

	/// <summary>The value a first keyboard or pointer gesture sets when there is none; default 1.</summary>
	public int InitialSetValue
	{
		get => (int)GetValue(InitialSetValueProperty);
		set => SetValue(InitialSetValueProperty, value);
	}

	public bool IsClearEnabled
	{
		get => (bool)GetValue(IsClearEnabledProperty);
		set => SetValue(IsClearEnabledProperty, value);
	}

	public bool IsReadOnly
	{
		get => (bool)GetValue(IsReadOnlyProperty);
		set => SetValue(IsReadOnlyProperty, value);
	}

	public RatingItemInfo ItemInfo
	{
		get => (RatingItemInfo)GetValue(ItemInfoProperty);
		set => SetValue(ItemInfoProperty, value);
	}

	/// <summary>The number of items, at least 1; default 5.</summary>
	public int MaxRating
	{
		get => (int)GetValue(MaxRatingProperty);
		set => SetValue(MaxRatingProperty, value);
	}

	public double PlaceholderValue
	{
		get => (double)GetValue(PlaceholderValueProperty);
		set => SetValue(PlaceholderValueProperty, value);
	}

	/// <summary>The rating, 1 to MaxRating, or -1 for none (the default). Out-of-range values are clamped.</summary>
	public double Value
	{
		get => (double)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	public event TypedEventHandler<RatingControl, object> ValueChanged
	{
		add => _valueChanged += value;
		remove => _valueChanged -= value;
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _outer };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (_coercing)
			return;
		if (dp == MaxRatingProperty)
		{
			if ((int)value! < 1)
			{
				Coerce(MaxRatingProperty, 1);
				return;
			}
			if (Value > MaxRating)
				Coerce(ValueProperty, (double)MaxRating);
			Rebuild();
		}
		else if (dp == ValueProperty)
		{
			double v = (double)value!;
			double clamped = double.IsNaN(v) || v < 0 ? -1 : v <= 1 ? 1 : Math.Min(v, MaxRating);
			if (clamped != v)
			{
				Coerce(ValueProperty, clamped);
				return;
			}
			Update();
		}
		else if (dp == ItemInfoProperty)
		{
			HookInfo();
			Update();
		}
		else if (dp == PlaceholderValueProperty || dp == IsReadOnlyProperty
			|| dp == IsEnabledProperty)
			Update();
		else if (dp == CaptionProperty)
		{
			_caption.Text = Caption;
			_caption.Visibility = Caption.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		}
	}

	void Coerce(DependencyProperty dp, object value)
	{
		_coercing = true;
		try { SetValue(dp, value); }
		finally { _coercing = false; }
		if (dp == MaxRatingProperty)
		{
			if (Value > MaxRating)
				Coerce(ValueProperty, (double)MaxRating);
			Rebuild();
		}
		else if (dp == ValueProperty)
		{
			Update();
		}
	}

	void Rebuild()
	{
		_row.Children.Clear();
		_items.Clear();
		_images.Clear();
		for (int i = 1; i <= MaxRating; i++)
		{
			int index = i;
			var glyph = new TextBlock { FontSize = 24, Margin = new Thickness(2, 0, 2, 0) };
			var image = new Image { Height = 24, Margin = new Thickness(2, 0, 2, 0), Visibility = Visibility.Collapsed };
			foreach (var part in new FrameworkElement[] { glyph, image })
			{
				part.Tapped += (s, e) => OnItemTapped(index);
				part.PointerEntered += (s, e) => { _hover = index; Update(); };
				part.PointerExited += (s, e) => { _hover = -1; Update(); };
			}
			_items.Add(glyph);
			_images.Add(image);
			var host = new Grid();
			host.Children.Add(glyph);
			host.Children.Add(image);
			_row.Children.Add(host);
		}
		Update();
	}

	void OnItemTapped(int index)
	{
		if (IsReadOnly || !IsEnabled)
			return;
		SetRatingTo(index, true);
	}

	// Port of RatingControl::SetRatingTo: the only place (with the keyboard) that raises ValueChanged.
	void SetRatingTo(double newRating, bool fromPointer)
	{
		double old = Value;
		double v = Math.Clamp(newRating, 0, MaxRating);
		if (!IsClearEnabled && v <= 0)
			v = 1;
		if (v == old && IsClearEnabled && (v != MaxRating || fromPointer))
			v = -1;
		else if (v <= 0)
			v = -1;
		if (v == old)
			return;
		Value = v;
		_valueChanged?.Invoke(this, null!);
	}

	protected override void OnKeyDown(Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (IsReadOnly || !IsEnabled)
			return;
		int step;
		switch (e.Key)
		{
			case global::Windows.System.VirtualKey.Right:
			case global::Windows.System.VirtualKey.Up:
				step = 1;
				break;
			case global::Windows.System.VirtualKey.Left:
			case global::Windows.System.VirtualKey.Down:
				step = -1;
				break;
			default:
				return;
		}
		double current = Value;
		double next = current < 0 ? Math.Clamp(InitialSetValue, 1, MaxRating) : current + step;
		SetRatingTo(next, false);
		e.Handled = true;
	}

	void UpdateGlyphs()
	{
		var info = ItemInfo as RatingItemFontInfo;
		string set = Pick(info?.Glyph, FilledStar);
		string unset = Pick(info?.UnsetGlyph, EmptyStar);
		string placeholder = Pick(info?.PlaceholderGlyph, set);
		string over = Pick(info?.PointerOverGlyph, set);
		string disabled = Pick(info?.DisabledGlyph, set);
		double value = Value;
		int placeholderCount = (int)Math.Round(PlaceholderValue, MidpointRounding.AwayFromZero);
		var accent = FluentBrush.Get(this, "AccentFillColorDefaultBrush");
		var primary = FluentBrush.Get(this, "TextFillColorPrimaryBrush");
		var dim = FluentBrush.Get(this, "TextFillColorSecondaryBrush");
		for (int i = 0; i < _items.Count; i++)
		{
			int index = i + 1;
			var item = _items[i];
			bool hovering = _hover > 0 && !IsReadOnly && IsEnabled;
			if (hovering)
			{
				bool on = index <= _hover;
				item.Text = on ? over : unset;
				item.Foreground = on ? accent : primary;
			}
			else if (value >= 0)
			{
				bool on = index <= (int)value;
				item.Text = on ? (IsEnabled ? set : disabled) : unset;
				item.Foreground = on ? accent : primary;
			}
			else if (placeholderCount > 0 && index <= placeholderCount)
			{
				item.Text = placeholder;
				item.Foreground = dim;
			}
			else
			{
				item.Text = unset;
				item.Foreground = primary;
			}
		}
	}

	static string Pick(string? configured, string fallback) =>
		string.IsNullOrEmpty(configured) ? fallback : configured!;

	/// <summary>The glyph drawn for each item, for tests.</summary>
	internal IReadOnlyList<TextBlock> Items => _items;

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Update();
}
