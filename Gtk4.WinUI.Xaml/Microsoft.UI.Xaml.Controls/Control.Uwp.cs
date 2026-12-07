namespace Microsoft.UI.Xaml.Controls;

// UWP declares focus and tab navigation on Control. The shared engine implements them on UIElement (WinUI 3 declares
// them there); the mapped UIElement keeps them internal and Control exposes the UWP shape.
public partial class Control
{
	public static new DependencyProperty IsTabStopProperty => UIElement.IsTabStopProperty;

	public static new DependencyProperty TabIndexProperty => UIElement.TabIndexProperty;

	public static new DependencyProperty UseSystemFocusVisualsProperty => UIElement.UseSystemFocusVisualsProperty;

	public static new DependencyProperty XYFocusUpProperty => UIElement.XYFocusUpProperty;

	public static new DependencyProperty XYFocusDownProperty => UIElement.XYFocusDownProperty;

	public static new DependencyProperty XYFocusLeftProperty => UIElement.XYFocusLeftProperty;

	public static new DependencyProperty XYFocusRightProperty => UIElement.XYFocusRightProperty;

	public new bool IsTabStop
	{
		get => base.IsTabStop;
		set => base.IsTabStop = value;
	}

	public new bool UseSystemFocusVisuals
	{
		get => base.UseSystemFocusVisuals;
		set => base.UseSystemFocusVisuals = value;
	}

	public new int TabIndex
	{
		get => base.TabIndex;
		set => base.TabIndex = value;
	}

	public new DependencyObject XYFocusUp
	{
		get => base.XYFocusUp;
		set => base.XYFocusUp = value;
	}

	public new DependencyObject XYFocusDown
	{
		get => base.XYFocusDown;
		set => base.XYFocusDown = value;
	}

	public new DependencyObject XYFocusLeft
	{
		get => base.XYFocusLeft;
		set => base.XYFocusLeft = value;
	}

	public new DependencyObject XYFocusRight
	{
		get => base.XYFocusRight;
		set => base.XYFocusRight = value;
	}

	public new FocusState FocusState => base.FocusState;

	public new bool Focus(FocusState value) => base.Focus(value);
}
