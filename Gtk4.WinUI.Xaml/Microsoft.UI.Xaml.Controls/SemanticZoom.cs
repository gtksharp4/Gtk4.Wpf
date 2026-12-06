using System;
using System.Collections.Generic;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>A place in a semantic zoom view: the item and its bounds.</summary>
public sealed class SemanticZoomLocation
{
	public SemanticZoomLocation()
	{
	}

	public Rect Bounds { get; set; }

	public object Item { get; set; } = null!;
}

public sealed class SemanticZoomViewChangedEventArgs
{
	public SemanticZoomViewChangedEventArgs()
	{
	}

	public SemanticZoomLocation DestinationItem { get; set; } = null!;

	public bool IsSourceZoomedInView { get; set; }

	public SemanticZoomLocation SourceItem { get; set; } = null!;
}

public delegate void SemanticZoomViewChangedEventHandler(object sender, SemanticZoomViewChangedEventArgs e);

/// <summary>
/// A view a <see cref="SemanticZoom"/> can show: it must also be a <see cref="UIElement"/>. ListView and GridView
/// implement it.
/// </summary>
public interface ISemanticZoomInformation
{
	void InitializeViewChange();

	void CompleteViewChange();

	void MakeVisible(SemanticZoomLocation item);

	void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination);

	void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination);

	void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination);

	void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination);

	bool IsActiveView { get; set; }

	bool IsZoomedInView { get; set; }

	SemanticZoom SemanticZoomOwner { get; set; }
}

