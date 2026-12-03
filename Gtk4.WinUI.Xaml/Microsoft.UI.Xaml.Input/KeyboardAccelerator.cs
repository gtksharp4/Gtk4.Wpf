using System;
using Windows.Foundation;
using Windows.System;

namespace Microsoft.UI.Xaml.Input;

/// <summary>A key combination that invokes an element: the element's default action, or its Invoked handlers.</summary>
public class KeyboardAccelerator : DependencyObject
{
	public KeyboardAccelerator()
	{
	}

	public static DependencyProperty IsEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsEnabled), typeof(bool), typeof(KeyboardAccelerator), new PropertyMetadata(true));

	public static DependencyProperty KeyProperty { get; } = DependencyProperty.Register(
		nameof(Key), typeof(VirtualKey), typeof(KeyboardAccelerator), new PropertyMetadata(VirtualKey.None));

	public static DependencyProperty ModifiersProperty { get; } = DependencyProperty.Register(
		nameof(Modifiers), typeof(VirtualKeyModifiers), typeof(KeyboardAccelerator),
		new PropertyMetadata(VirtualKeyModifiers.None));

	public static DependencyProperty ScopeOwnerProperty { get; } = DependencyProperty.Register(
		nameof(ScopeOwner), typeof(DependencyObject), typeof(KeyboardAccelerator), new PropertyMetadata(null!));

	public bool IsEnabled
	{
		get => (bool)GetValue(IsEnabledProperty);
		set => SetValue(IsEnabledProperty, value);
	}

	public VirtualKey Key
	{
		get => (VirtualKey)GetValue(KeyProperty);
		set => SetValue(KeyProperty, value);
	}

	public VirtualKeyModifiers Modifiers
	{
		get => (VirtualKeyModifiers)GetValue(ModifiersProperty);
		set => SetValue(ModifiersProperty, value);
	}

	public DependencyObject ScopeOwner
	{
		get => (DependencyObject)GetValue(ScopeOwnerProperty);
		set => SetValue(ScopeOwnerProperty, value);
	}

	public event TypedEventHandler<KeyboardAccelerator, KeyboardAcceleratorInvokedEventArgs>? Invoked;

	internal bool Matches(VirtualKey key, VirtualKeyModifiers modifiers) =>
		IsEnabled && Key != VirtualKey.None && Key == key && Modifiers == modifiers;

	internal void RaiseInvoked(KeyboardAcceleratorInvokedEventArgs args) => Invoked?.Invoke(this, args);
}

public sealed class KeyboardAcceleratorInvokedEventArgs
{
	internal KeyboardAcceleratorInvokedEventArgs(DependencyObject element, KeyboardAccelerator accelerator)
	{
		Element = element;
		KeyboardAccelerator = accelerator;
	}

	public DependencyObject Element { get; }

	public bool Handled { get; set; }

	public KeyboardAccelerator KeyboardAccelerator { get; }
}
