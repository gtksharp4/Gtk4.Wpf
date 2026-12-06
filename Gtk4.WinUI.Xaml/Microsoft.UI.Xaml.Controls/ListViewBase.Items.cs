using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Data;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Choosing containers, incremental loading and the reorder mode. <c>ChoosingItemContainer</c> and
/// <c>ChoosingGroupHeaderContainer</c> are raised when the control needs a container for an item or a header for a group
/// (once per realization with a virtualizing panel). Incremental loading follows the source: a source that implements
/// <see cref="ISupportIncrementalLoading"/> (or a collection view over one) is asked for more items when the end of
/// the list comes within <c>IncrementalLoadingThreshold</c> viewports of the view.
/// </summary>
public partial class ListViewBase
{
	TypedEventHandler<ListViewBase, ChoosingItemContainerEventArgs>? _choosingItemContainer;
	TypedEventHandler<ListViewBase, ChoosingGroupHeaderContainerEventArgs>? _choosingGroupHeaderContainer;
	bool _loadingMore;
	bool _scrollHooked;

	public static DependencyProperty DataFetchSizeProperty { get; } = DependencyProperty.Register(
		nameof(DataFetchSize), typeof(double), typeof(ListViewBase), new PropertyMetadata(3.0));

	public static DependencyProperty IncrementalLoadingThresholdProperty { get; } = DependencyProperty.Register(
		nameof(IncrementalLoadingThreshold), typeof(double), typeof(ListViewBase), new PropertyMetadata(0.0));

	public static DependencyProperty IncrementalLoadingTriggerProperty { get; } = DependencyProperty.Register(
		nameof(IncrementalLoadingTrigger), typeof(IncrementalLoadingTrigger), typeof(ListViewBase),
		new PropertyMetadata(IncrementalLoadingTrigger.Edge, OnIncrementalLoadingChanged));

	public static DependencyProperty ReorderModeProperty { get; } = DependencyProperty.Register(
		nameof(ReorderMode), typeof(ListViewReorderMode), typeof(ListViewBase),
		new PropertyMetadata(ListViewReorderMode.Disabled));

	/// <summary>How many pages of items are asked of the source at once (a page is the items in view).</summary>
	public double DataFetchSize
	{
		get => (double)GetValue(DataFetchSizeProperty);
		set => SetValue(DataFetchSizeProperty, value);
	}

	/// <summary>How many viewports before the end of the list more items are asked for.</summary>
	public double IncrementalLoadingThreshold
	{
		get => (double)GetValue(IncrementalLoadingThresholdProperty);
		set => SetValue(IncrementalLoadingThresholdProperty, value);
	}

	public IncrementalLoadingTrigger IncrementalLoadingTrigger
	{
		get => (IncrementalLoadingTrigger)GetValue(IncrementalLoadingTriggerProperty);
		set => SetValue(IncrementalLoadingTriggerProperty, value);
	}

	/// <summary>Stored: items cannot be reordered by dragging in the layer (see <see cref="CanReorderItems"/>).</summary>
	public ListViewReorderMode ReorderMode
	{
		get => (ListViewReorderMode)GetValue(ReorderModeProperty);
		set => SetValue(ReorderModeProperty, value);
	}

	public event TypedEventHandler<ListViewBase, ChoosingItemContainerEventArgs> ChoosingItemContainer
	{
		add => _choosingItemContainer += value;
		remove => _choosingItemContainer -= value;
	}

	public event TypedEventHandler<ListViewBase, ChoosingGroupHeaderContainerEventArgs> ChoosingGroupHeaderContainer
	{
		add => _choosingGroupHeaderContainer += value;
		remove => _choosingGroupHeaderContainer -= value;
	}

	/// <summary>Never raised: the layer has no drag and drop of list items.</summary>
	public event TypedEventHandler<ListViewBase, DragItemsCompletedEventArgs> DragItemsCompleted
	{
		add { }
		remove { }
	}

	/// <summary>
	/// Asks the source for more items (<see cref="DataFetchSize"/> pages of them). Completes with a count of 0 when the
	/// source cannot load more or has none left.
	/// </summary>
	public IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync() => LoadMore().AsAsyncOperation();

	internal override DependencyObject? ChooseContainer(object item, int index, out bool prepared)
	{
		prepared = false;
		if (_choosingItemContainer == null)
			return null;
		var args = new ChoosingItemContainerEventArgs { Item = item, ItemIndex = index };
		_choosingItemContainer(this, args);
		prepared = args.ItemContainer != null && args.IsContainerPrepared;
		return args.ItemContainer;
	}

