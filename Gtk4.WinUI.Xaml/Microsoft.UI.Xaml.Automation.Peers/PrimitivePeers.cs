using System;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>The peer of a colour channel slider of a ColorPicker: a slider with the range of its channel.</summary>
public class ColorPickerSliderAutomationPeer : SliderAutomationPeer
{
	public ColorPickerSliderAutomationPeer(ColorPickerSlider owner) : base(owner)
	{
	}

	protected override string GetClassNameCore() => nameof(ColorPickerSlider);
}

/// <summary>The peer of the colour spectrum of a ColorPicker; WinUI reports it as a slider.</summary>
public class ColorSpectrumAutomationPeer : FrameworkElementAutomationPeer
{
	public ColorSpectrumAutomationPeer(ColorSpectrum owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;

	protected override string GetClassNameCore() => nameof(ColorSpectrum);
}

/// <summary>
/// The peer of a picker column. Selection is the item in the middle row; Scroll is vertical, a small step one item and a
/// large step one screen of rows, and its percent is the position of the selected item. The real peer's
/// <c>IItemContainerProvider</c> finds the data peers of the items.
/// </summary>
public sealed partial class LoopingSelectorAutomationPeer : FrameworkElementAutomationPeer, ISelectionProvider, IScrollProvider
{
	const double NoScroll = -1;

	internal LoopingSelectorAutomationPeer(LoopingSelector owner) : base(owner)
	{
	}

	LoopingSelector Selector => (LoopingSelector)Owner;

	int Count => Selector.Items?.Count ?? 0;

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;

	protected override string GetClassNameCore() => nameof(LoopingSelector);

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.Selection or PatternInterface.Scroll or PatternInterface.ItemContainer => this,
		_ => base.GetPatternCore(patternInterface),
	};

	public bool CanSelectMultiple => false;

	public bool IsSelectionRequired => true;

	public IRawElementProviderSimple[] GetSelection() =>
		LoopingSelectorItemAutomationPeer.SelectedRow(Selector) is { } row && NativeProviders.ProviderOf(row) is { } p
			? new[] { p } : Array.Empty<IRawElementProviderSimple>();

	public bool HorizontallyScrollable => false;

	public bool VerticallyScrollable => Count > 1;

	public double HorizontalScrollPercent => NoScroll;

	public double HorizontalViewSize => 100;

	public double VerticalScrollPercent =>
		Count > 1 && Selector.SelectedIndex >= 0 ? 100.0 * Selector.SelectedIndex / (Count - 1) : NoScroll;

	public double VerticalViewSize => Count > 0 ? Math.Min(100, 100.0 * Selector.Rows.Count / Count) : 100;

	public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
	{
		NativeProviders.RequireEnabled(Selector);
		if (horizontalAmount != ScrollAmount.NoAmount)
			throw new InvalidOperationException("A looping selector does not scroll horizontally.");
		int page = Math.Max(1, Selector.Rows.Count);
		int steps = verticalAmount switch
		{
			ScrollAmount.SmallIncrement => 1,
			ScrollAmount.SmallDecrement => -1,
			ScrollAmount.LargeIncrement => page,
			ScrollAmount.LargeDecrement => -page,
			_ => 0,
		};
		if (steps != 0)
			Selector.Move(steps);
	}

	public void SetScrollPercent(double horizontalPercent, double verticalPercent)
	{
		NativeProviders.RequireEnabled(Selector);
		if (horizontalPercent != NoScroll)
			throw new InvalidOperationException("A looping selector does not scroll horizontally.");
		if (verticalPercent == NoScroll || Count == 0)
			return;
		if (verticalPercent < 0 || verticalPercent > 100)
			throw new ArgumentOutOfRangeException(nameof(verticalPercent));
		Selector.SelectedIndex = (int)Math.Round(verticalPercent / 100.0 * (Count - 1));
	}
}

/// <summary>
/// The peer of a row of a picker column. The row is selected while it is the middle row showing the selected item;
/// selecting it, or scrolling it into view, selects its item, which moves it to the middle row.
/// </summary>
public sealed class LoopingSelectorItemAutomationPeer : FrameworkElementAutomationPeer, IScrollItemProvider,
	ISelectionItemProvider
{
	internal LoopingSelectorItemAutomationPeer(LoopingSelectorItem owner) : base(owner)
	{
	}

	LoopingSelectorItem Row => (LoopingSelectorItem)Owner;

	LoopingSelector? Selector => Row.Selector;

	/// <summary>The middle row of <paramref name="selector"/> while it shows the selected item.</summary>
	internal static LoopingSelectorItem? SelectedRow(LoopingSelector selector)
	{
		var rows = selector.Rows;
		if (rows.Count == 0 || selector.SelectedIndex < 0)
			return null;
		var middle = rows[rows.Count / 2];
		return middle.ItemIndex == selector.SelectedIndex ? middle : null;
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override string GetClassNameCore() => nameof(LoopingSelectorItem);

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.SelectionItem or PatternInterface.ScrollItem => this,
		_ => base.GetPatternCore(patternInterface),
	};

	public bool IsSelected => Selector is { } selector && ReferenceEquals(SelectedRow(selector), Row);

	public IRawElementProviderSimple SelectionContainer => NativeProviders.ProviderOf(Selector)!;

	public void Select()
	{
		var selector = Selector;
		if (selector == null || Row.ItemIndex < 0)
			throw new InvalidOperationException("The row shows no item.");
		NativeProviders.RequireEnabled(selector);
		selector.SelectedIndex = Row.ItemIndex;
	}

	public void AddToSelection()
	{
		if (!IsSelected)
			throw new InvalidOperationException("A looping selector has one selected item.");
	}

	public void RemoveFromSelection()
	{
		if (IsSelected)
			throw new InvalidOperationException("A looping selector always has a selected item.");
	}

	public void ScrollIntoView() => Select();
}
