using System;
using System.Collections.Generic;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum PipsPagerButtonVisibility
{
	Visible = 0,
	VisibleOnPointerOver = 1,
	Collapsed = 2,
}

public enum PipsPagerWrapMode
{
	None = 0,
	Wrap = 1,
}

public sealed class PipsPagerSelectedIndexChangedEventArgs
{
	internal PipsPagerSelectedIndexChangedEventArgs()
	{
	}
}

/// <summary>The computed look values of a <see cref="PipsPager"/>: one item per pip it can show.</summary>
public sealed class PipsPagerTemplateSettings : DependencyObject
{
	internal PipsPagerTemplateSettings()
	{
	}

	/// <summary>0 to NumberOfPages - 1 (0 to MaxVisiblePips - 1 when the number of pages is unbounded).</summary>
	public IList<int> PipsPagerItems { get; } = new List<int>();
}

/// <summary>
/// A row (or column) of pips, one per page, with the selected page highlighted, and optional previous and next
/// buttons. A pip selects its page; Left/Up and Right/Down step. At most <see cref="MaxVisiblePips"/> pips show, in a
/// window that follows the selection. <see cref="NumberOfPages"/> below 0 means an unbounded pager. The page buttons
/// are disabled at the ends unless <see cref="WrapMode"/> is Wrap. Pips and buttons are Buttons, so the style
/// properties apply; the control is not templated (no ControlTemplate parts).
/// </summary>
public class PipsPager : Control
{
	const double PipSize = 6;

	readonly StackPanel _root = new StackPanel { Orientation = Orientation.Horizontal };
	readonly StackPanel _pips = new StackPanel { Orientation = Orientation.Horizontal };
	readonly Button _previous = new Button { Content = "\u2039", Padding = new Thickness(6, 0, 6, 0) };
	readonly Button _next = new Button { Content = "\u203A", Padding = new Thickness(6, 0, 6, 0) };
	readonly PipsPagerTemplateSettings _settings = new PipsPagerTemplateSettings();
	TypedEventHandler<PipsPager, PipsPagerSelectedIndexChangedEventArgs>? _selectedIndexChanged;
	bool _hover;
	bool _focused;
	int _committed;
	bool _coercing;

	public PipsPager()
	{
		HorizontalAlignment = HorizontalAlignment.Left;
		_previous.Click += (s, e) => Step(-1);
		_next.Click += (s, e) => Step(1);
		_root.Children.Add(_previous);
		_root.Children.Add(_pips);
		_root.Children.Add(_next);
		PointerEntered += (s, e) =>
		{
			_hover = true;
			UpdateButtons();
		};
		PointerExited += (s, e) =>
		{
			_hover = false;
			UpdateButtons();
		};
		_root.GotFocus += (s, e) =>
		{
			_focused = true;
			UpdateButtons();
		};
		_root.LostFocus += (s, e) =>
		{
			_focused = false;
			UpdateButtons();
		};
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		Rebuild();
	}

	public static DependencyProperty MaxVisiblePipsProperty { get; } = DependencyProperty.Register(
		nameof(MaxVisiblePips), typeof(int), typeof(PipsPager), new PropertyMetadata(5));

	public static DependencyProperty NextButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(NextButtonStyle), typeof(Style), typeof(PipsPager), new PropertyMetadata(null!));

	public static DependencyProperty NextButtonVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(NextButtonVisibility), typeof(PipsPagerButtonVisibility), typeof(PipsPager),
		new PropertyMetadata(PipsPagerButtonVisibility.Collapsed));

	public static DependencyProperty NormalPipStyleProperty { get; } = DependencyProperty.Register(
		nameof(NormalPipStyle), typeof(Style), typeof(PipsPager), new PropertyMetadata(null!));

	public static DependencyProperty NumberOfPagesProperty { get; } = DependencyProperty.Register(
		nameof(NumberOfPages), typeof(int), typeof(PipsPager), new PropertyMetadata(-1));

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(PipsPager), new PropertyMetadata(Orientation.Horizontal));

	public static DependencyProperty PreviousButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(PreviousButtonStyle), typeof(Style), typeof(PipsPager), new PropertyMetadata(null!));

	public static DependencyProperty PreviousButtonVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(PreviousButtonVisibility), typeof(PipsPagerButtonVisibility), typeof(PipsPager),
		new PropertyMetadata(PipsPagerButtonVisibility.Collapsed));

	public static DependencyProperty SelectedPageIndexProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPageIndex), typeof(int), typeof(PipsPager), new PropertyMetadata(0));

	public static DependencyProperty SelectedPipStyleProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPipStyle), typeof(Style), typeof(PipsPager), new PropertyMetadata(null!));

#if GTK4_UWP
	// WinUI 2 has no wrap mode.
	bool Wraps => false;
