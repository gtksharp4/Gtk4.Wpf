using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A content control that owns a <see cref="RefreshVisualizer"/> and re-raises its refresh request. The pull
/// gesture is not implemented: a refresh is started with <see cref="RequestRefresh"/>. The visualizer is not shown
/// around the content (the layer has no template for it); it is available through <see cref="Visualizer"/>.
/// </summary>
public class RefreshContainer : ContentControl
{
	RefreshVisualizer _visualizer = null!;
	TypedEventHandler<RefreshContainer, RefreshRequestedEventArgs>? _refreshRequested;

	public RefreshContainer()
	{
		Visualizer = new RefreshVisualizer();
	}

	public static DependencyProperty PullDirectionProperty { get; } = DependencyProperty.Register(
		nameof(PullDirection), typeof(RefreshPullDirection), typeof(RefreshContainer),
		new PropertyMetadata(RefreshPullDirection.TopToBottom));

	public static DependencyProperty VisualizerProperty { get; } = DependencyProperty.Register(
		nameof(Visualizer), typeof(RefreshVisualizer), typeof(RefreshContainer), new PropertyMetadata(null!));

	/// <summary>Stored: there is no pull gesture.</summary>
	public RefreshPullDirection PullDirection
	{
		get => (RefreshPullDirection)GetValue(PullDirectionProperty);
		set => SetValue(PullDirectionProperty, value);
	}

	public RefreshVisualizer Visualizer
	{
		get => (RefreshVisualizer)GetValue(VisualizerProperty);
		set => SetValue(VisualizerProperty, value);
	}

	public event TypedEventHandler<RefreshContainer, RefreshRequestedEventArgs> RefreshRequested
	{
		add => _refreshRequested += value;
		remove => _refreshRequested -= value;
	}

	/// <summary>Starts a refresh through the visualizer; <see cref="RefreshRequested"/> is raised for it.</summary>
	public void RequestRefresh() => Visualizer?.RequestRefresh();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp != VisualizerProperty || ReferenceEquals(_visualizer, value))
			return;
		if (_visualizer != null)
			_visualizer.RefreshRequested -= OnVisualizerRefreshRequested;
		_visualizer = (RefreshVisualizer)value!;
		if (_visualizer != null)
			_visualizer.RefreshRequested += OnVisualizerRefreshRequested;
	}

	void OnVisualizerRefreshRequested(RefreshVisualizer sender, RefreshRequestedEventArgs args) =>
		_refreshRequested?.Invoke(this, args);
}
