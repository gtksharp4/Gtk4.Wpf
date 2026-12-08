using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation.Peers;

public class AppBarButtonAutomationPeer : ButtonAutomationPeer, IExpandCollapseProvider
{
	readonly NativeProviders.FlyoutExpand _expand;

	public AppBarButtonAutomationPeer(AppBarButton owner) : base(owner)
	{
		_expand = new NativeProviders.FlyoutExpand(owner, () => owner.Flyout);
	}

	protected override string GetClassNameCore() => nameof(AppBarButton);

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ExpandCollapse
			? (_expand.HasFlyout ? this : null) : base.GetPatternCore(patternInterface);

	internal override string ContentName() =>
		((AppBarButton)Owner).Label is { Length: > 0 } label ? label : base.ContentName();
}

public class AppBarToggleButtonAutomationPeer : ToggleButtonAutomationPeer
{
	public AppBarToggleButtonAutomationPeer(AppBarToggleButton owner) : base(owner)
	{
	}

	protected override string GetClassNameCore() => nameof(AppBarToggleButton);

	internal override string ContentName() =>
		((AppBarToggleButton)Owner).Label is { Length: > 0 } label ? label : base.ContentName();
}

/// <summary>A button that opens its flyout: it can be invoked and expanded.</summary>
public class DropDownButtonAutomationPeer : ButtonAutomationPeer, IExpandCollapseProvider
{
	readonly NativeProviders.FlyoutExpand _expand;

	public DropDownButtonAutomationPeer(DropDownButton owner) : base(owner)
	{
		_expand = new NativeProviders.FlyoutExpand(owner, () => owner.Flyout);
	}

	protected override string GetClassNameCore() => nameof(DropDownButton);

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ExpandCollapse
			? (_expand.HasFlyout ? this : null) : base.GetPatternCore(patternInterface);
}

public class RepeatButtonAutomationPeer : ButtonBaseAutomationPeer, IInvokeProvider
{
	public RepeatButtonAutomationPeer(RepeatButton owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

	protected override string GetClassNameCore() => nameof(RepeatButton);

	public void Invoke() => Provider<IInvokeProvider>(PatternInterface.Invoke).Invoke();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

/// <summary>A split button: invoking presses the primary part, expanding opens the flyout of the secondary part.</summary>
public class SplitButtonAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider, IExpandCollapseProvider
{
	readonly NativeProviders.FlyoutExpand _expand;

	public SplitButtonAutomationPeer(SplitButton owner) : base(owner)
	{
		_expand = new NativeProviders.FlyoutExpand(owner, () => owner.Flyout);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.SplitButton;

	protected override string GetClassNameCore() => nameof(SplitButton);

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	public void Invoke()
	{
		NativeProviders.RequireEnabled(Owner);
		var primary = ((SplitButton)Owner).Primary;
		((IInvokeProvider)(CreatePeerForElement(primary).GetPattern(PatternInterface.Invoke)
			?? throw new global::System.NotSupportedException("The primary part cannot be invoked."))).Invoke();
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.Invoke => this,
		PatternInterface.ExpandCollapse => _expand.HasFlyout ? this : null,
		_ => base.GetPatternCore(patternInterface),
	};

	internal override string ContentName() => PeerText.Of(((SplitButton)Owner).Content);
}

/// <summary>A split button whose primary part toggles: it adds the Toggle pattern.</summary>
public class ToggleSplitButtonAutomationPeer : FrameworkElementAutomationPeer, IToggleProvider, IExpandCollapseProvider
{
	readonly NativeProviders.FlyoutExpand _expand;

	public ToggleSplitButtonAutomationPeer(ToggleSplitButton owner) : base(owner)
	{
		_expand = new NativeProviders.FlyoutExpand(owner, () => owner.Flyout);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.SplitButton;

	protected override string GetClassNameCore() => nameof(ToggleSplitButton);

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public ToggleState ToggleState => ((ToggleSplitButton)Owner).IsChecked ? ToggleState.On : ToggleState.Off;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	public void Toggle()
	{
		NativeProviders.RequireEnabled(Owner);
		((ToggleButton)((ToggleSplitButton)Owner).Primary).Toggle();
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.Toggle => this,
		PatternInterface.ExpandCollapse => _expand.HasFlyout ? this : null,
		_ => base.GetPatternCore(patternInterface),
	};

	internal override string ContentName() => PeerText.Of(((ToggleSplitButton)Owner).Content);
}

public class ThumbAutomationPeer : FrameworkElementAutomationPeer
{
	public ThumbAutomationPeer(Thumb owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Thumb;

	protected override string GetClassNameCore() => nameof(Thumb);
}

public class ScrollBarAutomationPeer : RangeBaseAutomationPeer
{
	readonly NativeProviders.OwnerRange _range;

	public ScrollBarAutomationPeer(ScrollBar owner) : base(owner)
	{
		_range = new NativeProviders.OwnerRange(owner);
	}

	internal override IRangeValueProvider Range => _range;

	internal override bool SupportsRange => true;

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ScrollBar;

	protected override string GetClassNameCore() => nameof(ScrollBar);

	protected override AutomationOrientation GetOrientationCore() =>
		((ScrollBar)Owner).Orientation == Orientation.Horizontal
			? AutomationOrientation.Horizontal : AutomationOrientation.Vertical;
}

public class ProgressRingAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
	readonly NativeProviders.RingRange _range;

	public ProgressRingAutomationPeer(ProgressRing owner) : base(owner)
	{
		_range = new NativeProviders.RingRange(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;

	protected override string GetClassNameCore() => nameof(ProgressRing);

	public bool IsReadOnly => _range.IsReadOnly;

	public double LargeChange => _range.LargeChange;

	public double Maximum => _range.Maximum;

	public double Minimum => _range.Minimum;

	public double SmallChange => _range.SmallChange;

	public double Value => _range.Value;

	public void SetValue(double value) => _range.SetValue(value);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.RangeValue && !((ProgressRing)Owner).IsIndeterminate
			? this : base.GetPatternCore(patternInterface);
}
