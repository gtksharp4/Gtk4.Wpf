using Microsoft.UI.Input;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A grid that hosts content drawn by DirectX through a swap chain. The layer has no DirectX: no swap chain can be set,
/// so the panel only lays out its children like a <see cref="Grid"/>. <see cref="CompositionScaleX"/> and
/// <see cref="CompositionScaleY"/> follow the rasterization scale of the window it is in, and CompositionScaleChanged is
/// raised when that changes.
/// </summary>
public class SwapChainPanel : Grid
{
	TypedEventHandler<SwapChainPanel, object>? _scaleChanged;
	XamlRoot? _subscribedRoot;

	public SwapChainPanel()
	{
		Loaded += (s, e) => OnAttached();
		Unloaded += (s, e) => OnDetached();
	}

	public static DependencyProperty CompositionScaleXProperty { get; } = DependencyProperty.Register(
		nameof(CompositionScaleX), typeof(float), typeof(SwapChainPanel), new PropertyMetadata(1f));

	public static DependencyProperty CompositionScaleYProperty { get; } = DependencyProperty.Register(
		nameof(CompositionScaleY), typeof(float), typeof(SwapChainPanel), new PropertyMetadata(1f));

	public float CompositionScaleX => (float)GetValue(CompositionScaleXProperty);

	public float CompositionScaleY => (float)GetValue(CompositionScaleYProperty);

	public event TypedEventHandler<SwapChainPanel, object> CompositionScaleChanged
	{
		add => _scaleChanged += value;
		remove => _scaleChanged -= value;
	}

	/// <summary>
	/// The pointer source of the window the panel is in. The layer has no input thread of its own for the panel, so the
	/// source reports every pointer of the window and <paramref name="deviceKinds"/> is not applied.
	/// </summary>
	public InputPointerSource CreateCoreIndependentInputSource(InputPointerSourceDeviceKinds deviceKinds)
	{
		var root = XamlRoot ?? throw new global::System.InvalidOperationException("The panel is not in a window.");
		return InputPointerSource.GetForIsland(root.ContentIsland);
	}

	void OnAttached()
	{
		OnDetached();
		if (XamlRoot is { } root)
		{
			_subscribedRoot = root;
			root.Changed += OnRootChanged;
			UpdateScale(root);
		}
	}

	void OnDetached()
	{
		if (_subscribedRoot != null)
			_subscribedRoot.Changed -= OnRootChanged;
		_subscribedRoot = null;
	}

	void OnRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => UpdateScale(sender);

	void UpdateScale(XamlRoot root)
	{
		float scale = (float)root.RasterizationScale;
		if (scale == CompositionScaleX && scale == CompositionScaleY)
			return;
		SetValue(CompositionScaleXProperty, scale);
		SetValue(CompositionScaleYProperty, scale);
		_scaleChanged?.Invoke(this, this);
	}
}

/// <summary>The legacy form of <see cref="SwapChainPanel"/>, the background of a page; see there.</summary>
public class SwapChainBackgroundPanel : Grid
{
	public SwapChainBackgroundPanel()
	{
	}
}
