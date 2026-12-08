using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>The command bar or app bar: it expands and collapses (opens and closes) and toggles.</summary>
public partial class AppBarAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IToggleProvider
{
	readonly NativeProviders.AppBarOpen _open;

	public AppBarAutomationPeer(AppBar owner) : base(owner)
	{
		_open = new NativeProviders.AppBarOpen(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.AppBar;

	protected override string GetClassNameCore() => nameof(AppBar);

	public ExpandCollapseState ExpandCollapseState => _open.ExpandCollapseState;

	public ToggleState ToggleState => _open.ToggleState;

	public void Collapse() => _open.Collapse();

	public void Expand() => _open.Expand();

	public void Toggle() => _open.Toggle();

	/// <summary>Does nothing, as in WinUI: the Window pattern of a bar cannot close it (use ExpandCollapse).</summary>
	public void Close()
	{
	}

	/// <summary>The Window pattern is served only while the bar is open, as in WinUI.</summary>
	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface is PatternInterface.ExpandCollapse or PatternInterface.Toggle
			|| (patternInterface == PatternInterface.Window && ((AppBar)Owner).IsOpen)
			? this : base.GetPatternCore(patternInterface);
}

public class FlyoutPresenterAutomationPeer : FrameworkElementAutomationPeer
{
	public FlyoutPresenterAutomationPeer(FlyoutPresenter owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

	protected override string GetClassNameCore() => nameof(FlyoutPresenter);
}

public class MenuFlyoutPresenterAutomationPeer : ItemsControlAutomationPeer
{
	public MenuFlyoutPresenterAutomationPeer(MenuFlyoutPresenter owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Menu;

	protected override string GetClassNameCore() => nameof(MenuFlyoutPresenter);
}

public class GroupItemAutomationPeer : FrameworkElementAutomationPeer
{
	public GroupItemAutomationPeer(GroupItem owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	protected override string GetClassNameCore() => nameof(GroupItem);

	internal override string ContentName() => PeerText.Of(((GroupItem)Owner).Content);
}

public class ListViewBaseHeaderItemAutomationPeer : FrameworkElementAutomationPeer
{
	protected ListViewBaseHeaderItemAutomationPeer(ListViewBaseHeaderItem owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	protected override string GetClassNameCore() => nameof(ListViewBaseHeaderItem);

	internal override string ContentName() => PeerText.Of(((ListViewBaseHeaderItem)Owner).Content);
}

public class ListViewHeaderItemAutomationPeer : ListViewBaseHeaderItemAutomationPeer
{
	public ListViewHeaderItemAutomationPeer(ListViewHeaderItem owner) : base(owner)
	{
	}

	protected override string GetClassNameCore() => nameof(ListViewHeaderItem);
}

public class GridViewHeaderItemAutomationPeer : ListViewBaseHeaderItemAutomationPeer
{
	public GridViewHeaderItemAutomationPeer(GridViewHeaderItem owner) : base(owner)
	{
	}

	protected override string GetClassNameCore() => nameof(GridViewHeaderItem);
}

public class HubAutomationPeer : FrameworkElementAutomationPeer
{
	public HubAutomationPeer(Hub owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	protected override string GetClassNameCore() => nameof(Hub);

	internal override string ContentName() => PeerText.Of(((Hub)Owner).Header);
}

/// <summary>A section of a hub: scrolling it into view brings it to the start of the hub.</summary>
public class HubSectionAutomationPeer : FrameworkElementAutomationPeer, IScrollItemProvider
{
	public HubSectionAutomationPeer(HubSection owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override string GetClassNameCore() => nameof(HubSection);

	public void ScrollIntoView()
	{
		var section = (HubSection)Owner;
		section.Owner?.ScrollToSection(section);
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ScrollItem ? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => PeerText.Of(((HubSection)Owner).Header);
}

public class ImageAutomationPeer : FrameworkElementAutomationPeer
{
	public ImageAutomationPeer(Image owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

	protected override string GetClassNameCore() => nameof(Image);
}

public class InfoBarAutomationPeer : FrameworkElementAutomationPeer
{
	public InfoBarAutomationPeer(InfoBar owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.StatusBar;

	protected override string GetClassNameCore() => nameof(InfoBar);

	internal override string ContentName() => ((InfoBar)Owner).Title ?? string.Empty;
}

public class PersonPictureAutomationPeer : FrameworkElementAutomationPeer
{
	public PersonPictureAutomationPeer(PersonPicture owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

	protected override string GetClassNameCore() => nameof(PersonPicture);

	internal override string ContentName()
	{
		var picture = (PersonPicture)Owner;
		return !string.IsNullOrEmpty(picture.DisplayName) ? picture.DisplayName : picture.ActualInitialsInternal;
	}
}

/// <summary>A rating: a slider over 0 to its maximum rating (RangeValue), read only like the control.</summary>
public class RatingControlAutomationPeer : FrameworkElementAutomationPeer
{
	readonly NativeProviders.RatingRange _range;
	readonly NativeProviders.RatingValue _value;

	public RatingControlAutomationPeer(RatingControl owner) : base(owner)
	{
		_range = new NativeProviders.RatingRange(owner);
		_value = new NativeProviders.RatingValue(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;

	protected override string GetClassNameCore() => nameof(RatingControl);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface switch
		{
			PatternInterface.RangeValue => _range,
			PatternInterface.Value => _value,
			_ => base.GetPatternCore(patternInterface),
		};

	/// <summary>The name WinUI gives the control type, from its en-US resources.</summary>
	protected override string GetLocalizedControlTypeCore() => "Rating Slider";

	internal override string ContentName() => ((RatingControl)Owner).Caption ?? string.Empty;
}

public class TeachingTipAutomationPeer : FrameworkElementAutomationPeer
{
	public TeachingTipAutomationPeer(TeachingTip owner) : base(owner)
	{
	}

	/// <summary>A tip that light dismisses is a window, as in WinUI; any other tip is a pane.</summary>
	protected override AutomationControlType GetAutomationControlTypeCore() =>
		((TeachingTip)Owner).IsLightDismissEnabled ? AutomationControlType.Window : AutomationControlType.Pane;

	protected override string GetClassNameCore() => nameof(TeachingTip);

	internal override string ContentName() => ((TeachingTip)Owner).Title ?? string.Empty;
}

public class RichEditBoxAutomationPeer : FrameworkElementAutomationPeer
{
	public RichEditBoxAutomationPeer(RichEditBox owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

	protected override string GetClassNameCore() => nameof(RichEditBox);

	internal override string ContentName() => PeerText.Of(((RichEditBox)Owner).Header);
}

public class RichTextBlockAutomationPeer : FrameworkElementAutomationPeer
{
	public RichTextBlockAutomationPeer(RichTextBlock owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

	protected override string GetClassNameCore() => nameof(RichTextBlock);

	ITextProvider? _text;

	/// <summary>The text pattern, as WinUI's RichTextBlock peer serves (its TextAdapter).</summary>
	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Text
			? _text ??= new TextBlockTextProvider((FrameworkElement)Owner, Engine!)
			: base.GetPatternCore(patternInterface);
}

public class RichTextBlockOverflowAutomationPeer : FrameworkElementAutomationPeer
{
	public RichTextBlockOverflowAutomationPeer(RichTextBlockOverflow owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

	protected override string GetClassNameCore() => nameof(RichTextBlockOverflow);
}

public class RepeaterAutomationPeer : FrameworkElementAutomationPeer
{
	public RepeaterAutomationPeer(ItemsRepeater owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	protected override string GetClassNameCore() => nameof(ItemsRepeater);
}

public class ScrollPresenterAutomationPeer : FrameworkElementAutomationPeer
{
	public ScrollPresenterAutomationPeer(ScrollPresenter owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

	protected override string GetClassNameCore() => nameof(ScrollPresenter);
}

public class WebView2AutomationPeer : FrameworkElementAutomationPeer
{
	public WebView2AutomationPeer(WebView2 owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

	protected override string GetClassNameCore() => nameof(WebView2);
}

public class AnimatedVisualPlayerAutomationPeer : FrameworkElementAutomationPeer
{
	public AnimatedVisualPlayerAutomationPeer(AnimatedVisualPlayer owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

	protected override string GetClassNameCore() => nameof(AnimatedVisualPlayer);
}

public class MediaPlayerElementAutomationPeer : FrameworkElementAutomationPeer
{
	public MediaPlayerElementAutomationPeer(MediaPlayerElement owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

	protected override string GetClassNameCore() => nameof(MediaPlayerElement);
}

public class MediaTransportControlsAutomationPeer : FrameworkElementAutomationPeer
{
	public MediaTransportControlsAutomationPeer(MediaTransportControls owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

	protected override string GetClassNameCore() => nameof(MediaTransportControls);
}

/// <summary>
/// A menu of pips: the Selection pattern answers the pip of the selected page, as in WinUI (whose projection lists no
/// provider interface on the peer, so the pattern is a separate object here too).
/// </summary>
public class PipsPagerAutomationPeer : FrameworkElementAutomationPeer
{
	readonly PipsSelection _selection;

	public PipsPagerAutomationPeer(PipsPager owner) : base(owner)
	{
		_selection = new PipsSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Menu;

	protected override string GetClassNameCore() => nameof(PipsPager);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Selection ? _selection : base.GetPatternCore(patternInterface);

	sealed class PipsSelection : ISelectionProvider
	{
		readonly PipsPager _pager;

		public PipsSelection(PipsPager pager) => _pager = pager;

		public bool CanSelectMultiple => false;

		public bool IsSelectionRequired => true;

		public IRawElementProviderSimple[] GetSelection()
		{
			foreach (var pip in _pager.Pips)
				if (pip is Button { Tag: int page } && page == _pager.SelectedPageIndex
					&& NativeProviders.ProviderOf(pip) is { } provider)
					return new[] { provider };
			return global::System.Array.Empty<IRawElementProviderSimple>();
		}
	}
}

public class RadioButtonsAutomationPeer : FrameworkElementAutomationPeer
{
	public RadioButtonsAutomationPeer(RadioButtons owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	protected override string GetClassNameCore() => nameof(RadioButtons);

	internal override string ContentName() => PeerText.Of(((RadioButtons)Owner).Header);
}

/// <summary>One crumb of a breadcrumb bar: invoking it raises the bar's ItemClicked, as a tap does.</summary>
public class BreadcrumbBarItemAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider
{
	public BreadcrumbBarItemAutomationPeer(BreadcrumbBarItem owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

	protected override string GetClassNameCore() => nameof(BreadcrumbBarItem);

	public void Invoke()
	{
		NativeProviders.RequireEnabled(Owner);
		((BreadcrumbBarItem)Owner).ClickAction?.Invoke();
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => PeerText.Of(((BreadcrumbBarItem)Owner).Content);
}

/// <summary>A selectable container of an items view or selector bar.</summary>
public class ItemContainerAutomationPeer : FrameworkElementAutomationPeer, ISelectionItemProvider, IInvokeProvider
{
	readonly NativeProviders.ContainerSelection _selection;

	public ItemContainerAutomationPeer(ItemContainer owner) : base(owner)
	{
		_selection = new NativeProviders.ContainerSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override string GetClassNameCore() => nameof(ItemContainer);

	public bool IsSelected => _selection.IsSelected;

	public IRawElementProviderSimple SelectionContainer => _selection.SelectionContainer;

	public void AddToSelection() => _selection.AddToSelection();

	public void RemoveFromSelection() => _selection.RemoveFromSelection();

	public void Select() => _selection.Select();

	public void Invoke() => _selection.Invoke();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface is PatternInterface.SelectionItem or PatternInterface.Invoke
			? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => PeerText.Of(((ItemContainer)Owner).Child);
}

public class SelectorBarItemAutomationPeer : ItemContainerAutomationPeer
{
	public SelectorBarItemAutomationPeer(SelectorBarItem owner) : base(owner)
	{
	}

	protected override string GetClassNameCore() => nameof(SelectorBarItem);

	internal override string ContentName() => ((SelectorBarItem)Owner).Text ?? string.Empty;
}

/// <summary>A grid of items with a selection of its elements.</summary>
public class ItemsViewAutomationPeer : FrameworkElementAutomationPeer, ISelectionProvider
{
	readonly NativeProviders.ItemsViewSelection _selection;

	public ItemsViewAutomationPeer(ItemsView owner) : base(owner)
	{
		_selection = new NativeProviders.ItemsViewSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;

	protected override string GetClassNameCore() => nameof(ItemsView);

	public bool CanSelectMultiple => _selection.CanSelectMultiple;

	public bool IsSelectionRequired => _selection.IsSelectionRequired;

	public IRawElementProviderSimple[] GetSelection() => _selection.GetSelection();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Selection ? this : base.GetPatternCore(patternInterface);
}

/// <summary>The zoom control: the Toggle pattern switches between its two views.</summary>
public class SemanticZoomAutomationPeer : FrameworkElementAutomationPeer, IToggleProvider
{
	readonly NativeProviders.ZoomToggle _toggle;

	public SemanticZoomAutomationPeer(SemanticZoom owner) : base(owner)
	{
		_toggle = new NativeProviders.ZoomToggle(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.SemanticZoom;

	protected override string GetClassNameCore() => nameof(SemanticZoom);

	public ToggleState ToggleState => _toggle.ToggleState;

	public void Toggle() => _toggle.Toggle();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Toggle ? this : base.GetPatternCore(patternInterface);
}

/// <summary>A menu item of a flyout: invoking activates it as a click does.</summary>
public class MenuFlyoutItemAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider
{
	readonly NativeProviders.MenuItemInvoke _invoke;

	public MenuFlyoutItemAutomationPeer(MenuFlyoutItem owner) : base(owner)
	{
		_invoke = new NativeProviders.MenuItemInvoke(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuItem;

	protected override string GetClassNameCore() => nameof(MenuFlyoutItem);

	public void Invoke() => _invoke.Invoke();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => ((MenuFlyoutItem)Owner).Text ?? string.Empty;
}

public class ToggleMenuFlyoutItemAutomationPeer : FrameworkElementAutomationPeer, IToggleProvider
{
	public ToggleMenuFlyoutItemAutomationPeer(ToggleMenuFlyoutItem owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuItem;

	protected override string GetClassNameCore() => nameof(ToggleMenuFlyoutItem);

	public ToggleState ToggleState => ((ToggleMenuFlyoutItem)Owner).IsChecked ? ToggleState.On : ToggleState.Off;

	public void Toggle()
	{
		NativeProviders.RequireEnabled(Owner);
		((MenuFlyoutItem)Owner).Activate();
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Toggle ? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => ((ToggleMenuFlyoutItem)Owner).Text ?? string.Empty;
}

/// <summary>A menu item with a submenu: invoking acts as the item, expanding opens the submenu.</summary>
public class SplitMenuFlyoutItemAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider, IExpandCollapseProvider
{
	readonly NativeProviders.MenuItemInvoke _invoke;
	readonly NativeProviders.SplitMenuExpand _expand;

	public SplitMenuFlyoutItemAutomationPeer(SplitMenuFlyoutItem owner) : base(owner)
	{
		_invoke = new NativeProviders.MenuItemInvoke(owner);
		_expand = new NativeProviders.SplitMenuExpand(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuItem;

	protected override string GetClassNameCore() => nameof(SplitMenuFlyoutItem);

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	public void Invoke() => _invoke.Invoke();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface is PatternInterface.Invoke or PatternInterface.ExpandCollapse
			? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => ((SplitMenuFlyoutItem)Owner).Text ?? string.Empty;
}
