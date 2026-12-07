using System.Collections.Generic;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// <see cref="TopHeader"/>, <see cref="LeftHeader"/> and <see cref="TopLeftHeader"/>. With a header the peer scrolls a
/// wrapper grid: the content in the cell that is left of a row and a column of the size of the headers, and the
/// headers drawn over the content with margins that follow the offsets, so the top header moves with the
/// horizontal scroll only, the left header with the vertical scroll only and the corner with neither. The viewport
/// and extent properties leave out the room the headers take. Headers need a UIElement (or no) content: a text
/// content is shown without them.
/// </summary>
public sealed partial class ScrollViewer
{
	readonly List<UIElement> _headers = new List<UIElement>();
	WpfC.Grid? _wrapper;
	Wpf.UIElement? _contentPeer;

	/// <summary>The real content peer: the scroller content is the header wrapper while headers show.</summary>
	internal Wpf.FrameworkElement? ContentPeerForBounds => (_contentPeer ?? Scroller.Content) as Wpf.FrameworkElement;
	WpfC.Border? _spacer;
	double _topHeaderHeight, _leftHeaderWidth;
	WpfC.Border? _topHost, _leftHost, _cornerHost;
	bool _wrapping;

	public static DependencyProperty TopHeaderProperty { get; } = HeaderProperty(nameof(TopHeader));

	public static DependencyProperty LeftHeaderProperty { get; } = HeaderProperty(nameof(LeftHeader));

	public static DependencyProperty TopLeftHeaderProperty { get; } = HeaderProperty(nameof(TopLeftHeader));

	static DependencyProperty HeaderProperty(string name) =>
		DependencyProperty.Register(name, typeof(UIElement), typeof(ScrollViewer),
			new PropertyMetadata(null!, (d, e) => (d as ScrollViewer)?.RewrapHeaders()));

	/// <summary>An element above the content that scrolls with it horizontally and stays in place vertically.</summary>
	public UIElement TopHeader
	{
		get => (UIElement)GetValue(TopHeaderProperty);
		set => SetValue(TopHeaderProperty, value);
	}

	/// <summary>An element left of the content that scrolls with it vertically and stays in place horizontally.</summary>
	public UIElement LeftHeader
	{
		get => (UIElement)GetValue(LeftHeaderProperty);
		set => SetValue(LeftHeaderProperty, value);
	}

	/// <summary>The element in the corner of the two headers; it never moves.</summary>
	public UIElement TopLeftHeader
	{
		get => (UIElement)GetValue(TopLeftHeaderProperty);
		set => SetValue(TopLeftHeaderProperty, value);
	}

	bool HasHeaders => TopHeader != null || LeftHeader != null || TopLeftHeader != null;

	// The room the headers take from the viewport and the extent.
	double TopHeaderHeight => _wrapper == null ? 0 : _topHeaderHeight;

	double LeftHeaderWidth => _wrapper == null ? 0 : _leftHeaderWidth;

	bool IsInHeader(UIElement target)
	{
		foreach (var header in _headers)
			for (DependencyObject? at = target; at != null; at = (at as FrameworkElement)?.Parent)
				if (ReferenceEquals(at, header))
					return true;
		return false;
	}

	/// <summary>The header elements that are currently shown (tests).</summary>
	internal IReadOnlyList<UIElement> ShownHeaders => _headers;

	internal override void PresentContent(object? value)
	{
		Unwrap();
		base.PresentContent(value);
		Wrap();
	}

