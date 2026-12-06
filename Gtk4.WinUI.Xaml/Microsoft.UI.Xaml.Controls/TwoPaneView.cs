using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Which pane is shown when the view has room for one pane only.</summary>
public enum TwoPaneViewPriority
{
	Pane1 = 0,
	Pane2 = 1,
}

/// <summary>How the panes are arranged: one at a time, side by side or one above the other.</summary>
public enum TwoPaneViewMode
{
	SinglePane = 0,
	Wide = 1,
	Tall = 2,
}

/// <summary>The arrangement of the panes while the view is wide.</summary>
public enum TwoPaneViewWideModeConfiguration
{
	SinglePane = 0,
	LeftRight = 1,
	RightLeft = 2,
}

/// <summary>The arrangement of the panes while the view is tall.</summary>
public enum TwoPaneViewTallModeConfiguration
{
	SinglePane = 0,
	TopBottom = 1,
	BottomTop = 2,
}

/// <summary>
/// Two panes that adapt to the size of the control. The mode follows the real size: wider than MinWideModeWidth the
/// panes are side by side (WideModeConfiguration), else taller than MinTallModeHeight one above the other
/// (TallModeConfiguration), else only the pane named by PanePriority is shown. Pane1Length and Pane2Length size the
/// panes along the split (the width in Wide mode, the height in Tall mode). There is no dual-screen device to span on
/// GTK, so the control always lays out as on a single screen.
/// </summary>
public partial class TwoPaneView : Control
{
	readonly Grid _grid = new Grid();
	readonly Border _pane1Host = new Border();
	readonly Border _pane2Host = new Border();
	readonly ColumnDefinition _column1 = new ColumnDefinition();
	readonly ColumnDefinition _column2 = new ColumnDefinition();
	readonly RowDefinition _row1 = new RowDefinition();
	readonly RowDefinition _row2 = new RowDefinition();
	TypedEventHandler<TwoPaneView, object>? _modeChanged;
	Size _size;

