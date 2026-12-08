using Microsoft.UI.Xaml.Input;
using global::Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The access key, key tip and accelerator placement properties and the access key events; see
/// <see cref="AccessKeyManager"/> for how display mode finds and invokes the elements. The KeyTip* properties place
/// and offset the key tip the layer draws; the KeyboardAcceleratorPlacement* properties are stored for the app: the
/// layer draws no accelerator text of its own on a plain element.
/// </summary>
public partial class UIElement
{
	TypedEventHandler<UIElement, AccessKeyDisplayRequestedEventArgs>? _accessKeyDisplayRequested;
	TypedEventHandler<UIElement, AccessKeyDisplayDismissedEventArgs>? _accessKeyDisplayDismissed;
	TypedEventHandler<UIElement, AccessKeyInvokedEventArgs>? _accessKeyInvoked;

	public static DependencyProperty AccessKeyProperty { get; } = DependencyProperty.Register(
		nameof(AccessKey), typeof(string), typeof(UIElement), new PropertyMetadata(string.Empty));

	public static DependencyProperty AccessKeyScopeOwnerProperty { get; } = DependencyProperty.Register(
		nameof(AccessKeyScopeOwner), typeof(DependencyObject), typeof(UIElement), new PropertyMetadata(null!));

	public static DependencyProperty ExitDisplayModeOnAccessKeyInvokedProperty { get; } = DependencyProperty.Register(
		nameof(ExitDisplayModeOnAccessKeyInvoked), typeof(bool), typeof(UIElement), new PropertyMetadata(true));

	public static DependencyProperty IsAccessKeyScopeProperty { get; } = DependencyProperty.Register(
		nameof(IsAccessKeyScope), typeof(bool), typeof(UIElement), new PropertyMetadata(false));

	public static DependencyProperty KeyTipHorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(KeyTipHorizontalOffset), typeof(double), typeof(UIElement), new PropertyMetadata(0.0));

	public static DependencyProperty KeyTipPlacementModeProperty { get; } = DependencyProperty.Register(
		nameof(KeyTipPlacementMode), typeof(KeyTipPlacementMode), typeof(UIElement),
		new PropertyMetadata(KeyTipPlacementMode.Auto));

	public static DependencyProperty KeyTipTargetProperty { get; } = DependencyProperty.Register(
		nameof(KeyTipTarget), typeof(DependencyObject), typeof(UIElement), new PropertyMetadata(null!));

	public static DependencyProperty KeyTipVerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(KeyTipVerticalOffset), typeof(double), typeof(UIElement), new PropertyMetadata(0.0));

	public static DependencyProperty KeyboardAcceleratorPlacementModeProperty { get; } = DependencyProperty.Register(
		nameof(KeyboardAcceleratorPlacementMode), typeof(KeyboardAcceleratorPlacementMode), typeof(UIElement),
		new PropertyMetadata(KeyboardAcceleratorPlacementMode.Auto));

	public static DependencyProperty KeyboardAcceleratorPlacementTargetProperty { get; } = DependencyProperty.Register(
		nameof(KeyboardAcceleratorPlacementTarget), typeof(DependencyObject), typeof(UIElement), new PropertyMetadata(null!));

	/// <summary>The characters that invoke the element in access key display mode (case does not matter).</summary>
	public string AccessKey
	{
		get => (string)GetValue(AccessKeyProperty);
		set => SetValue(AccessKeyProperty, value);
	}

	/// <summary>An element that provides the access key scope for this one, wherever this one is in the tree.</summary>
	public DependencyObject AccessKeyScopeOwner
	{
		get => (DependencyObject)GetValue(AccessKeyScopeOwnerProperty);
		set => SetValue(AccessKeyScopeOwnerProperty, value);
	}

	/// <summary>Whether invoking the element leaves display mode; true is the default.</summary>
	public bool ExitDisplayModeOnAccessKeyInvoked
	{
		get => (bool)GetValue(ExitDisplayModeOnAccessKeyInvokedProperty);
		set => SetValue(ExitDisplayModeOnAccessKeyInvokedProperty, value);
	}

	/// <summary>Whether the access keys of the descendants form their own scope, entered by invoking this element.</summary>
	public bool IsAccessKeyScope
	{
		get => (bool)GetValue(IsAccessKeyScopeProperty);
		set => SetValue(IsAccessKeyScopeProperty, value);
	}

	public double KeyTipHorizontalOffset
	{
		get => (double)GetValue(KeyTipHorizontalOffsetProperty);
		set => SetValue(KeyTipHorizontalOffsetProperty, value);
	}

	public KeyTipPlacementMode KeyTipPlacementMode
	{
		get => (KeyTipPlacementMode)GetValue(KeyTipPlacementModeProperty);
		set => SetValue(KeyTipPlacementModeProperty, value);
	}

	public DependencyObject KeyTipTarget
	{
		get => (DependencyObject)GetValue(KeyTipTargetProperty);
		set => SetValue(KeyTipTargetProperty, value);
	}

	public double KeyTipVerticalOffset
	{
		get => (double)GetValue(KeyTipVerticalOffsetProperty);
		set => SetValue(KeyTipVerticalOffsetProperty, value);
	}

	public KeyboardAcceleratorPlacementMode KeyboardAcceleratorPlacementMode
	{
		get => (KeyboardAcceleratorPlacementMode)GetValue(KeyboardAcceleratorPlacementModeProperty);
		set => SetValue(KeyboardAcceleratorPlacementModeProperty, value);
	}

	public DependencyObject KeyboardAcceleratorPlacementTarget
	{
		get => (DependencyObject)GetValue(KeyboardAcceleratorPlacementTargetProperty);
		set => SetValue(KeyboardAcceleratorPlacementTargetProperty, value);
	}

	/// <summary>Raised when display mode starts or narrows to this element: show its key tip.</summary>
	public event TypedEventHandler<UIElement, AccessKeyDisplayRequestedEventArgs> AccessKeyDisplayRequested
	{
		add => _accessKeyDisplayRequested += value;
		remove => _accessKeyDisplayRequested -= value;
	}

	/// <summary>Raised when the key tip of this element is to be hidden.</summary>
	public event TypedEventHandler<UIElement, AccessKeyDisplayDismissedEventArgs> AccessKeyDisplayDismissed
	{
		add => _accessKeyDisplayDismissed += value;
		remove => _accessKeyDisplayDismissed -= value;
	}

	/// <summary>Raised when the access key of this element was typed.</summary>
	public event TypedEventHandler<UIElement, AccessKeyInvokedEventArgs> AccessKeyInvoked
	{
		add => _accessKeyInvoked += value;
		remove => _accessKeyInvoked -= value;
	}

	internal void RaiseAccessKeyDisplayRequested(string pressedKeys) =>
		_accessKeyDisplayRequested?.Invoke(this, new AccessKeyDisplayRequestedEventArgs(pressedKeys));

	internal void RaiseAccessKeyDisplayDismissed() =>
		_accessKeyDisplayDismissed?.Invoke(this, new AccessKeyDisplayDismissedEventArgs());

	internal void RaiseAccessKeyInvoked(AccessKeyInvokedEventArgs args) => _accessKeyInvoked?.Invoke(this, args);

	/// <summary>
	/// What an access key does when no handler took it: a button clicks, a toggle toggles, and a control that can
	/// take focus takes it.
	/// </summary>
	internal void InvokeAccessKeyDefault()
	{
		InvokeDefaultAction();
		if (Peer is not Wpf.Controls.Primitives.ButtonBase)
			Focus(FocusState.Keyboard);
	}
}
