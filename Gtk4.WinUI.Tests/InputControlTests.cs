using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;
using WpfM = System.Windows.Media;

namespace Gtk4.WinUI.Tests;

/// <summary>The basic input controls: toggles, text, range, progress, switch, hyperlink and repeat buttons.</summary>
public class InputControlTests : GtkTestBase
{
	sealed class Model : INotifyPropertyChanged
	{
		bool? _flag = false;
		string _text = "start";
		double _level = 10;
		bool _on;

		public event PropertyChangedEventHandler? PropertyChanged;

		public bool? Flag
		{
			get => _flag;
			set => Set(ref _flag, value, nameof(Flag));
		}

		public string Text
		{
			get => _text;
			set => Set(ref _text, value, nameof(Text));
		}

		public double Level
		{
			get => _level;
			set => Set(ref _level, value, nameof(Level));
		}

		public bool On
		{
			get => _on;
			set => Set(ref _on, value, nameof(On));
		}

		void Set<T>(ref T field, T value, string name)
		{
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
		}
	}

	sealed class CountingCommand : ICommand
	{
		public int Executed { get; private set; }

		public object? Parameter { get; private set; }

		public bool Allowed { get; set; } = true;

		public event EventHandler? CanExecuteChanged;

		public bool CanExecute(object? parameter) => Allowed;

		public void Execute(object? parameter)
		{
			Executed++;
			Parameter = parameter;
		}

		public void Changed() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
	}

	static Binding TwoWay(object source, string path, UpdateSourceTrigger trigger = UpdateSourceTrigger.Default) =>
		new Binding { Source = source, Path = new PropertyPath(path), Mode = BindingMode.TwoWay, UpdateSourceTrigger = trigger };

	static WpfM.Color PeerColor(WpfM.Brush? brush) => ((WpfM.SolidColorBrush)brush!).Color;

	static WpfM.Color Resource(string key, ElementTheme theme)
	{
		Assert.True(FluentResources.TryGet(key, theme, out var brush), key);
		return ((Microsoft.UI.Xaml.Media.SolidColorBrush)brush).Color.ToWpf();
	}

	static void KeyOn(UIElement element, WpfInput.Key key) => element.Peer.RaiseKeyDownForTest(key);

	// ---- shape ----

	[Fact]
	public void Sealedness_follows_the_real_projection()
	{
		Assert.True(typeof(RepeatButton).IsSealed);
		Assert.True(typeof(PasswordBox).IsSealed);
		Assert.True(typeof(ToggleSwitch).IsSealed);
		Assert.False(typeof(ToggleButton).IsSealed);
		Assert.False(typeof(CheckBox).IsSealed);
		Assert.False(typeof(RadioButton).IsSealed);
		Assert.False(typeof(TextBox).IsSealed);
		Assert.False(typeof(Slider).IsSealed);
		Assert.False(typeof(ProgressBar).IsSealed);
		Assert.False(typeof(ProgressRing).IsSealed);
		Assert.False(typeof(HyperlinkButton).IsSealed);
		Assert.Same(typeof(ButtonBase), typeof(ToggleButton).BaseType);
		Assert.Same(typeof(ToggleButton), typeof(CheckBox).BaseType);
		Assert.Same(typeof(RangeBase), typeof(Slider).BaseType);
	}

	// ---- toggles ----

	[Fact]
	public void ToggleButton_raises_Checked_Unchecked_and_Indeterminate_and_follows_the_peer()
	{
		Run(() =>
		{
			var toggle = new ToggleButton { IsThreeState = true };
			var log = new List<string>();
			toggle.Checked += (s, e) => log.Add("checked");
			toggle.Unchecked += (s, e) => log.Add("unchecked");
			toggle.Indeterminate += (s, e) => log.Add("indeterminate");
			Assert.False(toggle.IsChecked);
			toggle.IsChecked = true;
			toggle.IsChecked = null;
			toggle.IsChecked = false;
			Assert.Equal(new[] { "checked", "indeterminate", "unchecked" }, log);

			// A click on the peer (the user) reaches the property.
			var peer = (Wpf.Controls.Primitives.ToggleButton)toggle.Peer;
			peer.IsChecked = true;
			Assert.True(toggle.IsChecked);
			Assert.Equal("checked", log[^1]);
			Assert.True(peer.IsThreeState);
		});
	}