#else
	bool Wraps => WrapMode == PipsPagerWrapMode.Wrap;
#endif

	public static DependencyProperty WrapModeProperty { get; } = DependencyProperty.Register(
		nameof(WrapMode), typeof(PipsPagerWrapMode), typeof(PipsPager), new PropertyMetadata(PipsPagerWrapMode.None));

	/// <summary>The most pips shown at once, at least 1; default 5.</summary>
	public int MaxVisiblePips
	{
		get => (int)GetValue(MaxVisiblePipsProperty);
		set => SetValue(MaxVisiblePipsProperty, value);
	}

	public Style NextButtonStyle
	{
		get => (Style)GetValue(NextButtonStyleProperty);
		set => SetValue(NextButtonStyleProperty, value);
	}

	public PipsPagerButtonVisibility NextButtonVisibility
	{
		get => (PipsPagerButtonVisibility)GetValue(NextButtonVisibilityProperty);
		set => SetValue(NextButtonVisibilityProperty, value);
	}

	public Style NormalPipStyle
	{
		get => (Style)GetValue(NormalPipStyleProperty);
		set => SetValue(NormalPipStyleProperty, value);
	}

	/// <summary>
	/// The number of pages; -1 (the default) means unbounded (MaxVisiblePips pips, a working Next button), 0 shows no pips.
	/// </summary>
	public int NumberOfPages
	{
		get => (int)GetValue(NumberOfPagesProperty);
		set => SetValue(NumberOfPagesProperty, value);
	}

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	public Style PreviousButtonStyle
	{
		get => (Style)GetValue(PreviousButtonStyleProperty);
		set => SetValue(PreviousButtonStyleProperty, value);
	}

	public PipsPagerButtonVisibility PreviousButtonVisibility
	{
		get => (PipsPagerButtonVisibility)GetValue(PreviousButtonVisibilityProperty);
		set => SetValue(PreviousButtonVisibilityProperty, value);
	}

	/// <summary>The selected page, kept between 0 and NumberOfPages - 1.</summary>
	public int SelectedPageIndex
	{
		get => (int)GetValue(SelectedPageIndexProperty);
		set => SetValue(SelectedPageIndexProperty, value);
	}

	public Style SelectedPipStyle
	{
		get => (Style)GetValue(SelectedPipStyleProperty);
		set => SetValue(SelectedPipStyleProperty, value);
	}

	public PipsPagerTemplateSettings TemplateSettings => _settings;

	public PipsPagerWrapMode WrapMode
	{
		get => (PipsPagerWrapMode)GetValue(WrapModeProperty);
		set => SetValue(WrapModeProperty, value);
	}

	public event TypedEventHandler<PipsPager, PipsPagerSelectedIndexChangedEventArgs> SelectedIndexChanged
	{
		add => _selectedIndexChanged += value;
		remove => _selectedIndexChanged -= value;
	}

	/// <summary>The pip buttons, for tests.</summary>
	internal UIElementCollection Pips => _pips.Children;

	internal Button PreviousButtonElement => _previous;

	internal Button NextButtonElement => _next;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (_coercing)
			return;
		if (dp == NumberOfPagesProperty)
		{
			int pages = (int)value!;
			if (pages > 0 && SelectedPageIndex > pages - 1)
			{
				SetCoerced(SelectedPageIndexProperty, pages - 1);
				_committed = pages - 1;
				_selectedIndexChanged?.Invoke(this, new PipsPagerSelectedIndexChangedEventArgs());
			}
			Rebuild();
		}
		else if (dp == SelectedPageIndexProperty)
		{
			int index = (int)value!;
			int clamped = ClampIndex(index);
			if (clamped != index)
				SetCoerced(SelectedPageIndexProperty, clamped);
			Rebuild();
			if (clamped != _committed)
			{
				_committed = clamped;
				_selectedIndexChanged?.Invoke(this, new PipsPagerSelectedIndexChangedEventArgs());
			}
		}
		else if (dp == MaxVisiblePipsProperty)
		{
			if ((int)value! < 1)
				SetCoerced(MaxVisiblePipsProperty, 1);
			Rebuild();
		}
		else if (dp == OrientationProperty)
		{
			var orientation = (Orientation)value!;
			_root.Orientation = orientation;
			_pips.Orientation = orientation;
			bool horizontal = orientation == Orientation.Horizontal;
			_previous.Content = horizontal ? "\u2039" : "\u25B4";
			_next.Content = horizontal ? "\u203A" : "\u25BE";
		}
		else if (
#if !GTK4_UWP
			dp == WrapModeProperty ||
#endif
			dp == PreviousButtonVisibilityProperty
			|| dp == NextButtonVisibilityProperty || dp == IsEnabledProperty)
			UpdateButtons();
		else if (dp == PreviousButtonStyleProperty)
			ApplyStyle(_previous, (Style?)value);
		else if (dp == NextButtonStyleProperty)
			ApplyStyle(_next, (Style?)value);
		else if (dp == NormalPipStyleProperty || dp == SelectedPipStyleProperty)
			Rebuild();
	}

	int ClampIndex(int index)
	{
		int pages = NumberOfPages;
		if (index < 0)
			return 0;
		return pages > 0 && index > pages - 1 ? pages - 1 : index;
	}

	void SetCoerced(DependencyProperty dp, object value)
	{
		_coercing = true;
		try
		{
			SetValue(dp, value);
		}
		finally
		{
			_coercing = false;
		}
	}

	static void ApplyStyle(Button button, Style? style)
	{
		if (style != null)
			button.Style = style;
		else
			button.ClearValue(StyleProperty);
	}

	void Step(int direction)
	{
		if (!IsEnabled)
			return;
		int pages = NumberOfPages;
		int target = SelectedPageIndex + direction;
		if (Wraps && pages > 0)
			target = (target % pages + pages) % pages;
		if (target < 0 || (pages > 0 && target >= pages))
			return;
		SelectedPageIndex = target;
	}

	protected override void OnKeyDown(Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		switch (e.Key)
		{
			case global::Windows.System.VirtualKey.Left:
			case global::Windows.System.VirtualKey.Up:
				Step(-1);
				e.Handled = true;
				break;
			case global::Windows.System.VirtualKey.Right:
			case global::Windows.System.VirtualKey.Down:
				Step(1);
				e.Handled = true;
				break;
		}
	}

	/// <summary>The pips shown: a window of MaxVisiblePips around the selection.</summary>
	(int First, int Count) Window()
	{
		int pages = NumberOfPages;
		int max = Math.Max(1, MaxVisiblePips);
		int count = pages < 0 ? max : Math.Min(pages, max);
		int first = Math.Max(0, SelectedPageIndex - count / 2);
		if (pages >= 0)
			first = Math.Min(first, pages - count);
		return (Math.Max(0, first), count);
	}

	void Rebuild()
	{
		_settings.PipsPagerItems.Clear();
		var (first, count) = Window();
		int pages = NumberOfPages;
		for (int i = 0; i < (pages >= 0 ? pages : count); i++)
			_settings.PipsPagerItems.Add(i);
		var accent = FluentBrush.Get(this, "AccentFillColorDefaultBrush");
		var dim = FluentBrush.Get(this, "ControlStrongFillColorDefaultBrush");
		while (_pips.Children.Count > count)
			_pips.Children.RemoveAt(_pips.Children.Count - 1);
		for (int i = 0; i < count; i++)
		{
			int page = first + i;
			bool selected = page == SelectedPageIndex;
			Button pip;
			if (i < _pips.Children.Count)
				pip = (Button)_pips.Children[i];
			else
			{
				pip = new Button
				{
					Content = new Shapes.Ellipse { Width = PipSize, Height = PipSize },
					Padding = new Thickness(4),
					MinWidth = 0,
					MinHeight = 0,
					Background = FluentBrush.Transparent,
					BorderThickness = new Thickness(0),
				};
				var added = pip;
				pip.Click += (s, e) => SelectedPageIndex = (int)added.Tag;
				_pips.Children.Add(pip);
			}
			pip.Tag = page;
			((Shapes.Ellipse)pip.Content).Fill = selected ? accent : dim;
			ApplyStyle(pip, selected ? SelectedPipStyle : NormalPipStyle);
		}
		UpdateButtons();
	}

	void UpdateButtons()
	{
		int pages = NumberOfPages;
		bool wrap = Wraps && pages > 1;
		_previous.IsEnabled = IsEnabled && (SelectedPageIndex > 0 || wrap);
		_next.IsEnabled = IsEnabled && (pages < 0 || SelectedPageIndex < pages - 1 || wrap);
		Show(_previous, PreviousButtonVisibility, !wrap && SelectedPageIndex <= 0);
		Show(_next, NextButtonVisibility, !wrap && pages >= 0 && SelectedPageIndex >= pages - 1);
	}

	/// <summary>Collapsed takes no space; the hidden states (pointer or focus away, edge) keep it, as WinUI's do.</summary>
	void Show(Button button, PipsPagerButtonVisibility visibility, bool atEdge)
	{
		bool shown = visibility == PipsPagerButtonVisibility.Visible
			|| (visibility == PipsPagerButtonVisibility.VisibleOnPointerOver && (_hover || _focused));
		button.Visibility = visibility == PipsPagerButtonVisibility.Collapsed ? Visibility.Collapsed : Visibility.Visible;
		shown &= !atEdge;
		button.Opacity = shown ? 1 : 0;
		button.IsHitTestVisible = shown;
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Rebuild();
}
