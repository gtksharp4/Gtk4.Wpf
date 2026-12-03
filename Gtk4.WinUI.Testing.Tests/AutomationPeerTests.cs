using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Automation;
using Gtk4.WinUI.Testing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WinUIAutomationProperties = Microsoft.UI.Xaml.Automation.AutomationProperties;
using WinUIPatternInterface = Microsoft.UI.Xaml.Automation.Peers.PatternInterface;
using WinUIControlType = Microsoft.UI.Xaml.Automation.Peers.AutomationControlType;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>The WinUI automation peers: the object model and what an in-process UI Automation client reads.</summary>
public class AutomationPeerTests : WinUIUiWindowTest<CustomWindow>
{
	CustomWindow Page => (CustomWindow)App.Window;

	[WinUIUiFact]
	public void CreatePeerForElement_makes_the_control_peer_once_and_FromElement_returns_it()
	{
		App.Invoke(() =>
		{
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(Page.Plain);
			Assert.IsType<ButtonAutomationPeer>(peer);
			Assert.Same(peer, FrameworkElementAutomationPeer.CreatePeerForElement(Page.Plain));
			Assert.Same(peer, FrameworkElementAutomationPeer.FromElement(Page.Plain));
			Assert.Same(Page.Plain, ((FrameworkElementAutomationPeer)peer).Owner);
		});
	}

	[WinUIUiFact]
	public void An_element_without_a_peer_gets_none()
	{
		App.Invoke(() =>
		{
			var grid = new Grid();
			Assert.Null(FrameworkElementAutomationPeer.CreatePeerForElement(grid));
			Assert.Null(FrameworkElementAutomationPeer.FromElement(grid));
		});
	}

	[WinUIUiFact]
	public void A_built_in_peer_reports_the_WinUI_name_id_class_type_and_patterns()
	{
		App.Invoke(() =>
		{
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(Page.Plain);
			Assert.Equal("Plain", peer.GetName());
			Assert.Equal("PlainOne", peer.GetAutomationId());
			Assert.Equal("Button", peer.GetClassName());
			Assert.Equal(WinUIControlType.Button, peer.GetAutomationControlType());
			Assert.True(peer.IsEnabled());
			Assert.IsAssignableFrom<IInvokeProvider>(peer.GetPattern(WinUIPatternInterface.Invoke));
			Assert.Null(peer.GetPattern(WinUIPatternInterface.RangeValue));
		});
	}

	[WinUIUiFact]
	public void AutomationProperties_Name_and_AutomationId_win_over_the_content_and_Name()
	{
		App.Invoke(() =>
		{
			WinUIAutomationProperties.SetName(Page.Plain, "Renamed");
			WinUIAutomationProperties.SetAutomationId(Page.Plain, "explicit-id");
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(Page.Plain);
			Assert.Equal("Renamed", peer.GetName());
			Assert.Equal("explicit-id", peer.GetAutomationId());
		});
		var element = App.Find(By.AutomationId("explicit-id"));
		Assert.Equal("Renamed", element.Current.Name);
	}

	[WinUIUiFact]
	public void The_Invoke_pattern_clicks_the_button_through_the_peer_object_model()
	{
		int clicks = 0;
		App.Invoke(() =>
		{
			Page.Plain.Click += (s, e) => clicks++;
			var peer = (IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Page.Plain)
				.GetPattern(WinUIPatternInterface.Invoke)!;
			peer.Invoke();
		});
		App.WaitUntil(() => clicks == 1, description: "the click");
	}

	[WinUIUiFact]
	public void A_custom_peer_is_what_the_UI_Automation_client_reads()
	{
		var fancy = App.Find(By.AutomationId("fancy-FancyOne"));
		Assert.Equal("Fancy Go", fancy.Current.Name);
		Assert.Equal("FancyButtonClass", fancy.Current.ClassName);
		Assert.Equal("A fancy button", fancy.Current.HelpText);
		Assert.Equal(ControlType.Button, fancy.Current.ControlType);
		// The base class's pattern still works through the engine.
		int clicks = 0;
		App.Invoke(() => Page.Fancy.Click += (s, e) => clicks++);
		fancy.Click();
		App.WaitUntil(() => clicks == 1, description: "the click");
	}

