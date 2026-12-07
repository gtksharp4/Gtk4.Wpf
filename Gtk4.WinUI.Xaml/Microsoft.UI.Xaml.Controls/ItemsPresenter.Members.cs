using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The snap points of the items panel, passed on from the panel when it reports them (a StackPanel, an
/// OrientedVirtualizingPanel...) and moved by the room the header takes above it; a panel that reports none gives none.
/// HeaderTransitions and FooterTransitions are played for the header and the footer when they appear on a loaded presenter.
/// </summary>
public sealed partial class ItemsPresenter : IScrollSnapPointsInfo
{
	EventHandler<object>? _horizontalSnapPointsChanged;
	EventHandler<object>? _verticalSnapPointsChanged;
	IScrollSnapPointsInfo? _hooked;

	public static DependencyProperty HeaderTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTransitions), typeof(TransitionCollection), typeof(ItemsPresenter), new PropertyMetadata(null!));

	public static DependencyProperty FooterTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(FooterTransitions), typeof(TransitionCollection), typeof(ItemsPresenter), new PropertyMetadata(null!));

	public TransitionCollection HeaderTransitions
	{
		get => (TransitionCollection)GetValue(HeaderTransitionsProperty);
		set => SetValue(HeaderTransitionsProperty, value);
	}

	public TransitionCollection FooterTransitions
	{
		get => (TransitionCollection)GetValue(FooterTransitionsProperty);
		set => SetValue(FooterTransitionsProperty, value);
	}

	public bool AreHorizontalSnapPointsRegular => (_panel as IScrollSnapPointsInfo)?.AreHorizontalSnapPointsRegular ?? false;

	public bool AreVerticalSnapPointsRegular => (_panel as IScrollSnapPointsInfo)?.AreVerticalSnapPointsRegular ?? false;

	public event EventHandler<object> HorizontalSnapPointsChanged
	{
		add => _horizontalSnapPointsChanged += value;
		remove => _horizontalSnapPointsChanged -= value;
	}

	public event EventHandler<object> VerticalSnapPointsChanged
	{
		add => _verticalSnapPointsChanged += value;
		remove => _verticalSnapPointsChanged -= value;
	}

	// The header sits above the panel, so the vertical snap points move down by its height.
	float HeaderShift(Orientation orientation) =>
		orientation == Orientation.Vertical && _headerHost != null ? (float)_headerHost.Peer.ActualHeight : 0;

	public IReadOnlyList<float> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment)
	{
		var points = new List<float>();
		if (_panel is not IScrollSnapPointsInfo info)
			return points;
		float shift = HeaderShift(orientation);
		foreach (float p in info.GetIrregularSnapPoints(orientation, alignment))
			points.Add(p + shift);
		return points;
	}

	public float GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out float offset)
	{
		offset = 0;
		if (_panel is not IScrollSnapPointsInfo info)
			return 0;
		float interval = info.GetRegularSnapPoints(orientation, alignment, out offset);
		if (interval > 0)
			offset += HeaderShift(orientation);
		return interval;
	}

	void HookPanelSnapPoints()
	{
		_hooked = _panel as IScrollSnapPointsInfo;
		if (_hooked == null)
			return;
		_hooked.HorizontalSnapPointsChanged += OnPanelHorizontalChanged;
		_hooked.VerticalSnapPointsChanged += OnPanelVerticalChanged;
		_horizontalSnapPointsChanged?.Invoke(this, null!);
		_verticalSnapPointsChanged?.Invoke(this, null!);
	}

	void UnhookPanelSnapPoints()
	{
		if (_hooked == null)
			return;
		_hooked.HorizontalSnapPointsChanged -= OnPanelHorizontalChanged;
		_hooked.VerticalSnapPointsChanged -= OnPanelVerticalChanged;
		_hooked = null;
	}

	void OnPanelHorizontalChanged(object? sender, object e) => _horizontalSnapPointsChanged?.Invoke(this, null!);

	void OnPanelVerticalChanged(object? sender, object e) => _verticalSnapPointsChanged?.Invoke(this, null!);

	void PlayTransitions(ContentPresenter host, bool header) =>
		ThemeTransitionPlayer.OnContentChanged(host, header ? HeaderTransitions : FooterTransitions);
}