	public TwoPaneView()
	{
		_grid.ColumnDefinitions.Add(_column1);
		_grid.ColumnDefinitions.Add(_column2);
		_grid.RowDefinitions.Add(_row1);
		_grid.RowDefinitions.Add(_row2);
		_grid.Children.Add(_pane1Host);
		_grid.Children.Add(_pane2Host);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _grid);
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		VerticalContentAlignment = VerticalAlignment.Stretch;
		SizeChanged += (s, e) =>
		{
			_size = e.NewSize;
			UpdateArrangement();
		};
		UpdateArrangement();
	}

	public static DependencyProperty MinTallModeHeightProperty { get; } = DependencyProperty.Register(
		nameof(MinTallModeHeight), typeof(double), typeof(TwoPaneView), new PropertyMetadata(641.0));

	public static DependencyProperty MinWideModeWidthProperty { get; } = DependencyProperty.Register(
		nameof(MinWideModeWidth), typeof(double), typeof(TwoPaneView), new PropertyMetadata(641.0));

	public static DependencyProperty ModeProperty { get; } = DependencyProperty.Register(
		nameof(Mode), typeof(TwoPaneViewMode), typeof(TwoPaneView), new PropertyMetadata(TwoPaneViewMode.SinglePane));

	public static DependencyProperty Pane1LengthProperty { get; } = DependencyProperty.Register(
		nameof(Pane1Length), typeof(GridLength), typeof(TwoPaneView), new PropertyMetadata(GridLength.Auto));

	public static DependencyProperty Pane1Property { get; } = DependencyProperty.Register(
		nameof(Pane1), typeof(UIElement), typeof(TwoPaneView), new PropertyMetadata(null!));

	public static DependencyProperty Pane2LengthProperty { get; } = DependencyProperty.Register(
		nameof(Pane2Length), typeof(GridLength), typeof(TwoPaneView),
		new PropertyMetadata(new GridLength(1, GridUnitType.Star)));

	public static DependencyProperty Pane2Property { get; } = DependencyProperty.Register(
		nameof(Pane2), typeof(UIElement), typeof(TwoPaneView), new PropertyMetadata(null!));

	public static DependencyProperty PanePriorityProperty { get; } = DependencyProperty.Register(
		nameof(PanePriority), typeof(TwoPaneViewPriority), typeof(TwoPaneView),
		new PropertyMetadata(TwoPaneViewPriority.Pane1));

	public static DependencyProperty TallModeConfigurationProperty { get; } = DependencyProperty.Register(
		nameof(TallModeConfiguration), typeof(TwoPaneViewTallModeConfiguration), typeof(TwoPaneView),
		new PropertyMetadata(TwoPaneViewTallModeConfiguration.TopBottom));

	public static DependencyProperty WideModeConfigurationProperty { get; } = DependencyProperty.Register(
		nameof(WideModeConfiguration), typeof(TwoPaneViewWideModeConfiguration), typeof(TwoPaneView),
		new PropertyMetadata(TwoPaneViewWideModeConfiguration.LeftRight));

	/// <summary>The control must be taller than this to arrange the panes one above the other. Default 641.</summary>
	public double MinTallModeHeight
	{
		get => (double)GetValue(MinTallModeHeightProperty);
		set => SetValue(MinTallModeHeightProperty, value);
	}

	/// <summary>The control must be wider than this to arrange the panes side by side. Default 641.</summary>
	public double MinWideModeWidth
	{
		get => (double)GetValue(MinWideModeWidthProperty);
		set => SetValue(MinWideModeWidthProperty, value);
	}

	/// <summary>How the panes are arranged now (follows the size of the control).</summary>
	public TwoPaneViewMode Mode => (TwoPaneViewMode)GetValue(ModeProperty);

	public UIElement Pane1
	{
		get => (UIElement)GetValue(Pane1Property);
		set => SetValue(Pane1Property, value);
	}

	/// <summary>The width of pane 1 while the view is wide, its height while it is tall. Default Auto.</summary>
	public GridLength Pane1Length
	{
		get => (GridLength)GetValue(Pane1LengthProperty);
		set => SetValue(Pane1LengthProperty, value);
	}

	public UIElement Pane2
	{
		get => (UIElement)GetValue(Pane2Property);
		set => SetValue(Pane2Property, value);
	}

	/// <summary>The width of pane 2 while the view is wide, its height while it is tall. Default 1*.</summary>
	public GridLength Pane2Length
	{
		get => (GridLength)GetValue(Pane2LengthProperty);
		set => SetValue(Pane2LengthProperty, value);
	}

	/// <summary>The pane that is shown alone when the view is in SinglePane mode.</summary>
	public TwoPaneViewPriority PanePriority
	{
		get => (TwoPaneViewPriority)GetValue(PanePriorityProperty);
		set => SetValue(PanePriorityProperty, value);
	}

	public TwoPaneViewTallModeConfiguration TallModeConfiguration
	{
		get => (TwoPaneViewTallModeConfiguration)GetValue(TallModeConfigurationProperty);
		set => SetValue(TallModeConfigurationProperty, value);
	}

	public TwoPaneViewWideModeConfiguration WideModeConfiguration
	{
		get => (TwoPaneViewWideModeConfiguration)GetValue(WideModeConfigurationProperty);
		set => SetValue(WideModeConfigurationProperty, value);
	}

	/// <summary>Raised after Mode changed.</summary>
	public event TypedEventHandler<TwoPaneView, object> ModeChanged
	{
		add => _modeChanged += value;
		remove => _modeChanged -= value;
	}

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren =>
		new DependencyObject[] { _grid };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == Pane1Property)
			_pane1Host.Child = (UIElement)value!;
		else if (dp == Pane2Property)
			_pane2Host.Child = (UIElement)value!;
		else if (dp == MinWideModeWidthProperty || dp == MinTallModeHeightProperty
			|| dp == WideModeConfigurationProperty || dp == TallModeConfigurationProperty
			|| dp == PanePriorityProperty || dp == Pane1LengthProperty || dp == Pane2LengthProperty)
			UpdateArrangement();
	}

	TwoPaneViewMode ModeFor(Size size)
	{
		if (size.Width > MinWideModeWidth)
			return WideModeConfiguration == TwoPaneViewWideModeConfiguration.SinglePane
				? TwoPaneViewMode.SinglePane : TwoPaneViewMode.Wide;
		if (size.Height > MinTallModeHeight)
			return TallModeConfiguration == TwoPaneViewTallModeConfiguration.SinglePane
				? TwoPaneViewMode.SinglePane : TwoPaneViewMode.Tall;
		return TwoPaneViewMode.SinglePane;
	}

	void UpdateArrangement()
	{
		var mode = ModeFor(_size);
		bool changed = mode != Mode;
		if (changed)
			SetValue(ModeProperty, mode);
		Arrange(mode);
		if (changed)
			_modeChanged?.Invoke(this, null!);
	}

	void Arrange(TwoPaneViewMode mode)
	{
		var one = Pane1Length;
		var two = Pane2Length;
		var fill = new GridLength(1, GridUnitType.Star);
		switch (mode)
		{
			case TwoPaneViewMode.Wide:
			{
				bool swap = WideModeConfiguration == TwoPaneViewWideModeConfiguration.RightLeft;
				_column1.Width = swap ? two : one;
				_column2.Width = swap ? one : two;
				_row1.Height = fill;
				_row2.Height = new GridLength(0);
				Place(_pane1Host, swap ? 1 : 0, 0);
				Place(_pane2Host, swap ? 0 : 1, 0);
				break;
			}
			case TwoPaneViewMode.Tall:
			{
				bool swap = TallModeConfiguration == TwoPaneViewTallModeConfiguration.BottomTop;
				_row1.Height = swap ? two : one;
				_row2.Height = swap ? one : two;
				_column1.Width = fill;
				_column2.Width = new GridLength(0);
				Place(_pane1Host, 0, swap ? 1 : 0);
				Place(_pane2Host, 0, swap ? 0 : 1);
				break;
			}
			default:
				_column1.Width = fill;
				_column2.Width = new GridLength(0);
				_row1.Height = fill;
				_row2.Height = new GridLength(0);
				Place(_pane1Host, 0, 0);
				Place(_pane2Host, 0, 0);
				break;
		}
		bool single = mode == TwoPaneViewMode.SinglePane;
		bool first = PanePriority == TwoPaneViewPriority.Pane1;
		_pane1Host.Visibility = !single || first ? Visibility.Visible : Visibility.Collapsed;
		_pane2Host.Visibility = !single || !first ? Visibility.Visible : Visibility.Collapsed;
	}

	static void Place(Border host, int column, int row)
	{
		Grid.SetColumn(host, column);
		Grid.SetRow(host, row);
	}
}