	[Fact]
	public void A_keyboard_accelerator_toggles_a_ToggleButton_through_its_states()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var panel = new StackPanel();
			var two = new ToggleButton();
			var three = new CheckBox { IsThreeState = true };
			two.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F7 });
			three.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F8 });
			panel.Children.Add(two);
			panel.Children.Add(three);
			window.Content = panel;

			KeyOn(two, WpfInput.Key.F7);
			Assert.True(two.IsChecked);
			KeyOn(two, WpfInput.Key.F7);
			Assert.False(two.IsChecked);

			KeyOn(three, WpfInput.Key.F8);
			Assert.True(three.IsChecked);
			KeyOn(three, WpfInput.Key.F8);
			Assert.Null(three.IsChecked);
			KeyOn(three, WpfInput.Key.F8);
			Assert.False(three.IsChecked);
		});
	}

	[Fact]
	public void CheckBox_IsChecked_binds_two_way_with_a_nullable_source()
	{
		Run(() =>
		{
			var model = new Model();
			var box = new CheckBox { IsThreeState = true };
			box.SetBinding(ToggleButton.IsCheckedProperty, TwoWay(model, "Flag"));
			Assert.False(box.IsChecked);
			model.Flag = true;
			Assert.True(box.IsChecked);
			box.IsChecked = null;
			Assert.Null(model.Flag);
			((Wpf.Controls.CheckBox)box.Peer).IsChecked = true;
			Assert.True(model.Flag);
		});
	}

	[Fact]
	public void RadioButtons_group_by_parent_and_by_GroupName()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = new RadioButton { Content = "a" };
			var b = new RadioButton { Content = "b" };
			var other = new StackPanel();
			var c = new RadioButton { Content = "c", GroupName = "g" };
			var d = new RadioButton { Content = "d", GroupName = "g" };
			panel.Children.Add(a);
			panel.Children.Add(b);
			other.Children.Add(c);
			other.Children.Add(d);
			var log = new List<string>();
			a.Unchecked += (s, e) => log.Add("a:unchecked");
			b.Checked += (s, e) => log.Add("b:checked");

			a.IsChecked = true;
			b.IsChecked = true;
			Assert.False(a.IsChecked);
			Assert.True(b.IsChecked);
			Assert.Equal(new[] { "a:unchecked", "b:checked" }, log.Count == 2 ? log : new List<string>(log));

			c.IsChecked = true;
			d.IsChecked = true;
			Assert.False(c.IsChecked);
			Assert.True(d.IsChecked);
			Assert.Equal("g", c.GroupName);
			Assert.Equal(string.Empty, a.GroupName);

			// A named group spans parents.
			var elsewhere = new RadioButton { GroupName = "g" };
			new StackPanel().Children.Add(elsewhere);
			elsewhere.IsChecked = true;
			Assert.False(d.IsChecked);
		});
	}

	[Fact]
	public void A_RadioButton_accelerator_checks_it_and_never_unchecks()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var radio = new RadioButton();
			radio.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F9 });
			window.Content = radio;
			KeyOn(radio, WpfInput.Key.F9);
			KeyOn(radio, WpfInput.Key.F9);
			Assert.True(radio.IsChecked);
		});
	}

	// ---- buttons ----

	[Fact]
	public void ButtonBase_state_and_ClickMode_reach_the_peer()
	{
		Run(() =>
		{
			var toggle = new ToggleButton { ClickMode = ClickMode.Press };
			Assert.Equal(Wpf.Controls.ClickMode.Press, ((Wpf.Controls.Primitives.ButtonBase)toggle.Peer).ClickMode);
			Assert.False(toggle.IsPressed);
			Assert.False(toggle.IsPointerOver);
		});
	}

	[Fact]
	public void HyperlinkButton_launches_NavigateUri_after_the_Click_handlers()
	{
		Run(() =>
		{
			var launcher = new FakeLauncher();
			PlatformServices.Launcher = launcher;
			try
			{
				var window = new Window { NoActivate = true };
				var link = new HyperlinkButton { Content = "docs" };
				window.Content = link;
				link.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F10 });
				var log = new List<string>();
				link.Click += (s, e) => log.Add("click:" + launcher.Calls.Count);

				KeyOn(link, WpfInput.Key.F10);
				Assert.Equal(new[] { "click:0" }, log);
				Assert.Empty(launcher.Calls);

				link.NavigateUri = new Uri("https://example.com/docs");
				KeyOn(link, WpfInput.Key.F10);
				Assert.Equal(new[] { "click:0", "click:0" }, log);
				Assert.Equal(new[] { "uri:https://example.com/docs" }, launcher.Calls);
			}
			finally
			{
				PlatformServices.Launcher = null!;
			}
		});
	}

	[Fact]
	public void ButtonBase_Command_runs_on_Click_with_its_parameter()
	{
		Run(() =>
		{
			var command = new CountingCommand();
			var window = new Window { NoActivate = true };
			var link = new HyperlinkButton { Command = command, CommandParameter = "p" };
			window.Content = link;
			link.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F11 });
			KeyOn(link, WpfInput.Key.F11);
			Assert.Equal(1, command.Executed);
			Assert.Equal("p", command.Parameter);
		});
	}

	[Fact]
	public void RepeatButton_carries_Delay_and_Interval_to_its_peer()
	{
		Run(() =>
		{
			var repeat = new RepeatButton();
			var peer = (Wpf.Controls.Primitives.RepeatButton)repeat.Peer;
			Assert.Equal(250, repeat.Delay);
			Assert.Equal(250, peer.Delay);
			repeat.Delay = 500;
			repeat.Interval = 40;
			Assert.Equal(500, peer.Delay);
			Assert.Equal(40, peer.Interval);
		});
	}

	// ---- range ----

	[Fact]
	public void Slider_has_the_WinUI_range_defaults_and_coerces_Value_into_the_range()
	{
		Run(() =>
		{
			var slider = new Slider();
			Assert.Equal(0, slider.Minimum);
			Assert.Equal(100, slider.Maximum);
			Assert.Equal(0, slider.Value);
			Assert.Equal(1, slider.SmallChange);
			Assert.Equal(10, slider.LargeChange);
			Assert.Equal(1, slider.StepFrequency);
			Assert.Equal(Orientation.Horizontal, slider.Orientation);
			slider.Value = 250;
			Assert.Equal(100, slider.Value);
			slider.Value = -5;
			Assert.Equal(0, slider.Value);
			slider.Maximum = 20;
			slider.Value = 15;
			slider.Maximum = 10;
			Assert.Equal(10, slider.Value);
		});
	}

	[Fact]
	public void Slider_ValueChanged_reports_old_and_new_and_follows_the_peer()
	{
		Run(() =>
		{
			var slider = new Slider();
			var seen = new List<(double Old, double New)>();
			slider.ValueChanged += (s, e) =>
			{
				Assert.Same(slider, s);
				seen.Add((e.OldValue, e.NewValue));
			};
			slider.Value = 30;
			((WpfC.Slider)slider.Peer).Value = 45;
			Assert.Equal(45, slider.Value);
			Assert.Equal(new[] { (0.0, 30.0), (30.0, 45.0) }, seen);
		});
	}

	[Fact]
	public void Slider_StepFrequency_snaps_only_once_set_and_Orientation_reaches_the_peer()
	{
		Run(() =>
		{
			var slider = new Slider();
			slider.Value = 33;
			Assert.Equal(33, slider.Value);
			slider.StepFrequency = 10;
			slider.Value = 34;
			Assert.Equal(30, slider.Value);
			slider.Orientation = Orientation.Vertical;
			Assert.Equal(WpfC.Orientation.Vertical, ((WpfC.Slider)slider.Peer).Orientation);
		});
	}

	[Fact]
	public void Slider_Value_binds_two_way_and_the_binding_sees_the_coerced_value()
	{
		Run(() =>
		{
			var model = new Model();
			var slider = new Slider();
			slider.SetBinding(RangeBase.ValueProperty, TwoWay(model, "Level"));
			Assert.Equal(10, slider.Value);
			model.Level = 60;
			Assert.Equal(60, slider.Value);
			((WpfC.Slider)slider.Peer).Value = 80;
			Assert.Equal(80, model.Level);
		});
	}

	[Fact]
	public void ProgressBar_is_a_RangeBase_with_IsIndeterminate()
	{
		Run(() =>
		{
			var bar = new ProgressBar { Value = 40 };
			Assert.IsAssignableFrom<RangeBase>(bar);
			Assert.Equal(100, bar.Maximum);
			Assert.False(bar.IsIndeterminate);
			bar.IsIndeterminate = true;
			Assert.True(((WpfC.ProgressBar)bar.Peer).IsIndeterminate);
			Assert.Equal(40, ((WpfC.ProgressBar)bar.Peer).Value);
		});
	}

	[Fact]
	public void ProgressRing_spins_while_active_and_indeterminate_in_a_real_window()
	{
		Run(() =>
		{
			var ring = new ProgressRing();
			Assert.True(ring.IsActive);
			Assert.True(ring.IsIndeterminate);
			using var harness = new LayoutHarness(ring, 48, 48);
			Assert.True(ring.Spinner.IsSpinning);
			Assert.True(ring.Spinner.IsRingVisible);
			Assert.True(ring.Spinner.Widget.Width > 0);
			ring.IsActive = false;
			Assert.False(ring.Spinner.IsSpinning);
			Assert.False(ring.Spinner.IsRingVisible);
			ring.IsActive = true;
			ring.IsIndeterminate = false;
			ring.Value = 50;
			Assert.False(ring.Spinner.IsSpinning);
		});
	}

	// ---- switch ----

	[Fact]
	public void ToggleSwitch_IsOn_raises_Toggled_for_code_and_user_changes()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch { Header = "Wi-Fi" };
			using var harness = new LayoutHarness(toggle, 200, 80);
			int toggled = 0;
			toggle.Toggled += (s, e) => toggled++;
			Assert.False(toggle.IsOn);
			Assert.False(((SwitchPeer)toggle.Peer).WidgetActive);

			toggle.IsOn = true;
			Assert.Equal(1, toggled);
			Assert.True(((SwitchPeer)toggle.Peer).WidgetActive);

			// The user flips the real GTK switch.
			((SwitchPeer)toggle.Peer).Flip();
			Assert.False(toggle.IsOn);
			Assert.Equal(2, toggled);
			Assert.Equal("On", toggle.OnContent);
			Assert.Equal("Off", toggle.OffContent);
		});
	}

	[Fact]
	public void ToggleSwitch_binds_two_way_and_toggles_from_an_accelerator()
	{
		Run(() =>
		{
			var model = new Model();
			var toggle = new ToggleSwitch();
			var window = new Window { NoActivate = true, Content = toggle };
			toggle.SetBinding(ToggleSwitch.IsOnProperty, TwoWay(model, "On"));
			toggle.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F6 });
			KeyOn(toggle, WpfInput.Key.F6);
			Assert.True(toggle.IsOn);
			Assert.True(model.On);
			model.On = false;
			Assert.False(toggle.IsOn);
		});
	}

	// ---- text ----

	[Fact]
	public void TextBox_raises_BeforeTextChanging_then_TextChanging_then_TextChanged_for_user_input()
	{
		Run(() =>
		{
			var box = new TextBox();
			var log = new List<string>();
			box.BeforeTextChanging += (s, e) => log.Add("before:" + e.NewText);
			box.TextChanging += (s, e) => log.Add("changing:" + e.IsContentChanging + ":" + s.Text);
			box.TextChanged += (s, e) => log.Add("changed:" + ((TextBox)s).Text);
			((WpfC.TextBox)box.Peer).Text = "abc";
			Assert.Equal("abc", box.Text);
			Assert.Equal(new[] { "before:abc", "changing:True:abc", "changed:abc" }, log);
		});
	}

	[Fact]
	public void TextBox_BeforeTextChanging_Cancel_restores_the_previous_text()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "12" };
			box.BeforeTextChanging += (s, e) => e.Cancel = !e.NewText.All(char.IsDigit);
			var changed = 0;
			box.TextChanged += (s, e) => changed++;
			var peer = (WpfC.TextBox)box.Peer;
			peer.Text = "12x";
			Assert.Equal("12", box.Text);
			Assert.Equal("12", peer.Text);
			peer.Text = "123";
			Assert.Equal("123", box.Text);
			Assert.Equal(1, changed);
		});
	}

	[Fact]
	public void TextBox_programmatic_Text_raises_TextChanged_and_reaches_the_peer()
	{
		Run(() =>
		{
			var box = new TextBox();
			var log = new List<string>();
			box.BeforeTextChanging += (s, e) => log.Add("before");
			box.TextChanging += (s, e) => log.Add("changing:" + e.IsContentChanging);
			box.TextChanged += (s, e) => log.Add("changed");
			box.Text = "code";
			Assert.Equal("code", ((WpfC.TextBox)box.Peer).Text);
			Assert.Equal(new[] { "changing:False", "changed" }, log);
			box.Text = null!;
			Assert.Equal(string.Empty, box.Text);
		});
	}

	[Fact]
	public void TextBox_properties_reach_the_peer()
	{
		Run(() =>
		{
			var box = new TextBox
			{
				AcceptsReturn = true,
				TextWrapping = TextWrapping.Wrap,
				IsReadOnly = true,
				MaxLength = 5,
				TextAlignment = TextAlignment.Right,
			};
			var peer = (WpfC.TextBox)box.Peer;
			Assert.True(peer.AcceptsReturn);
			Assert.Equal(Wpf.TextWrapping.Wrap, peer.TextWrapping);
			Assert.True(peer.IsReadOnly);
			Assert.Equal(5, peer.MaxLength);
			Assert.Equal(Wpf.TextAlignment.Right, peer.TextAlignment);
			Assert.Equal(TextWrapping.NoWrap, new TextBox().TextWrapping);
		});
	}

	[Fact]
	public void TextBox_selection_members_and_SelectionChanged()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "hello world" };
			int selections = 0;
			box.SelectionChanged += (s, e) => selections++;
			box.Select(6, 5);
			Assert.Equal(6, box.SelectionStart);
			Assert.Equal(5, box.SelectionLength);
			Assert.Equal("world", box.SelectedText);
			box.SelectAll();
			Assert.Equal(0, box.SelectionStart);
			Assert.Equal(11, box.SelectionLength);
			Assert.True(selections > 0);
		});
	}

	[Fact]
	public void TextBox_shows_the_placeholder_on_its_real_GTK_entry_and_fills_its_slot()
	{
		Run(() =>
		{
			var box = new TextBox { PlaceholderText = "Search" };
			using var harness = new LayoutHarness(box, 220, 40);
			var entry = Assert.IsAssignableFrom<Gtk.Entry>(box.Peer.Widget);
			Assert.Equal("Search", entry.PlaceholderText);
			box.PlaceholderText = "Find";
			Assert.Equal("Find", entry.PlaceholderText);
			var allocation = harness.Allocation(box);
			Assert.True(allocation.Width > 100, allocation.ToString());
			Assert.True(allocation.Height > 10, allocation.ToString());
		});
	}

	[Fact]
	public void TextBox_Text_two_way_defaults_to_LostFocus_and_honours_PropertyChanged_and_Explicit()
	{
		Run(() =>
		{
			var lost = new Model();
			var live = new Model();
			var explicitModel = new Model();
			var byDefault = new TextBox();
			var onChange = new TextBox();
			var manual = new TextBox();
			var other = new TextBox();
			byDefault.SetBinding(TextBox.TextProperty, TwoWay(lost, "Text"));
			onChange.SetBinding(TextBox.TextProperty, TwoWay(live, "Text", UpdateSourceTrigger.PropertyChanged));
			manual.SetBinding(TextBox.TextProperty, TwoWay(explicitModel, "Text", UpdateSourceTrigger.Explicit));
			Assert.Equal("start", byDefault.Text);

			Assert.True(byDefault.Focus(FocusState.Programmatic));
			((WpfC.TextBox)byDefault.Peer).Text = "typed";
			onChange.Text = "now";
			manual.Text = "later";
			Assert.Equal("start", lost.Text);
			Assert.Equal("now", live.Text);
			Assert.Equal("start", explicitModel.Text);

			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal("typed", lost.Text);

			manual.GetBindingExpression(TextBox.TextProperty).UpdateSource();
			Assert.Equal("later", explicitModel.Text);

			lost.Text = "from source";
			Assert.Equal("from source", byDefault.Text);
			other.Peer.SetFocusedInternal(false);
		});
	}

	[Fact]
	public void TextBox_LostFocus_trigger_is_explicit_about_LostFocus_on_other_properties()
	{
		Run(() =>
		{
			var model = new Model();
			var slider = new Slider();
			var other = new TextBox();
			slider.SetBinding(RangeBase.ValueProperty, TwoWay(model, "Level", UpdateSourceTrigger.LostFocus));
			slider.Value = 70;
			Assert.Equal(10, model.Level);
			Assert.True(slider.Focus(FocusState.Programmatic));
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal(70, model.Level);
			other.Peer.SetFocusedInternal(false);
		});
	}

	// ---- password ----

	[Fact]
	public void PasswordBox_raises_PasswordChanged_and_binds_two_way_on_LostFocus()
	{
		Run(() =>
		{
			var model = new Model { Text = "secret" };
			var box = new PasswordBox();
			var other = new TextBox();
			int changed = 0;
			box.PasswordChanged += (s, e) => changed++;
			box.SetBinding(PasswordBox.PasswordProperty, TwoWay(model, "Text"));
			Assert.Equal("secret", box.Password);
			Assert.Equal(1, changed);

			Assert.True(box.Focus(FocusState.Programmatic));
			((WpfC.PasswordBox)box.Peer).Password = "hunter2";
			Assert.Equal("hunter2", box.Password);
			Assert.Equal(2, changed);
			Assert.Equal("secret", model.Text);
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal("hunter2", model.Text);
			other.Peer.SetFocusedInternal(false);
			Assert.Equal("\u25CF", box.PasswordChar);
		});
	}

	[Fact]
	public void PasswordBox_reveal_mode_controls_the_peek_button_of_the_real_entry()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			using var harness = new LayoutHarness(box, 220, 40);
			var entry = Assert.IsType<Gtk.PasswordEntry>(box.Peer.Widget);
			Assert.True(entry.ShowPeekIcon);
			box.PasswordRevealMode = PasswordRevealMode.Hidden;
			Assert.False(entry.ShowPeekIcon);
			box.PasswordRevealMode = PasswordRevealMode.Peek;
			box.IsPasswordRevealButtonEnabled = false;
			Assert.False(entry.ShowPeekIcon);
			Assert.True(harness.Allocation(box).Width > 100);
		});
	}

	// ---- Fluent look ----

	[Fact]
	public void The_controls_take_their_foreground_from_the_theme_in_Light_and_Dark()
	{
		Run(() =>
		{
			var root = new StackPanel();
			var box = new TextBox();
			var check = new CheckBox();
			var radio = new RadioButton();
			var slider = new Slider();
			var toggle = new ToggleButton();
			root.Children.Add(box);
			root.Children.Add(check);
			root.Children.Add(radio);
			root.Children.Add(slider);
			root.Children.Add(toggle);

			var primary = Resource("TextFillColorPrimaryBrush", ElementTheme.Light);
			Assert.Equal(primary, PeerColor(((WpfC.Control)box.Peer).Foreground));
			Assert.Equal(primary, PeerColor(((WpfC.Control)check.Peer).Foreground));
			Assert.Equal(primary, PeerColor(((WpfC.Control)radio.Peer).Foreground));
			Assert.Equal(primary, PeerColor(((WpfC.Control)slider.Peer).Foreground));
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Light),
				PeerColor(((WpfC.Control)box.Peer).Background));

			root.RequestedTheme = ElementTheme.Dark;
			var dark = Resource("TextFillColorPrimaryBrush", ElementTheme.Dark);
			Assert.NotEqual(primary, dark);
			Assert.Equal(dark, PeerColor(((WpfC.Control)box.Peer).Foreground));
			Assert.Equal(dark, PeerColor(((WpfC.Control)check.Peer).Foreground));
			Assert.Equal(dark, PeerColor(((WpfC.Control)slider.Peer).Foreground));
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Dark),
				PeerColor(((WpfC.Control)box.Peer).Background));
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Dark),
				((Microsoft.UI.Xaml.Media.SolidColorBrush)((Border)toggle.TemplateRoot!.FindName("Chrome")).Background).Color.ToWpf());

			root.RequestedTheme = ElementTheme.Light;
			Assert.Equal(primary, PeerColor(((WpfC.Control)box.Peer).Foreground));
		});
	}

	[Fact]
	public void A_checked_ToggleButton_uses_the_accent_fill_and_a_disabled_one_the_disabled_colours()
	{
		Run(() =>
		{
			var toggle = new ToggleButton();
			new StackPanel().Children.Add(toggle);
			var chrome = (Border)toggle.TemplateRoot!.FindName("Chrome");
			WpfM.Color Fill() => ((Microsoft.UI.Xaml.Media.SolidColorBrush)chrome.Background).Color.ToWpf();
			var label = (ContentPresenter)toggle.TemplateRoot!.FindName("ContentPresenter");
			WpfM.Color Text() => ((Microsoft.UI.Xaml.Media.SolidColorBrush)label.Foreground).Color.ToWpf();
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Light), Fill());
			toggle.IsChecked = true;
			Assert.Equal(Resource("AccentFillColorDefaultBrush", ElementTheme.Light), Fill());
			Assert.Equal(Resource("TextOnAccentFillColorPrimaryBrush", ElementTheme.Light), Text());
			toggle.IsChecked = false;
			toggle.IsEnabled = false;
			Assert.Equal(Resource("TextFillColorDisabledBrush", ElementTheme.Light), Text());
			toggle.IsEnabled = true;
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Light), Text());
		});
	}

	[Fact]
	public void A_local_Foreground_wins_over_the_theme_and_clearing_it_returns_to_the_theme()
	{
		Run(() =>
		{
			var root = new StackPanel();
			var box = new TextBox();
			root.Children.Add(box);
			var peer = (WpfC.Control)box.Peer;
			box.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Red);
			Assert.Equal(WpfM.Colors.Red, PeerColor(peer.Foreground));
			root.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(WpfM.Colors.Red, PeerColor(peer.Foreground));
			box.ClearValue(Control.ForegroundProperty);
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Dark), PeerColor(peer.Foreground));
		});
	}

	[Fact]
	public void A_control_created_under_a_Dark_application_starts_dark()
	{
		Run(() => Application.Start(p => new HelloApplication
		{
			RequestedTheme = ApplicationTheme.Dark,
			Launched = app =>
			{
				var check = new CheckBox();
				var text = new TextBox();
				var host = new StackPanel();
				host.Children.Add(check);
				Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Dark),
					PeerColor(((WpfC.Control)check.Peer).Foreground));
				Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Dark),
					PeerColor(((WpfC.Control)text.Peer).Background));
				app.Exit();
			},
		}));
	}

	[Fact]
	public void HyperlinkButton_is_flat_with_the_accent_text_colour()
	{
		Run(() =>
		{
			var link = new HyperlinkButton();
			new StackPanel().Children.Add(link);
			Assert.Equal(Resource("AccentTextFillColorPrimaryBrush", ElementTheme.Light),
				((Microsoft.UI.Xaml.Media.SolidColorBrush)link.Foreground).Color.ToWpf());
			Assert.Equal(Resource("SubtleFillColorTransparentBrush", ElementTheme.Light),
				((Microsoft.UI.Xaml.Media.SolidColorBrush)link.Background).Color.ToWpf());
			Assert.Equal(Resource("SubtleFillColorTransparentBrush", ElementTheme.Light),
				((Microsoft.UI.Xaml.Media.SolidColorBrush)link.BorderBrush).Color.ToWpf());
		});
	}

	// ---- real allocation ----

	[Fact]
	public void The_input_controls_get_real_GTK_allocations_in_a_stack()
	{
		Run(() =>
		{
			var panel = new StackPanel { Spacing = 6 };
			var controls = new FrameworkElement[]
			{
				new TextBox { Text = "text" },
				new CheckBox { Content = "check" },
				new RadioButton { Content = "radio" },
				new ToggleButton { Content = "toggle" },
				new HyperlinkButton { Content = "link" },
				new Slider(),
				new ProgressBar { Value = 30 },
				new ToggleSwitch(),
				new PasswordBox(),
			};
			foreach (var control in controls)
				panel.Children.Add(control);
			using var harness = new LayoutHarness(panel, 320, 600);
			foreach (var control in controls)
			{
				var rect = harness.Allocation(control);
				// 3 px: the real ProgressBar (and its capture in docs/winui/reference) is 3 high.
				Assert.True(rect.Width > 20 && rect.Height >= 3, control.GetType().Name + " " + rect);
			}
			// The controls stack top to bottom without overlapping.
			double bottom = 0;
			foreach (var control in controls)
			{
				var rect = harness.Allocation(control);
				Assert.True(rect.Y >= bottom - 0.5, control.GetType().Name + " " + rect);
				bottom = rect.Y + rect.Height;
			}
		});
	}
}
