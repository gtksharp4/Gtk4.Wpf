using System;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// Focus on opening, the keyboard accelerators of the open flyout, and the properties that are stored only (see
/// each).
/// </summary>
public partial class FlyoutBase
{
	public static DependencyProperty AllowFocusOnInteractionProperty { get; } = DependencyProperty.Register(
		nameof(AllowFocusOnInteraction), typeof(bool), typeof(FlyoutBase), new PropertyMetadata(true));

	public static DependencyProperty AllowFocusWhenDisabledProperty { get; } = DependencyProperty.Register(
		nameof(AllowFocusWhenDisabled), typeof(bool), typeof(FlyoutBase), new PropertyMetadata(false));

	public static DependencyProperty AreOpenCloseAnimationsEnabledProperty { get; } = DependencyProperty.Register(
		nameof(AreOpenCloseAnimationsEnabled), typeof(bool), typeof(FlyoutBase), new PropertyMetadata(true));

	public static DependencyProperty ElementSoundModeProperty { get; } = DependencyProperty.Register(
		nameof(ElementSoundMode), typeof(ElementSoundMode), typeof(FlyoutBase),
		new PropertyMetadata(ElementSoundMode.Default));

	public static DependencyProperty InputDevicePrefersPrimaryCommandsProperty { get; } = DependencyProperty.Register(
		nameof(InputDevicePrefersPrimaryCommands), typeof(bool), typeof(FlyoutBase), new PropertyMetadata(false));

	public static DependencyProperty OverlayInputPassThroughElementProperty { get; } = DependencyProperty.Register(
		nameof(OverlayInputPassThroughElement), typeof(DependencyObject), typeof(FlyoutBase),
		new PropertyMetadata(null!));

	public static DependencyProperty ShouldConstrainToRootBoundsProperty { get; } = DependencyProperty.Register(
		nameof(ShouldConstrainToRootBounds), typeof(bool), typeof(FlyoutBase), new PropertyMetadata(true));

#if !GTK4_UWP
	public static DependencyProperty SystemBackdropProperty { get; } = DependencyProperty.Register(
		nameof(SystemBackdrop), typeof(SystemBackdrop), typeof(FlyoutBase), new PropertyMetadata(null!));
#endif

	/// <summary>
	/// Whether the flyout takes keyboard focus when it opens as a light-dismiss overlay (the default). False leaves the
	/// focus where it was.
	/// </summary>
	public bool AllowFocusOnInteraction
	{
		get => (bool)GetValue(AllowFocusOnInteractionProperty);
		set => SetValue(AllowFocusOnInteractionProperty, value);
	}

	/// <summary>Stored: the engine does not move focus into a flyout for a disabled target either way.</summary>
	public bool AllowFocusWhenDisabled
	{
		get => (bool)GetValue(AllowFocusWhenDisabledProperty);
		set => SetValue(AllowFocusWhenDisabledProperty, value);
	}

	/// <summary>Stored: the layer plays no open or close animation for a flyout, whatever the value.</summary>
	public bool AreOpenCloseAnimationsEnabled
	{
		get => (bool)GetValue(AreOpenCloseAnimationsEnabledProperty);
		set => SetValue(AreOpenCloseAnimationsEnabledProperty, value);
	}

	/// <summary>Stored: the layer has no audio output (see <c>ElementSoundPlayer</c>).</summary>
	public ElementSoundMode ElementSoundMode
	{
		get => (ElementSoundMode)GetValue(ElementSoundModeProperty);
		set => SetValue(ElementSoundModeProperty, value);
	}

	/// <summary>
	/// Whether the input device that opened the flyout prefers the primary commands of a command bar flyout (touch
	/// does). The layer reads no touch input, so this is false.
	/// </summary>
	public bool InputDevicePrefersPrimaryCommands => (bool)GetValue(InputDevicePrefersPrimaryCommandsProperty);

	internal override bool TryGetComputed(DependencyProperty dp, out object? value)
	{
		value = false;
		return dp == InputDevicePrefersPrimaryCommandsProperty;
	}

	/// <summary>
	/// Stored: the light-dismiss layer of a flyout swallows the press that dismisses it, also over this element.
	/// </summary>
	public DependencyObject OverlayInputPassThroughElement
	{
		get => (DependencyObject)GetValue(OverlayInputPassThroughElementProperty);
		set => SetValue(OverlayInputPassThroughElementProperty, value);
	}

	/// <summary>
	/// Stored: a flyout is an overlay inside the window, so it is always constrained to the window's bounds
	/// (<see cref="IsConstrainedToRootBounds"/> is true whatever this says).
	/// </summary>
	public bool ShouldConstrainToRootBounds
	{
		get => (bool)GetValue(ShouldConstrainToRootBoundsProperty);
		set => SetValue(ShouldConstrainToRootBoundsProperty, value);
	}

	/// <summary>Always true: see <see cref="ShouldConstrainToRootBounds"/>.</summary>
	public bool IsConstrainedToRootBounds => true;

#if !GTK4_UWP
	/// <summary>Stored: the flyout surface keeps its theme fill; a flyout has no composition backdrop on GTK.</summary>
	public SystemBackdrop SystemBackdrop
	{
		get => (SystemBackdrop)GetValue(SystemBackdropProperty);
		set => SetValue(SystemBackdropProperty, value);
	}
#endif

	/// <summary>
	/// Runs the first enabled keyboard accelerator in the content of the open flyout that matches the key and
	/// modifiers, and marks <paramref name="args"/> handled when one ran. Does nothing while the flyout is closed.
	/// </summary>
	public void TryInvokeKeyboardAccelerator(ProcessKeyboardAcceleratorEventArgs args)
	{
		if (args == null) throw new ArgumentNullException(nameof(args));
		if (args.Handled || _presenter == null)
			return;
		if (UIElement.ProcessAccelerators(
			_presenter, args.Key, args.Modifiers, FocusManager.GetFocusedElement() as UIElement))
			args.Handled = true;
	}
}
