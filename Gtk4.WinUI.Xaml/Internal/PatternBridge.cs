using System;
using System.Linq;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Wpf = System.Windows.Automation.Provider;
using WpfAutomation = System.Windows.Automation;
using WpfPeers = System.Windows.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// Moves a pattern between the engine's provider interfaces (System.Windows.Automation.Provider) and the WinUI
/// ones (Microsoft.UI.Xaml.Automation.Provider): <see cref="ToWinUI"/> wraps what an engine peer returns for a
/// WinUI caller, <see cref="ToEngine"/> wraps what a custom WinUI peer returns for the engine's UI Automation tree.
/// </summary>
static partial class PatternBridge
{
	public static WpfPeers.PatternInterface? Map(PatternInterface pattern) =>
		(int)pattern <= (int)WpfPeers.PatternInterface.SynchronizedInput
			&& Enum.IsDefined(typeof(WpfPeers.PatternInterface), pattern.ToString())
			? (WpfPeers.PatternInterface)Enum.Parse(typeof(WpfPeers.PatternInterface), pattern.ToString())
			: (WpfPeers.PatternInterface?)null;

	public static PatternInterface? Map(WpfPeers.PatternInterface pattern) =>
		Enum.TryParse<PatternInterface>(pattern.ToString(), out var result) ? result : (PatternInterface?)null;

	public static object? ToWinUI(PatternInterface pattern, object? engine)
	{
		if (engine == null) return null;
		switch (pattern)
		{
			case PatternInterface.Invoke: return new InvokeOut((Wpf.IInvokeProvider)engine);
			case PatternInterface.Toggle: return new ToggleOut((Wpf.IToggleProvider)engine);
			case PatternInterface.Value: return new ValueOut((Wpf.IValueProvider)engine);
			case PatternInterface.RangeValue: return new RangeOut((Wpf.IRangeValueProvider)engine);
			case PatternInterface.Selection: return new SelectionOut((Wpf.ISelectionProvider)engine);
			case PatternInterface.SelectionItem: return new SelectionItemOut((Wpf.ISelectionItemProvider)engine);
			case PatternInterface.ExpandCollapse: return new ExpandOut((Wpf.IExpandCollapseProvider)engine);
			case PatternInterface.Scroll: return new ScrollOut((Wpf.IScrollProvider)engine);
			case PatternInterface.ScrollItem: return new ScrollItemOut((Wpf.IScrollItemProvider)engine);
			default: return ToWinUIMore(pattern, engine);
		}
	}

	public static object? ToEngine(WpfPeers.PatternInterface pattern, object? winui)
	{
		if (winui == null) return null;
		switch (pattern)
		{
			case WpfPeers.PatternInterface.Invoke:
				return winui is IInvokeProvider i ? new InvokeIn(i) : null;
			case WpfPeers.PatternInterface.Toggle:
				return winui is IToggleProvider t ? new ToggleIn(t) : null;
			case WpfPeers.PatternInterface.Value:
				return winui is IValueProvider v ? new ValueIn(v) : null;
			case WpfPeers.PatternInterface.RangeValue:
				return winui is IRangeValueProvider r ? new RangeIn(r) : null;
			case WpfPeers.PatternInterface.Selection:
				return winui is ISelectionProvider s ? new SelectionIn(s) : null;
			case WpfPeers.PatternInterface.SelectionItem:
				return winui is ISelectionItemProvider si ? new SelectionItemIn(si) : null;
			case WpfPeers.PatternInterface.ExpandCollapse:
				return winui is IExpandCollapseProvider e ? new ExpandIn(e) : null;
			case WpfPeers.PatternInterface.Scroll:
				return winui is IScrollProvider sc ? new ScrollIn(sc) : null;
			case WpfPeers.PatternInterface.ScrollItem:
				return winui is IScrollItemProvider sci ? new ScrollItemIn(sci) : null;
			default: return ToEngineMore(pattern, winui);
		}
	}

	public static bool IsBridged(WpfPeers.PatternInterface pattern) =>
		pattern is WpfPeers.PatternInterface.Invoke or WpfPeers.PatternInterface.Toggle
			or WpfPeers.PatternInterface.Value or WpfPeers.PatternInterface.RangeValue
			or WpfPeers.PatternInterface.Selection or WpfPeers.PatternInterface.SelectionItem
			or WpfPeers.PatternInterface.ExpandCollapse or WpfPeers.PatternInterface.Scroll
			or WpfPeers.PatternInterface.ScrollItem
			|| IsBridgedMore(pattern);

	static IRawElementProviderSimple[] Providers(Wpf.IRawElementProviderSimple[] engine) =>
		engine.Where(p => p != null).Select(p => ProviderOf(AutomationPeer.FromEngine((p as WpfPeers.PeerProvider)?.Peer)))
			.Where(p => p != null).ToArray()!;

	static IRawElementProviderSimple? ProviderOf(AutomationPeer? peer) =>
		peer == null ? null : new IRawElementProviderSimple(peer);