	[WinUIUiFact]
	public void A_custom_peer_with_its_own_pattern_provider_serves_that_pattern_to_the_client()
	{
		var gauge = App.Find(By.Type<Gauge>());
		Assert.Equal("Gauge at 25", gauge.Current.Name);
		Assert.Equal(ControlType.Slider, gauge.Current.ControlType);
		Assert.Equal(25, gauge.GetValue());
		gauge.SetValue(60);
		Assert.Equal(60, App.Invoke(() => Page.Meter.Level));
		Assert.Equal("Gauge at 60", gauge.Current.Name);
		var range = (RangeValuePattern)gauge.GetCurrentPattern(RangeValuePattern.Pattern);
		Assert.Equal(100, range.Current.Maximum);
		Assert.False(range.Current.IsReadOnly);
	}

	[WinUIUiFact]
	public void AccessibilityView_decides_the_control_and_content_views()
	{
		var plain = App.Find(By.AutomationId("PlainOne"));
		Assert.True(plain.Current.IsControlElement);
		Assert.True(plain.Current.IsContentElement);
		App.Invoke(() => WinUIAutomationProperties.SetAccessibilityView(Page.Plain, AccessibilityView.Control));
		Assert.True(plain.Current.IsControlElement);
		Assert.False(plain.Current.IsContentElement);
		App.Invoke(() => WinUIAutomationProperties.SetAccessibilityView(Page.Plain, AccessibilityView.Raw));
		Assert.False(plain.Current.IsControlElement);
		Assert.False(plain.Current.IsContentElement);
		var view = App.Invoke(() => WinUIAutomationProperties.GetAccessibilityView(Page.Plain));
		Assert.Equal(AccessibilityView.Raw, view);
	}

	[WinUIUiFact]
	public void Raw_elements_are_left_out_of_the_control_view()
	{
		App.Invoke(() => WinUIAutomationProperties.SetAccessibilityView(Page.Plain, AccessibilityView.Raw));
		var window = App.MainWindow;
		var isControl = new PropertyCondition(AutomationElement.IsControlElementProperty, true);
		var controls = window.FindAll(TreeScope.Descendants, isControl).Cast<AutomationElement>();
		Assert.DoesNotContain(controls, e => e.Current.AutomationId == "PlainOne");
		Assert.Contains(controls, e => e.Current.AutomationId == "fancy-FancyOne");
	}

	[WinUIUiFact]
	public void RaiseAutomationEvent_reaches_a_client_that_listens()
	{
		var plain = App.Find(By.AutomationId("PlainOne"));
		var invoked = new List<AutomationEventArgs>();
		Automation.AddAutomationEventHandler(InvokePattern.InvokedEvent, plain, TreeScope.Element,
			(s, e) => invoked.Add(e));
		App.Invoke(() =>
		{
			Assert.True(AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked));
			FrameworkElementAutomationPeer.CreatePeerForElement(Page.Plain)
				.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
		});
		App.WaitUntil(() => invoked.Count > 0, description: "the Invoked event");
	}

	[WinUIUiFact]
	public void RaisePropertyChangedEvent_reaches_a_client_that_listens()
	{
		var fancy = App.Find(By.AutomationId("fancy-FancyOne"));
		var changes = new List<AutomationPropertyChangedEventArgs>();
		Automation.AddAutomationPropertyChangedEventHandler(fancy, TreeScope.Element, (s, e) => changes.Add(e),
			AutomationElement.NameProperty);
		App.Invoke(() => FrameworkElementAutomationPeer.CreatePeerForElement(Page.Fancy).RaisePropertyChangedEvent(
			Microsoft.UI.Xaml.Automation.AutomationElementIdentifiers.NameProperty, "Fancy Go", "Fancy Stop"));
		App.WaitUntil(() => changes.Count > 0, description: "the property change");
		Assert.Equal("Fancy Stop", changes[0].NewValue);
	}

}
