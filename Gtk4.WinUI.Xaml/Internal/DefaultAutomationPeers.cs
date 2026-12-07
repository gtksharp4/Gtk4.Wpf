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
		AppBarButton b => new AppBarButtonAutomationPeer(b),
		AppBarToggleButton t => new AppBarToggleButtonAutomationPeer(t),
		DropDownButton d => new DropDownButtonAutomationPeer(d),
		RepeatButton r => new RepeatButtonAutomationPeer(r),
		ToggleSplitButton t => new ToggleSplitButtonAutomationPeer(t),
		SplitButton s => new SplitButtonAutomationPeer(s),
		AutoSuggestBox a => new AutoSuggestBoxAutomationPeer(a),
		CalendarDatePicker c => new CalendarDatePickerAutomationPeer(c),
		DatePicker d => new DatePickerAutomationPeer(d),
		TimePicker t => new TimePickerAutomationPeer(t),
		DatePickerFlyoutPresenter p => new DatePickerFlyoutPresenterAutomationPeer(p),
		TimePickerFlyoutPresenter p => new TimePickerFlyoutPresenterAutomationPeer(p),
		PickerFlyoutPresenter p => new PickerFlyoutPresenterAutomationPeer(p),
		ListPickerFlyoutPresenter p => new ListPickerFlyoutPresenterAutomationPeer(p),
		Thumb t => new ThumbAutomationPeer(t),
		ColorSpectrum c => new ColorSpectrumAutomationPeer(c),
		LoopingSelector l => new LoopingSelectorAutomationPeer(l),
		LoopingSelectorItem l => new LoopingSelectorItemAutomationPeer(l),
		ScrollBar s => new ScrollBarAutomationPeer(s),
		ProgressRing p => new ProgressRingAutomationPeer(p),
		AppBar a => new AppBarAutomationPeer(a),
		FlyoutPresenter f => new FlyoutPresenterAutomationPeer(f),
		MenuFlyoutPresenter m => new MenuFlyoutPresenterAutomationPeer(m),
		GroupItem g => new GroupItemAutomationPeer(g),
		ListViewHeaderItem h => new ListViewHeaderItemAutomationPeer(h),
		GridViewHeaderItem h => new GridViewHeaderItemAutomationPeer(h),
		Hub h => new HubAutomationPeer(h),
		HubSection h => new HubSectionAutomationPeer(h),
		Image i => new ImageAutomationPeer(i),
#if !GTK4_UWP
		InfoBar i => new InfoBarAutomationPeer(i),
#endif
		PersonPicture p => new PersonPictureAutomationPeer(p),
		RatingControl r => new RatingControlAutomationPeer(r),
#if !GTK4_UWP
		TeachingTip t => new TeachingTipAutomationPeer(t),
#endif
		RichEditBox r => new RichEditBoxAutomationPeer(r),
		RichTextBlockOverflow r => new RichTextBlockOverflowAutomationPeer(r),
		RichTextBlock r => new RichTextBlockAutomationPeer(r),
#if !GTK4_UWP
		ItemsRepeater r => new RepeaterAutomationPeer(r),
#endif
#if !GTK4_UWP
		ScrollPresenter s => new ScrollPresenterAutomationPeer(s),
#endif
#if !GTK4_UWP
		WebView2 w => new WebView2AutomationPeer(w),
#endif
#if !GTK4_UWP
		AnimatedVisualPlayer a => new AnimatedVisualPlayerAutomationPeer(a),
#endif
		MediaPlayerElement m => new MediaPlayerElementAutomationPeer(m),
		MediaTransportControls m => new MediaTransportControlsAutomationPeer(m),
#if !GTK4_UWP
		PipsPager p => new PipsPagerAutomationPeer(p),
#endif
#if !GTK4_UWP
		RadioButtons r => new RadioButtonsAutomationPeer(r),
#endif
#if !GTK4_UWP
		BreadcrumbBarItem b => new BreadcrumbBarItemAutomationPeer(b),
#endif
#if !GTK4_UWP
		SelectorBarItem s => new SelectorBarItemAutomationPeer(s),
#endif
#if !GTK4_UWP
		ItemContainer i => new ItemContainerAutomationPeer(i),
#endif
#if !GTK4_UWP
		ItemsView i => new ItemsViewAutomationPeer(i),
#endif
		SemanticZoom s => new SemanticZoomAutomationPeer(s),
		ToggleMenuFlyoutItem t => new ToggleMenuFlyoutItemAutomationPeer(t),
#if !GTK4_UWP
		SplitMenuFlyoutItem s => new SplitMenuFlyoutItemAutomationPeer(s),
#endif
		MenuFlyoutItem m => new MenuFlyoutItemAutomationPeer(m),
		ListBox l => new ListBoxAutomationPeer(l),
		ListBoxItem l => new ListBoxItemAutomationPeer(l),
		FlipView f => new FlipViewAutomationPeer(f),
		FlipViewItem f => new FlipViewItemAutomationPeer(f),
		Pivot p => new PivotAutomationPeer(p),
		PivotItem p => new PivotItemAutomationPeer(p),
		Button b => new ButtonAutomationPeer(b),
		CheckBox c => new CheckBoxAutomationPeer(c),
		RadioButton r => new RadioButtonAutomationPeer(r),
		ToggleButton t => new ToggleButtonAutomationPeer(t),
		ToggleSwitch s => new ToggleSwitchAutomationPeer(s),
		PasswordBox p => new PasswordBoxAutomationPeer(p),
#if !GTK4_UWP
		NumberBox n => new NumberBoxAutomationPeer(n),
#endif
		TextBox t => new TextBoxAutomationPeer(t),
		TextBlock t => new TextBlockAutomationPeer(t),
		ColorPickerSlider c => new ColorPickerSliderAutomationPeer(c),
		Slider s => new SliderAutomationPeer(s),
		ProgressBar p => new ProgressBarAutomationPeer(p),
#if !GTK4_UWP
		Expander e => new ExpanderAutomationPeer(e),
#endif
		ScrollViewer s => new ScrollViewerAutomationPeer(s),
		ComboBox c => new ComboBoxAutomationPeer(c),
		ComboBoxItem c => new ComboBoxItemAutomationPeer(c),
		TreeViewList t => new TreeViewListAutomationPeer(t),
		ListView l => new ListViewAutomationPeer(l),
		GridView g => new GridViewAutomationPeer(g),
		ListViewBase l => new ListViewBaseAutomationPeer(l),
#if !GTK4_UWP
		TabViewItem t => new TabViewItemAutomationPeer(t),
#endif
#if !GTK4_UWP
		TitleBar t => new TitleBarAutomationPeer(t),
#endif
		TreeViewItem t => new TreeViewItemAutomationPeer(t),
		ListViewItem l => new ListViewItemAutomationPeer(l),
		GridViewItem g => new GridViewItemAutomationPeer(g),
#if !GTK4_UWP
		TabView t => new TabViewAutomationPeer(t),
#endif
		MenuBarItem m => new MenuBarItemAutomationPeer(m),
		MenuBar m => new MenuBarAutomationPeer(m),
		Selector s => new SelectorAutomationPeer(s),
		NavigationViewItem n => new NavigationViewItemAutomationPeer(n),
#if !GTK4_UWP
		NavigationView n => new NavigationViewAutomationPeer(n),
#endif
		ItemsControl i => new ItemsControlAutomationPeer(i),
		_ => null,
	};
}