	static Wpf.IRawElementProviderSimple? EngineProvider(IRawElementProviderSimple? provider)
	{
		var engine = provider?.Peer.EngineOrBridge;
		return engine == null ? null : EngineProviderOf(engine);
	}

	static Wpf.IRawElementProviderSimple EngineProviderOf(WpfPeers.AutomationPeer peer) => peer.ProviderFromPeer(peer);

	// engine -> WinUI

	sealed class InvokeOut : IInvokeProvider
	{
		readonly Wpf.IInvokeProvider _p;
		public InvokeOut(Wpf.IInvokeProvider p) => _p = p;
		public void Invoke() =>
			UiaErrors.ForWinUI(() => _p.Invoke());
	}

	sealed class ToggleOut : IToggleProvider
	{
		readonly Wpf.IToggleProvider _p;
		public ToggleOut(Wpf.IToggleProvider p) => _p = p;
		public ToggleState ToggleState => (ToggleState)(int)_p.ToggleState;
		public void Toggle() =>
			UiaErrors.ForWinUI(() => _p.Toggle());
	}

	sealed class ValueOut : IValueProvider
	{
		readonly Wpf.IValueProvider _p;
		public ValueOut(Wpf.IValueProvider p) => _p = p;
		public bool IsReadOnly => _p.IsReadOnly;
		public string Value => _p.Value;
		public void SetValue(string value) =>
			UiaErrors.ForWinUI(() => _p.SetValue(value));
	}

	sealed class RangeOut : IRangeValueProvider
	{
		readonly Wpf.IRangeValueProvider _p;
		public RangeOut(Wpf.IRangeValueProvider p) => _p = p;
		public bool IsReadOnly => _p.IsReadOnly;
		public double LargeChange => _p.LargeChange;
		public double Maximum => _p.Maximum;
		public double Minimum => _p.Minimum;
		public double SmallChange => _p.SmallChange;
		public double Value => _p.Value;
		public void SetValue(double value) =>
			UiaErrors.ForWinUI(() => _p.SetValue(value));
	}

	sealed class SelectionOut : ISelectionProvider
	{
		readonly Wpf.ISelectionProvider _p;
		public SelectionOut(Wpf.ISelectionProvider p) => _p = p;
		public bool CanSelectMultiple => _p.CanSelectMultiple;
		public bool IsSelectionRequired => _p.IsSelectionRequired;
		public IRawElementProviderSimple[] GetSelection() => Providers(_p.GetSelection());
	}

	sealed class SelectionItemOut : ISelectionItemProvider
	{
		readonly Wpf.ISelectionItemProvider _p;
		public SelectionItemOut(Wpf.ISelectionItemProvider p) => _p = p;
		public bool IsSelected => _p.IsSelected;
		public IRawElementProviderSimple SelectionContainer => Providers(new[] { _p.SelectionContainer })
			.FirstOrDefault()!;
		public void AddToSelection() =>
			UiaErrors.ForWinUI(() => _p.AddToSelection());
		public void RemoveFromSelection() =>
			UiaErrors.ForWinUI(() => _p.RemoveFromSelection());
		public void Select() =>
			UiaErrors.ForWinUI(() => _p.Select());
	}

	sealed class ExpandOut : IExpandCollapseProvider
	{
		readonly Wpf.IExpandCollapseProvider _p;
		public ExpandOut(Wpf.IExpandCollapseProvider p) => _p = p;
		public ExpandCollapseState ExpandCollapseState => (ExpandCollapseState)(int)_p.ExpandCollapseState;
		public void Collapse() =>
			UiaErrors.ForWinUI(() => _p.Collapse());
		public void Expand() =>
			UiaErrors.ForWinUI(() => _p.Expand());
	}

	sealed class ScrollOut : IScrollProvider
	{
		readonly Wpf.IScrollProvider _p;
		public ScrollOut(Wpf.IScrollProvider p) => _p = p;
		public double HorizontalScrollPercent => _p.HorizontalScrollPercent;
		public double HorizontalViewSize => _p.HorizontalViewSize;
		public bool HorizontallyScrollable => _p.HorizontallyScrollable;
		public double VerticalScrollPercent => _p.VerticalScrollPercent;
		public double VerticalViewSize => _p.VerticalViewSize;
		public bool VerticallyScrollable => _p.VerticallyScrollable;

		public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) =>
			UiaErrors.ForWinUI(() => _p.Scroll((WpfAutomation.ScrollAmount)(int)horizontalAmount,
				(WpfAutomation.ScrollAmount)(int)verticalAmount));

