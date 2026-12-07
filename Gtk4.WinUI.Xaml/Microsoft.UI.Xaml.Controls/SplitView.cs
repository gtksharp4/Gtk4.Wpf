using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum SplitViewDisplayMode
{
	Overlay = 0,
	Inline = 1,
	CompactOverlay = 2,
	CompactInline = 3,
}

public enum SplitViewPanePlacement
{
	Left = 0,
	Right = 1,
}

public sealed class SplitViewPaneClosingEventArgs
{
	internal SplitViewPaneClosingEventArgs()
	{
	}

	public bool Cancel { get; set; }
}

/// <summary>
/// A pane beside (Inline) or over (Overlay) the content, with a compact strip in the Compact modes. A press on the
/// content while an overlay pane is open closes the pane (light dismiss; the smoke layer shows for
/// LightDismissOverlayMode On).
/// </summary>
[Markup.ContentProperty(Name = "Content")]
public partial class SplitView : Control
{
	readonly Grid _grid = new Grid();
	readonly ColumnDefinition _left = new ColumnDefinition();
	readonly ColumnDefinition _right = new ColumnDefinition();
	readonly Border _paneHost = new Border();
	readonly Border _contentHost = new Border();
	TypedEventHandler<SplitView, SplitViewPaneClosingEventArgs>? _paneClosing;
	TypedEventHandler<SplitView, object>? _paneClosed;
	TypedEventHandler<SplitView, object>? _paneOpening;
	TypedEventHandler<SplitView, object>? _paneOpened;
	bool _reverting;