	internal override IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			foreach (var child in base.LogicalChildren)
				yield return child;
			foreach (var header in _headers)
				yield return header;
		}
	}

	void RewrapHeaders()
	{
		if (_wrapping)
			return;
		Unwrap();
		Wrap();
	}

	// Gives the content back to the peer and lets go of the headers.
	void Unwrap()
	{
		if (_wrapper == null)
			return;
		_wrapping = true;
		try
		{
			var content = _contentPeer;
			_contentPeer = null;
			_spacer = null;
			_wrapper.Children.Clear();
			foreach (var host in new[] { _topHost, _leftHost, _cornerHost })
				if (host != null)
				{
					if (host.Child is Wpf.FrameworkElement peer)
						peer.SizeChanged -= OnHeaderSized;
					host.Child = null;
				}
			Scroller.Content = content;
			foreach (var header in _headers)
				(header as FrameworkElement)?.SetParentCore(null);
			_headers.Clear();
			_wrapper = null;
			_topHeaderHeight = _leftHeaderWidth = 0;
		}
		finally
		{
			_wrapping = false;
		}
	}

	// The content sits in the cell after the header row and column; the headers are drawn over that room.
	void Wrap()
	{
		if (!HasHeaders || Scroller.Content is not (null or Wpf.UIElement))
			return;
		_wrapping = true;
		try
		{
			var content = Scroller.Content as Wpf.UIElement;
			Scroller.Content = null;
			var wrapper = new WpfC.Grid();
			// The first row and column are as big as the headers (the spacer is resized once they are known); the
			// content takes the cell after them. A fixed track would not count in the size the viewer scrolls.
			wrapper.RowDefinitions.Add(new WpfC.RowDefinition { Height = Wpf.GridLength.Auto });
			wrapper.RowDefinitions.Add(new WpfC.RowDefinition { Height = Wpf.GridLength.Auto });
			wrapper.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = Wpf.GridLength.Auto });
			wrapper.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = Wpf.GridLength.Auto });
			_spacer = new WpfC.Border { Width = 0, Height = 0 };
			wrapper.Children.Add(_spacer);
			_contentPeer = content;
			if (content != null)
			{
				WpfC.Grid.SetRow(content, 1);
				WpfC.Grid.SetColumn(content, 1);
				wrapper.Children.Add(content);
			}
			_topHost = Host(wrapper, TopHeader, Wpf.HorizontalAlignment.Stretch, Wpf.VerticalAlignment.Top, 1);
			_leftHost = Host(wrapper, LeftHeader, Wpf.HorizontalAlignment.Left, Wpf.VerticalAlignment.Stretch, 1);
			_cornerHost = Host(wrapper, TopLeftHeader, Wpf.HorizontalAlignment.Left, Wpf.VerticalAlignment.Top, 2);
			_wrapper = wrapper;
			Scroller.Content = wrapper;
			UpdateHeaderRoom();
			PinHeaders();
		}
		finally
		{
			_wrapping = false;
		}
	}

	WpfC.Border? Host(WpfC.Grid wrapper, UIElement? header, Wpf.HorizontalAlignment horizontal,
		Wpf.VerticalAlignment vertical, int z)
	{
		if (header == null)
			return null;
		var host = new WpfC.Border
		{
			Child = header.Peer, HorizontalAlignment = horizontal, VerticalAlignment = vertical,
		};
		WpfC.Grid.SetRowSpan(host, 2);
		WpfC.Grid.SetColumnSpan(host, 2);
		WpfC.Panel.SetZIndex(host, z);
		wrapper.Children.Add(host);
		header.Peer.SizeChanged += OnHeaderSized;
		(header as FrameworkElement)?.SetParentCore(this);
		_headers.Add(header);
		return host;
	}

	void OnHeaderSized(object sender, Wpf.SizeChangedEventArgs e)
	{
		if (UpdateHeaderRoom())
			SyncMetrics();
	}

	// The room taken from the content: the height of the top row and the width of the left column.
	bool UpdateHeaderRoom()
	{
		if (_wrapper == null)
			return false;
		double top = global::System.Math.Max(TopHeader?.Peer.ActualHeight ?? 0, TopLeftHeader?.Peer.ActualHeight ?? 0);
		double left = global::System.Math.Max(LeftHeader?.Peer.ActualWidth ?? 0, TopLeftHeader?.Peer.ActualWidth ?? 0);
		if (top == _topHeaderHeight && left == _leftHeaderWidth)
			return false;
		_topHeaderHeight = top;
		_leftHeaderWidth = left;
		_spacer!.Height = top;
		_spacer.Width = left;
		PinHeaders();
		return true;
	}

	// The top header keeps its row on screen, the left header its column, the corner both: their margins follow the
	// offsets (the headers sit over the whole wrapper and are moved down or right by the scroll distance).
	void PinHeaders()
	{
		if (_wrapper == null)
			return;
		double x = Scroller.HorizontalOffset, y = Scroller.VerticalOffset;
		if (_topHost != null)
			_topHost.Margin = new Wpf.Thickness(_leftHeaderWidth, y, 0, 0);
		if (_leftHost != null)
			_leftHost.Margin = new Wpf.Thickness(x, _topHeaderHeight, 0, 0);
		if (_cornerHost != null)
			_cornerHost.Margin = new Wpf.Thickness(x, y, 0, 0);
	}
}