		public void SetScrollPercent(double horizontalPercent, double verticalPercent) =>
			UiaErrors.ForWinUI(() => _p.SetScrollPercent(horizontalPercent, verticalPercent));
	}

	sealed class ScrollItemOut : IScrollItemProvider
	{
		readonly Wpf.IScrollItemProvider _p;
		public ScrollItemOut(Wpf.IScrollItemProvider p) => _p = p;
		public void ScrollIntoView() =>
			UiaErrors.ForWinUI(() => _p.ScrollIntoView());
	}

	// WinUI -> engine

	sealed class InvokeIn : Wpf.IInvokeProvider
	{
		readonly IInvokeProvider _p;
		public InvokeIn(IInvokeProvider p) => _p = p;
		public void Invoke() =>
			UiaErrors.ForEngine(() => _p.Invoke());
	}

	sealed class ToggleIn : Wpf.IToggleProvider
	{
		readonly IToggleProvider _p;
		public ToggleIn(IToggleProvider p) => _p = p;
		public WpfAutomation.ToggleState ToggleState => (WpfAutomation.ToggleState)(int)_p.ToggleState;
		public void Toggle() =>
			UiaErrors.ForEngine(() => _p.Toggle());
	}

	sealed class ValueIn : Wpf.IValueProvider
	{
		readonly IValueProvider _p;
		public ValueIn(IValueProvider p) => _p = p;
		public bool IsReadOnly => _p.IsReadOnly;
		public string Value => _p.Value;
		public void SetValue(string value) =>
			UiaErrors.ForEngine(() => _p.SetValue(value));
	}

	sealed class RangeIn : Wpf.IRangeValueProvider
	{
		readonly IRangeValueProvider _p;
		public RangeIn(IRangeValueProvider p) => _p = p;
		public bool IsReadOnly => _p.IsReadOnly;
		public double LargeChange => _p.LargeChange;
		public double Maximum => _p.Maximum;
		public double Minimum => _p.Minimum;
		public double SmallChange => _p.SmallChange;
		public double Value => _p.Value;
		public void SetValue(double value) =>
			UiaErrors.ForEngine(() => _p.SetValue(value));
	}

	sealed class SelectionIn : Wpf.ISelectionProvider
	{
		readonly ISelectionProvider _p;
		public SelectionIn(ISelectionProvider p) => _p = p;
		public bool CanSelectMultiple => _p.CanSelectMultiple;
		public bool IsSelectionRequired => _p.IsSelectionRequired;

		public Wpf.IRawElementProviderSimple[] GetSelection() =>
			_p.GetSelection().Select(EngineProvider).Where(p => p != null).ToArray()!;
	}

	sealed class SelectionItemIn : Wpf.ISelectionItemProvider
	{
		readonly ISelectionItemProvider _p;
		public SelectionItemIn(ISelectionItemProvider p) => _p = p;
		public bool IsSelected => _p.IsSelected;
		public Wpf.IRawElementProviderSimple SelectionContainer => EngineProvider(_p.SelectionContainer)!;
		public void AddToSelection() =>
			UiaErrors.ForEngine(() => _p.AddToSelection());
		public void RemoveFromSelection() =>
			UiaErrors.ForEngine(() => _p.RemoveFromSelection());
		public void Select() =>
			UiaErrors.ForEngine(() => _p.Select());
	}

	sealed class ExpandIn : Wpf.IExpandCollapseProvider
	{
		readonly IExpandCollapseProvider _p;
		public ExpandIn(IExpandCollapseProvider p) => _p = p;
		public WpfAutomation.ExpandCollapseState ExpandCollapseState =>
			(WpfAutomation.ExpandCollapseState)(int)_p.ExpandCollapseState;
		public void Collapse() =>
			UiaErrors.ForEngine(() => _p.Collapse());
		public void Expand() =>
			UiaErrors.ForEngine(() => _p.Expand());
	}

	sealed class ScrollIn : Wpf.IScrollProvider
	{
		readonly IScrollProvider _p;
		public ScrollIn(IScrollProvider p) => _p = p;
		public double HorizontalScrollPercent => _p.HorizontalScrollPercent;
		public double HorizontalViewSize => _p.HorizontalViewSize;
		public bool HorizontallyScrollable => _p.HorizontallyScrollable;
		public double VerticalScrollPercent => _p.VerticalScrollPercent;
		public double VerticalViewSize => _p.VerticalViewSize;
		public bool VerticallyScrollable => _p.VerticallyScrollable;

		public void Scroll(WpfAutomation.ScrollAmount horizontalAmount, WpfAutomation.ScrollAmount verticalAmount) =>
			UiaErrors.ForEngine(() => _p.Scroll((ScrollAmount)(int)horizontalAmount, (ScrollAmount)(int)verticalAmount));

		public void SetScrollPercent(double horizontalPercent, double verticalPercent) =>
			UiaErrors.ForEngine(() => _p.SetScrollPercent(horizontalPercent, verticalPercent));
	}

	sealed class ScrollItemIn : Wpf.IScrollItemProvider
	{
		readonly IScrollItemProvider _p;
		public ScrollItemIn(IScrollItemProvider p) => _p = p;
		public void ScrollIntoView() =>
			UiaErrors.ForEngine(() => _p.ScrollIntoView());
	}
}