/// <summary>
/// Switches between two views of the same data: <see cref="ZoomedInView"/> (the details) and
/// <see cref="ZoomedOutView"/> (an overview). Only the active view is visible. <see cref="ToggleActiveView"/>, a
/// change of <see cref="IsZoomedInViewActive"/>, the zoom-out button (shown over the zoomed-in view while
/// <see cref="IsZoomOutButtonEnabled"/>) and a tap on an item of a zoomed-out ListView or GridView change the view.
/// A change runs, in this order: InitializeViewChange of both views; StartViewChangeFrom of the source view, which
/// fills <see cref="SemanticZoomViewChangedEventArgs.SourceItem"/> (a tap supplies the tapped item);
/// <see cref="ViewChangeStarted"/>, whose handler may set <see cref="SemanticZoomViewChangedEventArgs.DestinationItem"/>;
/// StartViewChangeTo; CompleteViewChangeFrom and CompleteViewChangeTo; MakeVisible of the destination view; the views
/// swap; CompleteViewChange of both; <see cref="ViewChangeCompleted"/>. A change does nothing while
/// <see cref="CanChangeViews"/> is false. There is no zoom animation, and no pinch, Ctrl+wheel or Ctrl+plus/minus
/// gesture.
/// </summary>
public sealed class SemanticZoom : Control
{
	readonly Grid _root = new Grid();
	readonly Button _zoomOut = new Button
	{
		Content = "−", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 8, 8, 0),
		HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsTabStop = false,
	};
	SemanticZoomViewChangedEventHandler? _started;
	SemanticZoomViewChangedEventHandler? _completed;
	object? _requestedItem;
	bool _changing;

	public SemanticZoom()
	{
		var peer = (global::System.Windows.Controls.ContentControl)Peer;
		peer.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
		peer.VerticalContentAlignment = Wpf.VerticalAlignment.Stretch;
		_zoomOut.Visibility = Visibility.Collapsed;
		_zoomOut.Click += (s, e) => ToggleActiveView();
		ContentHost.Set(this, peer, _root);
		_root.Children.Add(_zoomOut);
	}

	public static DependencyProperty CanChangeViewsProperty { get; } = DependencyProperty.Register(
		nameof(CanChangeViews), typeof(bool), typeof(SemanticZoom), new PropertyMetadata(true, OnStateChanged));

	public static DependencyProperty IsZoomOutButtonEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsZoomOutButtonEnabled), typeof(bool), typeof(SemanticZoom), new PropertyMetadata(true, OnStateChanged));

	public static DependencyProperty IsZoomedInViewActiveProperty { get; } = DependencyProperty.Register(
		nameof(IsZoomedInViewActive), typeof(bool), typeof(SemanticZoom),
		new PropertyMetadata(true, OnActiveChanged));

	public static DependencyProperty ZoomedInViewProperty { get; } = DependencyProperty.Register(
		nameof(ZoomedInView), typeof(ISemanticZoomInformation), typeof(SemanticZoom),
		new PropertyMetadata(null!, OnViewChanged));

	public static DependencyProperty ZoomedOutViewProperty { get; } = DependencyProperty.Register(
		nameof(ZoomedOutView), typeof(ISemanticZoomInformation), typeof(SemanticZoom),
		new PropertyMetadata(null!, OnViewChanged));

	/// <summary>When false the views cannot be changed (<see cref="ToggleActiveView"/> does nothing).</summary>
	public bool CanChangeViews
	{
		get => (bool)GetValue(CanChangeViewsProperty);
		set => SetValue(CanChangeViewsProperty, value);
	}

	public bool IsZoomOutButtonEnabled
	{
		get => (bool)GetValue(IsZoomOutButtonEnabledProperty);
		set => SetValue(IsZoomOutButtonEnabledProperty, value);
	}

	/// <summary>Whether the zoomed-in view is the visible one; setting it changes the view like a toggle does.</summary>
	public bool IsZoomedInViewActive
	{
		get => (bool)GetValue(IsZoomedInViewActiveProperty);
		set => SetValue(IsZoomedInViewActiveProperty, value);
	}

	public ISemanticZoomInformation ZoomedInView
	{
		get => (ISemanticZoomInformation)GetValue(ZoomedInViewProperty);
		set => SetValue(ZoomedInViewProperty, value);
	}

	public ISemanticZoomInformation ZoomedOutView
	{
		get => (ISemanticZoomInformation)GetValue(ZoomedOutViewProperty);
		set => SetValue(ZoomedOutViewProperty, value);
	}

	public event SemanticZoomViewChangedEventHandler ViewChangeCompleted
	{
		add => _completed += value;
		remove => _completed -= value;
	}

	public event SemanticZoomViewChangedEventHandler ViewChangeStarted
	{
		add => _started += value;
		remove => _started -= value;
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	public void ToggleActiveView()
	{
		if (!CanChangeViews || _changing)
		{
			_requestedItem = null;
			return;
		}
		IsZoomedInViewActive = !IsZoomedInViewActive;
	}

	/// <summary>A tap on <paramref name="item"/> of the active zoomed-out view zooms in from it.</summary>
	internal bool ZoomFromTap(ISemanticZoomInformation view, object item)
	{
		if (!CanChangeViews || _changing || IsZoomedInViewActive || !ReferenceEquals(view, ZoomedOutView))
			return false;
		_requestedItem = item;
		ToggleActiveView();
		return true;
	}

	static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((SemanticZoom)d).UpdateVisuals();

	static void OnViewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (SemanticZoom)d;
		bool zoomedIn = e.Property == ZoomedInViewProperty;
		if (e.OldValue is ISemanticZoomInformation old)
		{
			if (old is UIElement oldElement)
				owner._root.Children.Remove(oldElement);
			old.SemanticZoomOwner = null!;
			old.IsActiveView = false;
		}
		if (e.NewValue is ISemanticZoomInformation view)
		{
			if (view is not UIElement element)
				throw new ArgumentException("A semantic zoom view must be a UIElement.", nameof(e));
			owner._root.Children.Insert(0, element);
			view.SemanticZoomOwner = owner;
			view.IsZoomedInView = zoomedIn;
		}
		owner.UpdateVisuals();
	}

	static void OnActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((SemanticZoom)d).ChangeView((bool)e.OldValue);

	void ChangeView(bool wasZoomedIn)
	{
		if (_changing)
			return;
		var from = wasZoomedIn ? ZoomedInView : ZoomedOutView;
		var to = wasZoomedIn ? ZoomedOutView : ZoomedInView;
		object? requested = _requestedItem;
		_requestedItem = null;
		if (from == null || to == null)
		{
			UpdateVisuals();
			return;
		}
		_changing = true;
		try
		{
			var source = new SemanticZoomLocation { Item = requested! };
			var destination = new SemanticZoomLocation();
			var args = new SemanticZoomViewChangedEventArgs
			{
				SourceItem = source, DestinationItem = destination, IsSourceZoomedInView = wasZoomedIn,
			};
			from.InitializeViewChange();
			to.InitializeViewChange();
			from.StartViewChangeFrom(source, destination);
			_started?.Invoke(this, args);
			to.StartViewChangeTo(args.SourceItem, args.DestinationItem);
			from.CompleteViewChangeFrom(args.SourceItem, args.DestinationItem);
			to.CompleteViewChangeTo(args.SourceItem, args.DestinationItem);
			UpdateVisuals();
			to.MakeVisible(args.DestinationItem);
			from.CompleteViewChange();
			to.CompleteViewChange();
			_completed?.Invoke(this, args);
		}
		finally
		{
			_changing = false;
		}
	}

	void UpdateVisuals()
	{
		bool zoomedIn = IsZoomedInViewActive;
		Show(ZoomedInView, zoomedIn);
		Show(ZoomedOutView, !zoomedIn);
		_zoomOut.Visibility = zoomedIn && IsZoomOutButtonEnabled && CanChangeViews && ZoomedOutView != null
			? Visibility.Visible : Visibility.Collapsed;
	}

	static void Show(ISemanticZoomInformation? view, bool active)
	{
		if (view == null)
			return;
		view.IsActiveView = active;
		if (view is UIElement element)
			element.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
	}
}
