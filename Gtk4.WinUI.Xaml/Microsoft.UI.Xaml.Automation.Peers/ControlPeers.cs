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

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

	public void Invoke() => Provider<IInvokeProvider>(PatternInterface.Invoke).Invoke();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class HyperlinkButtonAutomationPeer : ButtonBaseAutomationPeer, IInvokeProvider
{
	public HyperlinkButtonAutomationPeer(HyperlinkButton owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Hyperlink;

	public void Invoke() => Provider<IInvokeProvider>(PatternInterface.Invoke).Invoke();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class ToggleButtonAutomationPeer : ButtonBaseAutomationPeer, IToggleProvider
{
	public ToggleButtonAutomationPeer(ToggleButton owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

	// A RadioButton peer is a toggle provider by type but exposes the SelectionItem pattern only: it answers from the
	// owner then.
	bool EngineToggles => Engine?.GetPattern(global::System.Windows.Automation.Peers.PatternInterface.Toggle) != null;

	public ToggleState ToggleState => EngineToggles
		? Provider<IToggleProvider>(PatternInterface.Toggle).ToggleState
		: ((ToggleButton)Owner).IsChecked switch
		{
			true => ToggleState.On,
			false => ToggleState.Off,
			_ => ToggleState.Indeterminate,
		};

	public void Toggle()
	{
		if (EngineToggles)
			Provider<IToggleProvider>(PatternInterface.Toggle).Toggle();
		else if (IsEnabled())
			((ToggleButton)Owner).Toggle();
		else
			throw new global::System.Windows.Automation.ElementNotEnabledException();
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Toggle ? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class CheckBoxAutomationPeer : ToggleButtonAutomationPeer
{
	public CheckBoxAutomationPeer(CheckBox owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.CheckBox;
}

public class RadioButtonAutomationPeer : ToggleButtonAutomationPeer, ISelectionItemProvider
{
	public RadioButtonAutomationPeer(RadioButton owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.RadioButton;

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


public class TextBoxAutomationPeer : FrameworkElementAutomationPeer
{
	public TextBoxAutomationPeer(TextBox owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;
}

public class TextBlockAutomationPeer : FrameworkElementAutomationPeer
{
	public TextBlockAutomationPeer(TextBlock owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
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

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
}

public class ProgressBarAutomationPeer : RangeBaseAutomationPeer
{
	public ProgressBarAutomationPeer(ProgressBar owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;
}



public class ToggleSwitchAutomationPeer : FrameworkElementAutomationPeer, IToggleProvider
{
	readonly NativeProviders.ToggleSwitchToggle _toggle;

	public ToggleSwitchAutomationPeer(ToggleSwitch owner) : base(owner)
	{
		_toggle = new NativeProviders.ToggleSwitchToggle(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

	public ToggleState ToggleState => _toggle.ToggleState;

	public void Toggle() => _toggle.Toggle();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Toggle ? this : base.GetPatternCore(patternInterface);
}

public class ExpanderAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider
{
	readonly NativeProviders.ExpanderExpand _expand;

	public ExpanderAutomationPeer(Expander owner) : base(owner)
	{
		_expand = new NativeProviders.ExpanderExpand(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ExpandCollapse ? this : base.GetPatternCore(patternInterface);
}

public class ScrollViewerAutomationPeer : FrameworkElementAutomationPeer, IScrollProvider
{
	readonly NativeProviders.ScrollViewerScroll _scroll;

	public ScrollViewerAutomationPeer(ScrollViewer owner) : base(owner)
	{
		_scroll = new NativeProviders.ScrollViewerScroll(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

	public double HorizontalScrollPercent => _scroll.HorizontalScrollPercent;

	public double HorizontalViewSize => _scroll.HorizontalViewSize;

	public bool HorizontallyScrollable => _scroll.HorizontallyScrollable;

	public double VerticalScrollPercent => _scroll.VerticalScrollPercent;

	public double VerticalViewSize => _scroll.VerticalViewSize;

	public bool VerticallyScrollable => _scroll.VerticallyScrollable;

	public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) =>
		_scroll.Scroll(horizontalAmount, verticalAmount);

	public void SetScrollPercent(double horizontalPercent, double verticalPercent) =>
		_scroll.SetScrollPercent(horizontalPercent, verticalPercent);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Scroll ? this : base.GetPatternCore(patternInterface);
}
