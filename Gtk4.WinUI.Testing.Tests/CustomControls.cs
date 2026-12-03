using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>A button whose peer overrides the name, id and class, like a custom control's would.</summary>
public sealed class FancyButton : Button
{
	protected override AutomationPeer OnCreateAutomationPeer() => new FancyButtonPeer(this);
}

public sealed class FancyButtonPeer : ButtonAutomationPeer
{
	public FancyButtonPeer(FancyButton owner) : base(owner)
	{
	}

	protected override string GetNameCore() => "Fancy " + base.GetNameCore();

	protected override string GetAutomationIdCore() => "fancy-" + base.GetAutomationIdCore();

	protected override string GetClassNameCore() => "FancyButtonClass";

	protected override string GetHelpTextCore() => "A fancy button";
}

/// <summary>A control with no engine counterpart for its pattern: the peer itself is the range provider.</summary>
public sealed class Gauge : Control
{
	public double Level { get; set; } = 25;

	protected override AutomationPeer OnCreateAutomationPeer() => new GaugePeer(this);
}

public sealed class GaugePeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
	readonly Gauge _gauge;

	public GaugePeer(Gauge owner) : base(owner) => _gauge = owner;

	public bool IsReadOnly => false;

	public double LargeChange => 10;

	public double Maximum => 100;

	public double Minimum => 0;

	public double SmallChange => 1;

	public double Value => _gauge.Level;

	public void SetValue(double value) => _gauge.Level = value;

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;

	protected override string GetNameCore() => "Gauge at " + _gauge.Level;

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.RangeValue ? this : base.GetPatternCore(patternInterface);
}

/// <summary>A window with the custom controls, for the peer tests.</summary>
public sealed class CustomWindow : Window
{
	public CustomWindow()
	{
		Title = "Custom";
		Fancy = new FancyButton { Name = "FancyOne", Content = "Go" };
		Meter = new Gauge { Name = "Meter" };
		Plain = new Button { Name = "PlainOne", Content = "Plain" };
		var stack = new StackPanel();
		stack.Children.Add(Fancy);
		stack.Children.Add(Meter);
		stack.Children.Add(Plain);
		Content = stack;
	}

	public FancyButton Fancy { get; }

	public Gauge Meter { get; }

	public Button Plain { get; }
}
