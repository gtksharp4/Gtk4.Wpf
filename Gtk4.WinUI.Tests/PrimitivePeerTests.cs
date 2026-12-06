using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The peers of the primitive controls: the ColorPicker parts and the picker column with its rows.</summary>
public class PrimitivePeerTests : GtkTestBase
{
	static AutomationPeer PeerOf(UIElement e) => FrameworkElementAutomationPeer.CreatePeerForElement(e);

	static LoopingSelector Selector() =>
		new LoopingSelector { Items = Enumerable.Range(0, 5).Select(i => (object)((char)('a' + i)).ToString()).ToList(), ItemHeight = 30 };

	[Fact]
	public void The_primitives_get_their_WinUI_peer_types()
	{
		Run(() =>
		{
			var slider = new ColorPickerSlider { ColorChannel = ColorPickerHsvChannel.Hue };
			var sliderPeer = Assert.IsType<ColorPickerSliderAutomationPeer>(PeerOf(slider));
			Assert.Equal(AutomationControlType.Slider, sliderPeer.GetAutomationControlType());
			Assert.Equal("ColorPickerSlider", sliderPeer.GetClassName());
			var range = Assert.IsAssignableFrom<IRangeValueProvider>(sliderPeer.GetPattern(PatternInterface.RangeValue));
			Assert.Equal(slider.Maximum, range.Maximum);

			var spectrumPeer = Assert.IsType<ColorSpectrumAutomationPeer>(PeerOf(new ColorSpectrum()));
			Assert.Equal(AutomationControlType.Slider, spectrumPeer.GetAutomationControlType());
			Assert.Equal("ColorSpectrum", spectrumPeer.GetClassName());

			var selector = Selector();
			var selectorPeer = Assert.IsType<LoopingSelectorAutomationPeer>(PeerOf(selector));
			Assert.Equal(AutomationControlType.List, selectorPeer.GetAutomationControlType());
			var rowPeer = Assert.IsType<LoopingSelectorItemAutomationPeer>(PeerOf(selector.Rows[0]));
			Assert.Equal(AutomationControlType.ListItem, rowPeer.GetAutomationControlType());
			Assert.Equal("LoopingSelectorItem", rowPeer.GetClassName());
		});
	}

	[Fact]
	public void The_picker_column_peer_selects_and_scrolls_through_its_patterns()
	{
		Run(() =>
		{
			var s = Selector();
			s.SelectedIndex = 0;
			using var h = new LayoutHarness(s, 120, 150);
			Assert.True(LayoutHarness.Pump(() => s.Rows.Count == 5));
			var peer = PeerOf(s);
			var selection = Assert.IsAssignableFrom<ISelectionProvider>(peer.GetPattern(PatternInterface.Selection));
			var scroll = Assert.IsAssignableFrom<IScrollProvider>(peer.GetPattern(PatternInterface.Scroll));
			Assert.False(selection.CanSelectMultiple);
			Assert.True(selection.IsSelectionRequired);
			Assert.Single(selection.GetSelection());

			var middle = (ISelectionItemProvider)PeerOf(s.Rows[2]).GetPattern(PatternInterface.SelectionItem)!;
			Assert.True(middle.IsSelected);
			Assert.False(((ISelectionItemProvider)PeerOf(s.Rows[3]).GetPattern(PatternInterface.SelectionItem)!).IsSelected);
			Assert.Throws<InvalidOperationException>(() => middle.RemoveFromSelection());

			Assert.True(scroll.VerticallyScrollable);
			Assert.False(scroll.HorizontallyScrollable);
			Assert.Equal(0, scroll.VerticalScrollPercent);
			Assert.Equal(100, scroll.VerticalViewSize);
			scroll.Scroll(ScrollAmount.NoAmount, ScrollAmount.SmallIncrement);
			Assert.Equal(1, s.SelectedIndex);
			Assert.Equal(25, scroll.VerticalScrollPercent);
			scroll.SetScrollPercent(-1, 100);
			Assert.Equal(4, s.SelectedIndex);
			Assert.Throws<InvalidOperationException>(() => scroll.Scroll(ScrollAmount.SmallIncrement, ScrollAmount.NoAmount));

			// The top row shows the item two before the selection (wrapping): selecting it brings it to the middle.
			var top = s.Rows[0];
			int topIndex = top.ItemIndex;
			((ISelectionItemProvider)PeerOf(top).GetPattern(PatternInterface.SelectionItem)!).Select();
			Assert.Equal(topIndex, s.SelectedIndex);
			((IScrollItemProvider)PeerOf(s.Rows[4]).GetPattern(PatternInterface.ScrollItem)!).ScrollIntoView();
			Assert.Equal(s.Rows[2].ItemIndex, s.SelectedIndex);
			Assert.Equal((topIndex + 2) % 5, s.SelectedIndex);
		});
	}
}