	public SplitView()
	{
		_grid.ColumnDefinitions.Add(_left);
		_grid.ColumnDefinitions.Add(_right);
		_grid.Children.Add(_contentHost);
		AddDismissLayer();
		_grid.Children.Add(_paneHost);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _grid);
		Update();
	}

	public static DependencyProperty PaneProperty { get; } = DependencyProperty.Register(
		nameof(Pane), typeof(UIElement), typeof(SplitView), new PropertyMetadata(null!));

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(SplitView), new PropertyMetadata(null!));

	public static DependencyProperty IsPaneOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsPaneOpen), typeof(bool), typeof(SplitView), new PropertyMetadata(false));

	public static DependencyProperty DisplayModeProperty { get; } = DependencyProperty.Register(
		nameof(DisplayMode), typeof(SplitViewDisplayMode), typeof(SplitView),
		new PropertyMetadata(SplitViewDisplayMode.Overlay));

	public static DependencyProperty OpenPaneLengthProperty { get; } = DependencyProperty.Register(
		nameof(OpenPaneLength), typeof(double), typeof(SplitView), new PropertyMetadata(320.0));

	public static DependencyProperty CompactPaneLengthProperty { get; } = DependencyProperty.Register(
		nameof(CompactPaneLength), typeof(double), typeof(SplitView), new PropertyMetadata(48.0));

	public static DependencyProperty PanePlacementProperty { get; } = DependencyProperty.Register(
		nameof(PanePlacement), typeof(SplitViewPanePlacement), typeof(SplitView),
		new PropertyMetadata(SplitViewPanePlacement.Left));

	public static DependencyProperty PaneBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(PaneBackground), typeof(Brush), typeof(SplitView), new PropertyMetadata(null!));

	public UIElement Pane
	{
		get => (UIElement)GetValue(PaneProperty);
		set => SetValue(PaneProperty, value);
	}

	public UIElement Content
	{
		get => (UIElement)GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	public bool IsPaneOpen
	{
		get => (bool)GetValue(IsPaneOpenProperty);
		set => SetValue(IsPaneOpenProperty, value);
	}

	public SplitViewDisplayMode DisplayMode
	{
		get => (SplitViewDisplayMode)GetValue(DisplayModeProperty);
		set => SetValue(DisplayModeProperty, value);
	}

	public double OpenPaneLength
	{
		get => (double)GetValue(OpenPaneLengthProperty);
		set => SetValue(OpenPaneLengthProperty, value);
	}

	public double CompactPaneLength
	{
		get => (double)GetValue(CompactPaneLengthProperty);
		set => SetValue(CompactPaneLengthProperty, value);
	}

	public SplitViewPanePlacement PanePlacement
	{
		get => (SplitViewPanePlacement)GetValue(PanePlacementProperty);
		set => SetValue(PanePlacementProperty, value);
	}

	public Brush PaneBackground
	{
		get => (Brush)GetValue(PaneBackgroundProperty);
		set => SetValue(PaneBackgroundProperty, value);
	}

	public event TypedEventHandler<SplitView, SplitViewPaneClosingEventArgs> PaneClosing
	{
		add => _paneClosing += value;
		remove => _paneClosing -= value;
	}

	public event TypedEventHandler<SplitView, object> PaneClosed
	{
		add => _paneClosed += value;
		remove => _paneClosed -= value;
	}

	public event TypedEventHandler<SplitView, object> PaneOpening
	{
		add => _paneOpening += value;
		remove => _paneOpening -= value;
	}

	public event TypedEventHandler<SplitView, object> PaneOpened
	{
		add => _paneOpened += value;
		remove => _paneOpened -= value;
	}

	/// <summary>The width of the column the pane takes beside the content (0 when the pane overlays it).</summary>
	internal double PaneColumnWidth => PanePlacement == SplitViewPanePlacement.Left ? _left.Width.Value : _right.Width.Value;

	internal bool IsPaneOverlay => IsPaneOpen && (DisplayMode == SplitViewDisplayMode.Overlay
		|| DisplayMode == SplitViewDisplayMode.CompactOverlay);

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _grid };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Update();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyDismissMode(dp);
		if (dp == PaneProperty) _paneHost.Child = (UIElement)value!;
		else if (dp == ContentProperty) _contentHost.Child = (UIElement)value!;
		else if (dp == IsPaneOpenProperty) OnIsPaneOpenChanged((bool)value!);
		else if (dp == DisplayModeProperty || dp == OpenPaneLengthProperty || dp == CompactPaneLengthProperty
			|| dp == PanePlacementProperty || dp == PaneBackgroundProperty)
			Update();
	}

	void OnIsPaneOpenChanged(bool open)
	{
		if (_reverting)
			return;
		if (open)
		{
			_paneOpening?.Invoke(this, null!);
			Update();
			_paneOpened?.Invoke(this, null!);
			return;
		}
		var closing = new SplitViewPaneClosingEventArgs();
		_paneClosing?.Invoke(this, closing);
		if (closing.Cancel)
		{
			_reverting = true;
			try { IsPaneOpen = true; }
			finally { _reverting = false; }
			return;
		}
		Update();
		_paneClosed?.Invoke(this, null!);
	}

	void Update()
	{
		_templateSettings.Set(OpenPaneLength, CompactPaneLength);
		bool open = IsPaneOpen;
		bool compact = DisplayMode == SplitViewDisplayMode.CompactInline || DisplayMode == SplitViewDisplayMode.CompactOverlay;
		bool overlay = DisplayMode == SplitViewDisplayMode.Overlay || DisplayMode == SplitViewDisplayMode.CompactOverlay;
		bool left = PanePlacement == SplitViewPanePlacement.Left;
		double inline = overlay ? (compact ? CompactPaneLength : 0)
			: open ? OpenPaneLength : compact ? CompactPaneLength : 0;
		double paneWidth = open ? OpenPaneLength : compact ? CompactPaneLength : 0;
		var near = left ? _left : _right;
		var far = left ? _right : _left;
		near.Width = new GridLength(inline);
		far.Width = new GridLength(1, GridUnitType.Star);
		int nearIndex = left ? 0 : 1;
		_paneHost.Visibility = paneWidth > 0 ? Visibility.Visible : Visibility.Collapsed;
		_paneHost.Width = paneWidth;
		_paneHost.HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right;
		bool spans = overlay && open;
		Grid.SetColumn(_paneHost, spans ? 0 : nearIndex);
		Grid.SetColumnSpan(_paneHost, spans ? 2 : 1);
		bool contentBeside = inline > 0;
		Grid.SetColumn(_contentHost, contentBeside ? (left ? 1 : 0) : 0);
		Grid.SetColumnSpan(_contentHost, contentBeside ? 1 : 2);
		_paneHost.Background = PaneBackground ?? FluentBrush.Get(this, "NavigationViewExpandedPaneBackground");
		UpdateDismissLayer();
	}
}
