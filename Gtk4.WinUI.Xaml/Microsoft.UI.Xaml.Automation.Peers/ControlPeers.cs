using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation.Peers;

public class ButtonBaseAutomationPeer : FrameworkElementAutomationPeer
{
	protected ButtonBaseAutomationPeer(ButtonBase owner) : base(owner)
	{
	}
}

public class ButtonAutomationPeer : ButtonBaseAutomationPeer, IInvokeProvider
{
	public ButtonAutomationPeer(Button owner) : base(owner)
	{
	}

	public void Invoke() => Provider<IInvokeProvider>(PatternInterface.Invoke).Invoke();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class HyperlinkButtonAutomationPeer : ButtonBaseAutomationPeer, IInvokeProvider
{
	public HyperlinkButtonAutomationPeer(HyperlinkButton owner) : base(owner)
	{
	}

	public void Invoke() => Provider<IInvokeProvider>(PatternInterface.Invoke).Invoke();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class ToggleButtonAutomationPeer : ButtonBaseAutomationPeer, IToggleProvider
{
	public ToggleButtonAutomationPeer(ToggleButton owner) : base(owner)
	{
	}

	public ToggleState ToggleState => Provider<IToggleProvider>(PatternInterface.Toggle).ToggleState;

	public void Toggle() => Provider<IToggleProvider>(PatternInterface.Toggle).Toggle();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Toggle ? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class CheckBoxAutomationPeer : ToggleButtonAutomationPeer
{
	public CheckBoxAutomationPeer(CheckBox owner) : base(owner)
	{
	}
}

public class RadioButtonAutomationPeer : ToggleButtonAutomationPeer, ISelectionItemProvider
{
	public RadioButtonAutomationPeer(RadioButton owner) : base(owner)
	{
	}

	public bool IsSelected => Provider<ISelectionItemProvider>(PatternInterface.SelectionItem).IsSelected;

	public IRawElementProviderSimple SelectionContainer =>
		Provider<ISelectionItemProvider>(PatternInterface.SelectionItem).SelectionContainer;

	public void AddToSelection() => Provider<ISelectionItemProvider>(PatternInterface.SelectionItem).AddToSelection();

	public void RemoveFromSelection() =>
		Provider<ISelectionItemProvider>(PatternInterface.SelectionItem).RemoveFromSelection();

	public void Select() => Provider<ISelectionItemProvider>(PatternInterface.SelectionItem).Select();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.SelectionItem
			? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class ToggleSwitchAutomationPeer : FrameworkElementAutomationPeer, IToggleProvider
{
	public ToggleSwitchAutomationPeer(ToggleSwitch owner) : base(owner)
	{
	}

	public ToggleState ToggleState => Provider<IToggleProvider>(PatternInterface.Toggle).ToggleState;

	public void Toggle() => Provider<IToggleProvider>(PatternInterface.Toggle).Toggle();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Toggle ? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class TextBoxAutomationPeer : FrameworkElementAutomationPeer
{
	public TextBoxAutomationPeer(TextBox owner) : base(owner)
	{
	}
}

public class TextBlockAutomationPeer : FrameworkElementAutomationPeer
{
	public TextBlockAutomationPeer(TextBlock owner) : base(owner)
	{
	}
}

public class RangeBaseAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
	public RangeBaseAutomationPeer(RangeBase owner) : base(owner)
	{
	}

	public bool IsReadOnly => Provider<IRangeValueProvider>(PatternInterface.RangeValue).IsReadOnly;

	public double LargeChange => Provider<IRangeValueProvider>(PatternInterface.RangeValue).LargeChange;

	public double Maximum => Provider<IRangeValueProvider>(PatternInterface.RangeValue).Maximum;

	public double Minimum => Provider<IRangeValueProvider>(PatternInterface.RangeValue).Minimum;

	public double SmallChange => Provider<IRangeValueProvider>(PatternInterface.RangeValue).SmallChange;

	public double Value => Provider<IRangeValueProvider>(PatternInterface.RangeValue).Value;

	public void SetValue(double value) => Provider<IRangeValueProvider>(PatternInterface.RangeValue).SetValue(value);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.RangeValue
			? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class SliderAutomationPeer : RangeBaseAutomationPeer
{
	public SliderAutomationPeer(Slider owner) : base(owner)
	{
	}
}

public class ProgressBarAutomationPeer : RangeBaseAutomationPeer
{
	public ProgressBarAutomationPeer(ProgressBar owner) : base(owner)
	{
	}
}

public class ExpanderAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider
{
	public ExpanderAutomationPeer(Expander owner) : base(owner)
	{
	}

	public ExpandCollapseState ExpandCollapseState =>
		Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).ExpandCollapseState;

	public void Collapse() => Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).Collapse();

	public void Expand() => Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).Expand();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ExpandCollapse
			? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class ScrollViewerAutomationPeer : FrameworkElementAutomationPeer, IScrollProvider
{
	public ScrollViewerAutomationPeer(ScrollViewer owner) : base(owner)
	{
	}

	public double HorizontalScrollPercent => Provider<IScrollProvider>(PatternInterface.Scroll).HorizontalScrollPercent;

	public double HorizontalViewSize => Provider<IScrollProvider>(PatternInterface.Scroll).HorizontalViewSize;

	public bool HorizontallyScrollable => Provider<IScrollProvider>(PatternInterface.Scroll).HorizontallyScrollable;

	public double VerticalScrollPercent => Provider<IScrollProvider>(PatternInterface.Scroll).VerticalScrollPercent;

	public double VerticalViewSize => Provider<IScrollProvider>(PatternInterface.Scroll).VerticalViewSize;

	public bool VerticallyScrollable => Provider<IScrollProvider>(PatternInterface.Scroll).VerticallyScrollable;

	public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) =>
		Provider<IScrollProvider>(PatternInterface.Scroll).Scroll(horizontalAmount, verticalAmount);

	public void SetScrollPercent(double horizontalPercent, double verticalPercent) =>
		Provider<IScrollProvider>(PatternInterface.Scroll).SetScrollPercent(horizontalPercent, verticalPercent);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Scroll
			? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}
