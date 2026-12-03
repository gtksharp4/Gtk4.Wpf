using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml;

/// <summary>The peer each built-in control gets from <c>OnCreateAutomationPeer</c>, most derived type first.</summary>
static class DefaultAutomationPeers
{
	public static AutomationPeer? For(UIElement element) => element switch
	{
		HyperlinkButton b => new HyperlinkButtonAutomationPeer(b),
		Button b => new ButtonAutomationPeer(b),
		CheckBox c => new CheckBoxAutomationPeer(c),
		RadioButton r => new RadioButtonAutomationPeer(r),
		ToggleButton t => new ToggleButtonAutomationPeer(t),
		ToggleSwitch s => new ToggleSwitchAutomationPeer(s),
		PasswordBox p => new PasswordBoxAutomationPeer(p),
		NumberBox n => new NumberBoxAutomationPeer(n),
		TextBox t => new TextBoxAutomationPeer(t),
		TextBlock t => new TextBlockAutomationPeer(t),
		Slider s => new SliderAutomationPeer(s),
		ProgressBar p => new ProgressBarAutomationPeer(p),
		Expander e => new ExpanderAutomationPeer(e),
		ScrollViewer s => new ScrollViewerAutomationPeer(s),
		ComboBox c => new ComboBoxAutomationPeer(c),
		ComboBoxItem c => new ComboBoxItemAutomationPeer(c),
		ListView l => new ListViewAutomationPeer(l),
		GridView g => new GridViewAutomationPeer(g),
		ListViewBase l => new ListViewBaseAutomationPeer(l),
		TabViewItem t => new TabViewItemAutomationPeer(t),
		TreeViewItem t => new TreeViewItemAutomationPeer(t),
		ListViewItem l => new ListViewItemAutomationPeer(l),
		GridViewItem g => new GridViewItemAutomationPeer(g),
		TabView t => new TabViewAutomationPeer(t),
		MenuBarItem m => new MenuBarItemAutomationPeer(m),
		MenuBar m => new MenuBarAutomationPeer(m),
		Selector s => new SelectorAutomationPeer(s),
		NavigationViewItem n => new NavigationViewItemAutomationPeer(n),
		NavigationView n => new NavigationViewAutomationPeer(n),
		ItemsControl i => new ItemsControlAutomationPeer(i),
		_ => null,
	};
}
