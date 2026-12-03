using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Xunit;
using WpfC = System.Windows.Controls;
using WpfM = System.Windows.Media;

namespace Gtk4.WinUI.Tests;

/// <summary>Review fixes of the basic input controls: bare subclasses, user snapping, state properties, bindings.</summary>
public class InputControlReviewTests : GtkTestBase
{
	sealed class BareButton : ButtonBase
	{
	}

	sealed class BareRange : RangeBase
	{
	}

	sealed class Counting : INotifyPropertyChanged
	{
		string _text = "1.50";

		public event PropertyChangedEventHandler? PropertyChanged;

		public int Writes { get; private set; }

		public string Text
		{
			get => _text;
			set
			{
				_text = value;
				Writes++;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Text)));
			}
		}
	}

	static Binding TwoWay(object source, string path) =>
		new Binding { Source = source, Path = new PropertyPath(path), Mode = BindingMode.TwoWay };

	[Fact]
	public void A_bare_ButtonBase_and_RangeBase_subclass_can_be_constructed_and_used()
	{
		Run(() =>
		{
			var button = new BareButton { Content = "x" };
			int clicks = 0;
			button.Click += (s, e) => clicks++;
			Assert.False(button.IsPressed);
			var range = new BareRange { Maximum = 10 };
			range.Value = 4;
			Assert.Equal(4, range.Value);
		});
	}

	[Fact]
	public void Slider_snaps_a_value_the_user_drags_to_with_the_default_StepFrequency()
	{
		Run(() =>
		{
			var slider = new Slider();
			var seen = new List<(double Old, double New)>();
			slider.ValueChanged += (s, e) => seen.Add((e.OldValue, e.NewValue));
			((WpfC.Slider)slider.Peer).Value = 37.4521;
			Assert.Equal(37, slider.Value);
			Assert.Equal(37, ((WpfC.Slider)slider.Peer).Value);
			Assert.Equal(new[] { (0.0, 37.0) }, seen);

			slider.StepFrequency = 0.5;
			((WpfC.Slider)slider.Peer).Value = 12.3;
			Assert.Equal(12.5, slider.Value);
		});
	}

	[Fact]
	public void Slider_leaves_a_programmatic_Value_unsnapped_and_a_drag_that_snaps_back_raises_nothing()
	{
		Run(() =>
		{
			var slider = new Slider();
			slider.Value = 33.3;
			Assert.Equal(33.3, slider.Value);
			slider.Value = 40;
			int raised = 0;
			slider.ValueChanged += (s, e) => raised++;
			((WpfC.Slider)slider.Peer).Value = 40.2;
			Assert.Equal(40, slider.Value);
			Assert.Equal(0, raised);
		});
	}

	[Fact]
	public void Slider_TickPlacement_defaults_to_Inline()
	{
		Run(() => Assert.Equal(TickPlacement.Inline, new Slider().TickPlacement));
	}

	[Fact]
	public void ButtonBase_IsPointerOver_and_IsPressed_are_dependency_properties_that_notify()
	{
		Run(() =>
		{
			var button = new Button { Content = "b" };
			var changes = new List<bool>();
			button.RegisterPropertyChangedCallback(ButtonBase.IsPointerOverProperty, (o, p) =>
				changes.Add(button.IsPointerOver));
			Assert.NotNull(ButtonBase.IsPressedProperty);
			button.Peer.SimulateMouseEnterForTest();
			Assert.True(button.IsPointerOver);
			button.Peer.SimulateMouseLeaveForTest();
			Assert.False(button.IsPointerOver);
			Assert.Equal(new[] { true, false }, changes);
		});
	}

	[Fact]
	public void A_LostFocus_binding_writes_back_only_when_the_target_changed()
	{
		Run(() =>
		{
			var model = new Counting();
			var box = new TextBox();
			var other = new TextBox();
			box.SetBinding(TextBox.TextProperty, TwoWay(model, "Text"));
			Assert.True(box.Focus(FocusState.Programmatic));
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal(0, model.Writes);

			Assert.True(box.Focus(FocusState.Programmatic));
			((WpfC.TextBox)box.Peer).Text = "2";
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal(1, model.Writes);
			Assert.Equal("2", model.Text);

			Assert.True(box.Focus(FocusState.Programmatic));
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal(1, model.Writes);
			other.Peer.SetFocusedInternal(false);
		});
	}

	[Fact]
	public void The_Fluent_look_skips_a_missing_resource_and_a_brush_already_provided()
	{
		Run(() =>
		{
			var check = new CheckBox { Content = "c" };
			var peer = (WpfC.Control)check.Peer;
			var before = peer.Foreground;
			check.ApplyLook(ElementTheme.Light, "NoSuchResourceKey", null, null);
			Assert.Same(before, peer.Foreground);

			check.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 0, 0));
			check.IsEnabled = false;
			check.IsEnabled = true;
			Assert.Equal(WpfM.Colors.Red, ((WpfM.SolidColorBrush)peer.Foreground).Color);
		});
	}
}