	internal override ListViewBaseHeaderItem? ChooseGroupHeader(object group, int groupIndex)
	{
		if (_choosingGroupHeaderContainer == null)
			return null;
		var args = new ChoosingGroupHeaderContainerEventArgs { Group = group, GroupIndex = groupIndex };
		_choosingGroupHeaderContainer(this, args);
		return args.GroupHeaderContainer;
	}

	internal override ListViewBaseHeaderItem NewGroupHeader() =>
		this is GridView ? new GridViewHeaderItem() : new ListViewHeaderItem();

	protected override void OnItemsChanged(object e)
	{
		base.OnItemsChanged(e);
		OnSourceInfoChanged();
		CheckIncrementalLoading();
	}

	static void OnIncrementalLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ListViewBase)d).CheckIncrementalLoading();

	/// <summary>Hooks the scroll viewer once; called when items arrive.</summary>
	void HookIncrementalLoading()
	{
		if (_scrollHooked)
			return;
		_scrollHooked = true;
		var scroll = (WpfC.ScrollViewer)Peer;
		scroll.ScrollChanged += (s, e) => CheckIncrementalLoading();
		scroll.SizeChanged += (s, e) => CheckIncrementalLoading();
		Peer.Loaded += (s, e) => CheckIncrementalLoading();
	}

	object? LoadingSource()
	{
		var source = Items.SourceObject;
		return source is ISupportIncrementalLoading { HasMoreItems: true } or ICollectionView { HasMoreItems: true }
			? source : null;
	}

	/// <summary>Loads more when the end of the list is within the threshold of the view (or the list is short).</summary>
	void CheckIncrementalLoading()
	{
		HookIncrementalLoading();
		if (_loadingMore || IncrementalLoadingTrigger != IncrementalLoadingTrigger.Edge || LoadingSource() == null)
			return;
		var scroll = (WpfC.ScrollViewer)Peer;
		double viewport = scroll.ViewportHeight > 0 ? scroll.ViewportHeight : scroll.ActualHeight;
		if (!Peer.IsLoaded || viewport <= 0)
			return;
		if (_awaitingLayout && scroll.ExtentHeight == _extentBeforeLoad)
			return;
		_awaitingLayout = false;
		double remaining = scroll.ExtentHeight - scroll.VerticalOffset - viewport;
		if (remaining > IncrementalLoadingThreshold * viewport + 1)
			return;
		_ = LoadMore();
	}

	// The extent read right after a load is from before the new items are laid out: wait for it to change (the scroll
	// viewer reports it), and give up after a second so that a load that does not change the extent cannot stall.
	bool _awaitingLayout;
	double _extentBeforeLoad;

	void AwaitLayoutAfterLoad(double extent)
	{
		_awaitingLayout = true;
		_extentBeforeLoad = extent;
		var timer = new Wpf.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
		timer.Tick += (s, e) =>
		{
			timer.Stop();
			_awaitingLayout = false;
			CheckIncrementalLoading();
		};
		timer.Start();
	}

	async Task<LoadMoreItemsResult> LoadMore()
	{
		var source = LoadingSource();
		if (source == null || _loadingMore)
			return new LoadMoreItemsResult(0);
		var scroll = (WpfC.ScrollViewer)Peer;
		double perItem = Items.Count > 0 && scroll.ExtentHeight > 0 ? scroll.ExtentHeight / Items.Count : 40;
		double view = scroll.ViewportHeight > 0 ? scroll.ViewportHeight : scroll.ActualHeight;
		double perPage = view > 0 ? view / Math.Max(1, perItem) : 10;
		uint count = (uint)Math.Max(1, Math.Ceiling(DataFetchSize * perPage));
		int countBefore = Items.Count;
		_loadingMore = true;
		try
		{
			var operation = source is ISupportIncrementalLoading incremental
				? incremental.LoadMoreItemsAsync(count)
				: ((ICollectionView)source).LoadMoreItemsAsync(count);
			return await operation.AsTask();
		}
		finally
		{
			_loadingMore = false;
			if (Items.Count > countBefore)
				AwaitLayoutAfterLoad(scroll.ExtentHeight);
			_ = Peer.Dispatcher.BeginInvoke(new Action(CheckIncrementalLoading), Wpf.Threading.DispatcherPriority.ApplicationIdle);
		}
	}
}
