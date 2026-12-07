using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The Fluent default templates of the button family: parts, visual states reached by synthetic routing, colours per
/// state and theme, replacement by user styles and templates, and the pixels at rest.
/// </summary>
public class FluentButtonTemplateTests : GtkTestBase
{
	static readonly System.Windows.Point Origin = new System.Windows.Point(3, 3);

	static Windows.UI.Color ColorOf(Brush? brush) => ((SolidColorBrush)brush!).Color;

	static Windows.UI.Color Resource(string key, ElementTheme theme)
	{
		Assert.True(FluentResources.TryGet(key, theme, out var brush), key);
		return ((SolidColorBrush)brush).Color;
	}

	static StackPanel Host(ElementTheme theme, params UIElement[] children)
	{
		var host = new StackPanel { RequestedTheme = theme };
		foreach (var child in children)
			host.Children.Add(child);
		return host;
	}

	static StackPanel Host(params UIElement[] children) => Host(ElementTheme.Light, children);

	static FrameworkElement Part(Control control, string name) =>
		(FrameworkElement)control.TemplateRoot!.FindName(name);

	static IList<VisualStateGroup> Groups(Control control) => VisualStateManager.GetVisualStateGroups(control.TemplateRoot!);

	static string[] StateNames(Control control, string group) =>
		Groups(control).Single(g => g.Name == group).States.Select(s => s.Name).ToArray();

	static string Current(Control control, string group) =>
		Groups(control).Single(g => g.Name == group).CurrentState?.Name ?? "";

	static void Enter(Control c) => c.Peer.SimulateMouseEnterForTest();

	static void Leave(Control c) => c.Peer.SimulateMouseLeaveForTest();

	static void Press(Control c) => c.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, Origin, 1, true);

	static void Release(Control c) => c.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, Origin, 1, false);

	// ---- parts ----

	[Fact]
	public void A_Button_in_a_tree_gets_the_default_template_with_the_Fluent_values()
	{
		Run(() =>
		{
			var button = new Button { Content = "go" };
			Host(button);
			Assert.NotNull(button.Template);
			Assert.NotNull(button.TemplateRoot);
			var presenter = (ContentPresenter)Part(button, "ContentPresenter");
			var chrome = (Border)Part(button, "Chrome");
			Assert.Equal("go", presenter.Content);
			Assert.Equal(new CornerRadius(4), chrome.CornerRadius);
			Assert.Equal(new Thickness(1), chrome.BorderThickness);
			Assert.Equal(new Thickness(11, 5, 11, 6), presenter.Padding);
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Light), ColorOf(chrome.Background));
			Assert.Equal(HorizontalAlignment.Left, button.HorizontalAlignment);
			Assert.Equal(VerticalAlignment.Center, button.VerticalAlignment);
		});
	}

	public static IEnumerable<object[]> Controls() => new[]
	{
		new object[] { "Button", new[] { "LayoutRoot", "Chrome", "ContentPresenter", "FocusVisualPrimary", "FocusVisualSecondary" } },
		new object[] { "RepeatButton", new[] { "LayoutRoot", "Chrome", "ContentPresenter", "FocusVisualPrimary" } },
		new object[] { "HyperlinkButton", new[] { "LayoutRoot", "Chrome", "ContentPresenter", "FocusVisualSecondary" } },
		new object[] { "ToggleButton", new[] { "LayoutRoot", "Chrome", "ContentPresenter", "FocusVisualPrimary" } },
		new object[] { "CheckBox", new[] { "RootGrid", "NormalRectangle", "CheckGlyph", "IndeterminateGlyph", "ContentPresenter", "FocusVisualPrimary" } },
		new object[] { "RadioButton", new[] { "RootGrid", "OuterEllipse", "CheckOuterEllipse", "CheckGlyph", "PressedCheckGlyph", "ContentPresenter", "FocusVisualSecondary" } },
	};

	static Control Make(string name) => name switch
	{
		"Button" => new Button { Content = "x" },
		"RepeatButton" => new RepeatButton { Content = "x" },
		"HyperlinkButton" => new HyperlinkButton { Content = "x" },
		"ToggleButton" => new ToggleButton { Content = "x" },
		"CheckBox" => new CheckBox { Content = "x" },
		_ => new RadioButton { Content = "x" },
	};

	[Theory]
	[MemberData(nameof(Controls))]
	public void Every_template_has_the_parts_of_the_WinUI_template(string name, string[] parts)
	{
		Run(() =>
		{
			var control = Make(name);
			Host(control);
			Assert.NotNull(control.TemplateRoot);
			foreach (var part in parts)
				Assert.NotNull(control.TemplateRoot!.FindName(part));
			Assert.IsType<ContentPresenter>(Part(control, "ContentPresenter"));
		});
	}

	[Fact]
	public void The_state_groups_and_states_carry_the_names_of_the_WinUI_templates()
	{
		Run(() =>
		{
			var common = new[] { "Normal", "PointerOver", "Pressed", "Disabled" };
			var button = new Button();
			var repeat = new RepeatButton();
			var link = new HyperlinkButton();
			var toggle = new ToggleButton();
			var check = new CheckBox();
			var radio = new RadioButton();
			Host(button, repeat, link, toggle, check, radio);
			Assert.Equal(common, StateNames(button, "CommonStates"));
			Assert.Equal(common, StateNames(repeat, "CommonStates"));
			Assert.Equal(common, StateNames(link, "CommonStates"));
			Assert.Equal(common.Concat(new[]
				{ "Checked", "CheckedPointerOver", "CheckedPressed", "CheckedDisabled",
				"Indeterminate", "IndeterminatePointerOver", "IndeterminatePressed", "IndeterminateDisabled" }),
				StateNames(toggle, "CommonStates"));
			Assert.Equal(new[]
				{ "UncheckedNormal", "UncheckedPointerOver", "UncheckedPressed", "UncheckedDisabled",
				"CheckedNormal", "CheckedPointerOver", "CheckedPressed", "CheckedDisabled",
				"IndeterminateNormal", "IndeterminatePointerOver", "IndeterminatePressed", "IndeterminateDisabled" },
				StateNames(check, "CombinedStates"));
			Assert.Equal(common, StateNames(radio, "CommonStates"));
			Assert.Equal(new[] { "Checked", "Unchecked", "Indeterminate" }, StateNames(radio, "CheckStates"));
			foreach (var control in new Control[] { button, repeat, link, toggle, check, radio })
				Assert.Equal(new[] { "Focused", "Unfocused", "PointerFocused" }.OrderBy(n => n),
					StateNames(control, "FocusStates").OrderBy(n => n));
		});
	}

	// ---- every visual state, reached through the pointer, IsChecked and IsEnabled ----

	[Fact]
	public void A_Button_RepeatButton_and_HyperlinkButton_walk_the_common_states()
	{
		Run(() =>
		{
			foreach (Control control in new Control[] { new Button(), new RepeatButton(), new HyperlinkButton() })
			{
				Host(control);
				Assert.Equal("Normal", Current(control, "CommonStates"));
				Enter(control);
				Assert.Equal("PointerOver", Current(control, "CommonStates"));
				Press(control);
				Assert.Equal("Pressed", Current(control, "CommonStates"));
				Release(control);
				Assert.Equal("PointerOver", Current(control, "CommonStates"));
				Leave(control);
				Assert.Equal("Normal", Current(control, "CommonStates"));
				control.IsEnabled = false;
				Assert.Equal("Disabled", Current(control, "CommonStates"));
				control.IsEnabled = true;
				Assert.Equal("Normal", Current(control, "CommonStates"));
			}
		});
	}

	[Fact]
	public void A_ToggleButton_walks_the_combined_states_of_its_three_check_states()
	{
		Run(() =>
		{
			var toggle = new ToggleButton { IsThreeState = true };
			Host(toggle);
			foreach (var (check, prefix) in new (bool?, string)[] { (false, ""), (true, "Checked"), (null, "Indeterminate") })
			{
				toggle.IsChecked = check;
				Assert.Equal(prefix.Length == 0 ? "Normal" : prefix, Current(toggle, "CommonStates"));
				Enter(toggle);
				Assert.Equal(prefix + "PointerOver", Current(toggle, "CommonStates"));
				Press(toggle);
				Assert.Equal(prefix + "Pressed", Current(toggle, "CommonStates"));
				Release(toggle);
				Leave(toggle);
				toggle.IsEnabled = false;
				Assert.Equal(prefix + "Disabled", Current(toggle, "CommonStates"));
				toggle.IsEnabled = true;
			}
		});
	}

	[Fact]
	public void A_CheckBox_walks_the_twelve_combined_states()
	{
		Run(() =>
		{
			var box = new CheckBox { IsThreeState = true };
			Host(box);
			foreach (var (check, prefix) in new (bool?, string)[] { (false, "Unchecked"), (true, "Checked"), (null, "Indeterminate") })
			{
				box.IsChecked = check;
				Assert.Equal(prefix + "Normal", Current(box, "CombinedStates"));
				Enter(box);
				Assert.Equal(prefix + "PointerOver", Current(box, "CombinedStates"));
				Press(box);
				Assert.Equal(prefix + "Pressed", Current(box, "CombinedStates"));
				Release(box);
				Leave(box);
				box.IsEnabled = false;
				Assert.Equal(prefix + "Disabled", Current(box, "CombinedStates"));
				box.IsEnabled = true;
			}
		});
	}

	[Fact]
	public void The_CheckBox_shows_the_check_the_dash_or_nothing_and_the_Indeterminate_dash_is_centred()
	{
		Run(() =>
		{
			var box = new CheckBox { IsThreeState = true };
			Host(box);
			var check = (Polyline)Part(box, "CheckGlyph");
			var dash = (Polyline)Part(box, "IndeterminateGlyph");
			Assert.Equal((0.0, 0.0), (check.Opacity, dash.Opacity));
			box.IsChecked = true;
			Assert.Equal((1.0, 0.0), (check.Opacity, dash.Opacity));
			box.IsChecked = null;
			Assert.Equal((0.0, 1.0), (check.Opacity, dash.Opacity));
			box.IsChecked = false;
			Assert.Equal((0.0, 0.0), (check.Opacity, dash.Opacity));
		});
	}

	[Fact]
	public void A_RadioButton_walks_the_common_and_the_check_states_and_shows_the_pressed_dot()
	{
		Run(() =>
		{
			var radio = new RadioButton();
			Host(radio);
			Assert.Equal(("Normal", "Unchecked"), (Current(radio, "CommonStates"), Current(radio, "CheckStates")));
			Enter(radio);
			Assert.Equal("PointerOver", Current(radio, "CommonStates"));
			Press(radio);
			Assert.Equal("Pressed", Current(radio, "CommonStates"));
			Assert.Equal(1.0, Part(radio, "PressedCheckGlyph").Opacity);
			Release(radio);
			Leave(radio);
			radio.IsChecked = true;
			Assert.Equal("Checked", Current(radio, "CheckStates"));
			Assert.Equal((1.0, 1.0, 0.0), (Part(radio, "CheckGlyph").Opacity, Part(radio, "CheckOuterEllipse").Opacity,
				Part(radio, "OuterEllipse").Opacity));
			radio.IsEnabled = false;
			Assert.Equal("Disabled", Current(radio, "CommonStates"));
			radio.IsEnabled = true;
			radio.IsChecked = false;
			Assert.Equal("Unchecked", Current(radio, "CheckStates"));
			Assert.Equal(0.0, Part(radio, "CheckGlyph").Opacity);
		});
	}

	[Fact]
	public void Keyboard_focus_shows_the_two_pixel_Fluent_focus_visual_and_pointer_focus_does_not()
	{
		Run(() =>
		{
			var button = new Button { Content = "f" };
			Host(button);
			var primary = (Border)Part(button, "FocusVisualPrimary");
			var secondary = (Border)Part(button, "FocusVisualSecondary");
			Assert.Equal(new Thickness(2), primary.BorderThickness);
			Assert.Equal(new Thickness(1), secondary.BorderThickness);
			Assert.Equal(Visibility.Collapsed, primary.Visibility);
			Assert.Equal(Resource("FocusStrokeColorOuterBrush", ElementTheme.Light), ColorOf(primary.BorderBrush));
			Assert.Equal(Resource("FocusStrokeColorInnerBrush", ElementTheme.Light), ColorOf(secondary.BorderBrush));
			VisualStateManager.GoToState(button, "Focused", false);
			Assert.Equal((Visibility.Visible, Visibility.Visible), (primary.Visibility, secondary.Visibility));
			VisualStateManager.GoToState(button, "PointerFocused", false);
			Assert.Equal(Visibility.Collapsed, primary.Visibility);
		});
	}

	// ---- colours per state and theme ----

	static void AssertButtonColours(Button button, ElementTheme theme)
	{
		var chrome = (Border)Part(button, "Chrome");
		var label = (ContentPresenter)Part(button, "ContentPresenter");
		void Expect(string state, string background, string foreground, string border)
		{
			VisualStateManager.GoToState(button, state, false);
			Assert.Equal(Resource(background, theme), ColorOf(chrome.Background));
			Assert.Equal(Resource(foreground, theme), ColorOf(label.Foreground));
			Assert.Equal(Resource(border, theme), ColorOf(chrome.BorderBrush));
		}
		Expect("Normal", "ControlFillColorDefaultBrush", "TextFillColorPrimaryBrush", "ControlStrokeColorDefaultBrush");
		Expect("PointerOver", "ControlFillColorSecondaryBrush", "TextFillColorPrimaryBrush", "ControlStrokeColorDefaultBrush");
		Expect("Pressed", "ControlFillColorTertiaryBrush", "TextFillColorSecondaryBrush", "ControlStrokeColorDefaultBrush");
		Expect("Disabled", "ControlFillColorDisabledBrush", "TextFillColorDisabledBrush", "ControlStrokeColorDefaultBrush");
	}

	[Theory]
	[InlineData(ElementTheme.Light)]
	[InlineData(ElementTheme.Dark)]
	public void A_Button_takes_the_colours_of_each_state_from_the_theme(ElementTheme theme)
	{
		Run(() =>
		{
			var button = new Button { Content = "c" };
			Host(theme, button);
			Assert.Equal(theme, button.ActualTheme);
			AssertButtonColours(button, theme);
		});
	}

	[Fact]
	public void The_colours_follow_a_theme_change_including_the_active_state()
	{
		Run(() =>
		{
			var button = new Button { Content = "c" };
			var host = Host(ElementTheme.Light, button);
			var chrome = (Border)Part(button, "Chrome");
			Enter(button);
			Assert.Equal(Resource("ControlFillColorSecondaryBrush", ElementTheme.Light), ColorOf(chrome.Background));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal("PointerOver", Current(button, "CommonStates"));
			Assert.Equal(Resource("ControlFillColorSecondaryBrush", ElementTheme.Dark), ColorOf(chrome.Background));
			Leave(button);
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Dark), ColorOf(chrome.Background));
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Dark), ColorOf(button.Background));
			host.RequestedTheme = ElementTheme.Light;
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Light), ColorOf(chrome.Background));
		});
	}

	[Theory]
	[InlineData(ElementTheme.Light)]
	[InlineData(ElementTheme.Dark)]
	public void A_ToggleButton_is_accent_filled_when_checked_and_follows_the_state_colours(ElementTheme theme)
	{
		Run(() =>
		{
			var toggle = new ToggleButton { Content = "t", IsChecked = true };
			Host(theme, toggle);
			var chrome = (Border)Part(toggle, "Chrome");
			var label = (ContentPresenter)Part(toggle, "ContentPresenter");
			Assert.Equal(Resource("AccentFillColorDefaultBrush", theme), ColorOf(chrome.Background));
			Assert.Equal(Resource("TextOnAccentFillColorPrimaryBrush", theme), ColorOf(label.Foreground));
			Enter(toggle);
			Assert.Equal(Resource("AccentFillColorSecondaryBrush", theme), ColorOf(chrome.Background));
			Press(toggle);
			Assert.Equal(Resource("AccentFillColorTertiaryBrush", theme), ColorOf(chrome.Background));
			Release(toggle);
			Leave(toggle);
			toggle.IsEnabled = false;
			Assert.Equal(Resource("AccentFillColorDisabledBrush", theme), ColorOf(chrome.Background));
			toggle.IsEnabled = true;
			toggle.IsChecked = false;
			Assert.Equal(Resource("ControlFillColorDefaultBrush", theme), ColorOf(chrome.Background));
			Assert.Equal(Resource("TextFillColorPrimaryBrush", theme), ColorOf(label.Foreground));
		});
	}

	[Theory]
	[InlineData(ElementTheme.Light)]
	[InlineData(ElementTheme.Dark)]
	public void A_CheckBox_box_is_accent_filled_when_checked_and_outlined_when_not(ElementTheme theme)
	{
		Run(() =>
		{
			var box = new CheckBox { Content = "c" };
			Host(theme, box);
			var rectangle = (Rectangle)Part(box, "NormalRectangle");
			var glyph = (Polyline)Part(box, "CheckGlyph");
			Assert.Equal(Resource("ControlAltFillColorSecondaryBrush", theme), ColorOf(rectangle.Fill));
			Assert.Equal(Resource("ControlStrongStrokeColorDefaultBrush", theme), ColorOf(rectangle.Stroke));
			box.IsChecked = true;
			Assert.Equal(Resource("AccentFillColorDefaultBrush", theme), ColorOf(rectangle.Fill));
			Assert.Equal(Resource("AccentFillColorDefaultBrush", theme), ColorOf(rectangle.Stroke));
			Assert.Equal(Resource("TextOnAccentFillColorPrimaryBrush", theme), ColorOf(glyph.Stroke));
			Enter(box);
			Assert.Equal(Resource("AccentFillColorSecondaryBrush", theme), ColorOf(rectangle.Fill));
			Leave(box);
			box.IsEnabled = false;
			Assert.Equal(Resource("TextFillColorDisabledBrush", theme), ColorOf(((ContentPresenter)Part(box, "ContentPresenter")).Foreground));
			box.IsEnabled = true;
			box.IsThreeState = true;
			box.IsChecked = null;
			Assert.Equal(Resource("AccentFillColorDefaultBrush", theme), ColorOf(rectangle.Fill));
			Assert.Equal(Resource("TextOnAccentFillColorPrimaryBrush", theme), ColorOf(((Polyline)Part(box, "IndeterminateGlyph")).Stroke));
		});
	}

	[Theory]
	[InlineData(ElementTheme.Light)]
	[InlineData(ElementTheme.Dark)]
	public void A_RadioButton_ring_is_accent_filled_when_checked_and_the_pressed_dot_shows_while_pressed(ElementTheme theme)
	{
		Run(() =>
		{
			var radio = new RadioButton { Content = "r" };
			Host(theme, radio);
			var outer = (Ellipse)Part(radio, "OuterEllipse");
			var checkedOuter = (Ellipse)Part(radio, "CheckOuterEllipse");
			Assert.Equal(Resource("ControlAltFillColorSecondaryBrush", theme), ColorOf(outer.Fill));
			Assert.Equal(Resource("ControlStrongStrokeColorDefaultBrush", theme), ColorOf(outer.Stroke));
			radio.IsChecked = true;
			Assert.Equal(Resource("AccentFillColorDefaultBrush", theme), ColorOf(checkedOuter.Fill));
			Assert.Equal(1.0, checkedOuter.Opacity);
			Assert.Equal(0.0, outer.Opacity);
			Enter(radio);
			Assert.Equal(Resource("AccentFillColorSecondaryBrush", theme), ColorOf(checkedOuter.Fill));
			Assert.Equal(14.0, ((Ellipse)Part(radio, "CheckGlyph")).Width);
		});
	}

	[Fact]
	public void A_HyperlinkButton_is_accent_text_on_a_transparent_chrome_and_a_RepeatButton_is_a_Fluent_button()
	{
		Run(() =>
		{
			var link = new HyperlinkButton { Content = "l" };
			var repeat = new RepeatButton { Content = "r" };
			Host(link, repeat);
			var chrome = (Border)Part(link, "Chrome");
			Assert.Equal(Resource("AccentTextFillColorPrimaryBrush", ElementTheme.Light), ColorOf(link.Foreground));
			Assert.Equal(Resource("SubtleFillColorTransparentBrush", ElementTheme.Light), ColorOf(chrome.Background));
			Enter(link);
			Assert.Equal(Resource("SubtleFillColorSecondaryBrush", ElementTheme.Light), ColorOf(chrome.Background));
			Assert.Equal(Resource("AccentTextFillColorSecondaryBrush", ElementTheme.Light),
				ColorOf(((ContentPresenter)Part(link, "ContentPresenter")).Foreground));
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Light), ColorOf(((Border)Part(repeat, "Chrome")).Background));
		});
	}

	[Fact]
	public void Every_theme_resource_the_default_templates_name_resolves_in_both_themes()
	{
		var keys = new[]
		{
			FluentButtonsData.ButtonSetters, FluentButtonsData.ButtonStates, FluentButtonsData.RepeatButtonSetters,
			FluentButtonsData.RepeatButtonStates, FluentButtonsData.HyperlinkButtonSetters, FluentButtonsData.HyperlinkButtonStates,
			FluentButtonsData.ToggleButtonSetters, FluentButtonsData.ToggleButtonStates, FluentButtonsData.CheckBoxSetters,
			FluentButtonsData.CheckBoxStates, FluentButtonsData.RadioButtonSetters, FluentButtonsData.RadioButtonStates,
		}.SelectMany(lines => lines).Select(l => l.Split('|').Last()).Where(v => v.StartsWith("@")).Select(v => v.Substring(1)).Distinct();
		var missing = new List<string>();
		foreach (var key in keys)
			foreach (var theme in new[] { ElementTheme.Light, ElementTheme.Dark })
				if (FluentControlResources.Resolve(key, theme) == null)
					missing.Add(theme + ":" + key);
		Assert.True(missing.Count == 0, string.Join(", ", missing));
	}

	// ---- a user style and a user template still win ----

	[Fact]
	public void A_user_Style_replaces_what_it_sets_and_keeps_the_default_template()
	{
		Run(() =>
		{
			var style = new Style(typeof(Button));
			style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Microsoft.UI.Colors.Red)));
			style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(30)));
			var button = new Button { Content = "u", Style = style };
			Host(button);
			var chrome = (Border)Part(button, "Chrome");
			Assert.Equal(Microsoft.UI.Colors.Red, ColorOf(chrome.Background));
			Assert.Equal(new Thickness(30), ((ContentPresenter)Part(button, "ContentPresenter")).Padding);
			Assert.Equal(new CornerRadius(4), chrome.CornerRadius);
			Enter(button);
			Assert.Equal(Resource("ControlFillColorSecondaryBrush", ElementTheme.Light), ColorOf(chrome.Background));
			Leave(button);
			Assert.Equal(Microsoft.UI.Colors.Red, ColorOf(chrome.Background));
		});
	}

	[Fact]
	public void An_implicit_Style_in_the_resources_and_a_local_value_win_over_the_default()
	{
		Run(() =>
		{
			var host = new StackPanel();
			var implicitStyle = new Style(typeof(Button));
			implicitStyle.Setters.Add(new Setter(Control.CornerRadiusProperty, new CornerRadius(12)));
			host.Resources[typeof(Button)] = implicitStyle;
			var plain = new Button { Content = "p" };
			var local = new Button { Content = "l", CornerRadius = new CornerRadius(1) };
			host.Children.Add(plain);
			host.Children.Add(local);
			Assert.Equal(new CornerRadius(12), ((Border)Part(plain, "Chrome")).CornerRadius);
			Assert.Equal(new CornerRadius(1), ((Border)Part(local, "Chrome")).CornerRadius);
		});
	}

	[Fact]
	public void A_user_Template_replaces_the_default_template_and_clearing_it_brings_the_default_back()
	{
		Run(() =>
		{
			var button = new Button { Content = "t" };
			Host(button);
			var defaultRoot = button.TemplateRoot;
			Assert.NotNull(Part(button, "Chrome"));
			button.Template = GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
				new Border { Name = "Mine", Child = new ContentPresenter { Name = "Label" } });
			Assert.NotSame(defaultRoot, button.TemplateRoot);
			Assert.NotNull(button.TemplateRoot!.FindName("Mine"));
			Assert.Null(button.TemplateRoot.FindName("Chrome"));
			button.ClearValue(Control.TemplateProperty);
			Assert.NotNull(Part(button, "Chrome"));
		});
	}

	[Fact]
	public void A_control_derived_from_Button_gets_the_default_template_and_a_DefaultStyleKey_picks_another()
	{
		Run(() =>
		{
			var derived = new DerivedButton { Content = "d" };
			Host(derived);
			Assert.NotNull(derived.TemplateRoot!.FindName("Chrome"));
			var asToggle = new KeyedButton { Content = "k" };
			Host(asToggle);
			Assert.Contains(Groups(asToggle).SelectMany(g => g.States), st => st.Name == "CheckedPointerOver");
			Assert.DoesNotContain(Groups(derived).SelectMany(g => g.States), st => st.Name == "CheckedPointerOver");
		});
	}

	[Fact]
	public void A_theme_change_keeps_the_storyboard_values_of_the_active_state_of_a_user_template()
	{
		Run(() =>
		{
			var red = Windows.UI.Color.FromArgb(255, 200, 0, 0);
			var button = new Button { Content = "u" };
			button.Template = GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
			{
				var chrome = new Border { Name = "Chrome", Child = new ContentPresenter { Name = "Label" } };
				var common = new VisualStateGroup();
				GtkTemplateRuntime.SetName(common, "CommonStates");
				var normal = new VisualState();
				GtkTemplateRuntime.SetName(normal, "Normal");
				var over = new VisualState();
				GtkTemplateRuntime.SetName(over, "PointerOver");
				var frames = new ObjectAnimationUsingKeyFrames();
				Storyboard.SetTargetName(frames, "Chrome");
				Storyboard.SetTargetProperty(frames, "Background");
				frames.KeyFrames.Add(new DiscreteObjectKeyFrame { KeyTime = TimeSpan.Zero, Value = new SolidColorBrush(red) });
				over.Storyboard = new Storyboard();
				over.Storyboard.Children.Add(frames);
				common.States.Add(normal);
				common.States.Add(over);
				VisualStateManager.GetVisualStateGroups(chrome).Add(common);
				return chrome;
			});
			var host = Host(ElementTheme.Light, button);
			var chrome = (Border)button.TemplateRoot!;
			Enter(button);
			Assert.Equal(red, ColorOf(chrome.Background));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal("PointerOver", Current(button, "CommonStates"));
			Assert.Equal(red, ColorOf(chrome.Background));
		});
	}

	[Fact]
	public void A_theme_change_during_a_state_transition_resolves_the_theme_values_of_the_new_state()
	{
		Run(() =>
		{
			AnimationClock.Manual = true;
			try
			{
				var button = new Button { Content = "t" };
				var host = Host(ElementTheme.Light, button);
				var chrome = (Border)Part(button, "Chrome");
				var fade = new DoubleAnimation { To = 0.5, Duration = new Duration(TimeSpan.FromSeconds(10)) };
				Storyboard.SetTargetName(fade, "Chrome");
				Storyboard.SetTargetProperty(fade, "Opacity");
				var transition = new VisualTransition { To = "PointerOver", Storyboard = new Storyboard() };
				transition.Storyboard.Children.Add(fade);
				Groups(button).Single(g => g.Name == "CommonStates").Transitions.Add(transition);
				Enter(button);
				Assert.Equal("PointerOver", Current(button, "CommonStates"));
				host.RequestedTheme = ElementTheme.Dark;
				Assert.Equal(Resource("ControlFillColorSecondaryBrush", ElementTheme.Dark), ColorOf(chrome.Background));
			}
			finally
			{
				AnimationClock.Manual = false;
			}
		});
	}

	[Fact]
	public void A_stock_subclass_without_a_registration_does_not_inherit_the_template_of_its_base()
	{
		Run(() =>
		{
			var bar = new AppBarButton { Label = "x" };
			Host(bar);
			Assert.Null(bar.TemplateRoot);
		});
	}

	sealed class DerivedButton : Button
	{
	}

	sealed class KeyedButton : Button
	{
		public KeyedButton()
		{
			DefaultStyleKey = typeof(ToggleButton);
		}
	}

	// ---- the pixels at rest ----

	// Blends the translucent Fluent fill over the window background, as GTK composites it.
	static (int R, int G, int B) Over(Windows.UI.Color fill, (byte A, byte R, byte G, byte B) below)
	{
		double a = fill.A / 255.0;
		int Mix(byte top, byte bottom) => (int)Math.Round(top * a + bottom * (1 - a));
		return (Mix(fill.R, below.R), Mix(fill.G, below.G), Mix(fill.B, below.B));
	}

	static void AssertPixel(Windows.UI.Color expected, (byte A, byte R, byte G, byte B) actual,
		(byte A, byte R, byte G, byte B) below, string what)
	{
		var want = Over(expected, below);
		Assert.True(Math.Abs(want.R - actual.R) <= 3 && Math.Abs(want.G - actual.G) <= 3 && Math.Abs(want.B - actual.B) <= 3,
			$"{what}: expected rgb{want}, got rgb({actual.R},{actual.G},{actual.B})");
	}

	[Theory]
	[InlineData(ElementTheme.Light)]
	[InlineData(ElementTheme.Dark)]
	public void At_rest_the_buttons_are_painted_in_the_Fluent_fill_colours(ElementTheme theme)
	{
		Run(() =>
		{
			var button = new Button { Content = "Button" };
			var toggle = new ToggleButton { Content = "Toggle" };
			var on = new ToggleButton { Content = "On", IsChecked = true };
			var check = new CheckBox { Content = "Check" };
			var checkedBox = new CheckBox { Content = "Checked", IsChecked = true };
			var radio = new RadioButton { Content = "Radio" };
			var checkedRadio = new RadioButton { Content = "Checked", IsChecked = true };
			var panel = new StackPanel { Spacing = 12, Padding = new Thickness(20), RequestedTheme = theme };
			foreach (var c in new UIElement[] { button, toggle, on, check, checkedBox, radio, checkedRadio })
				panel.Children.Add(c);
			var window = new Window { NoActivate = true, Content = panel };
			window.Activate();
			Assert.True(Pump(() => checkedRadio.Peer.Widget.IsMapped && checkedRadio.Peer.Widget.Width > 0), "not laid out");
			Pump(() => false, 600);
			// Under load the checked states can still be drawing after the fixed wait: capture once the window is still.
			var pixels = WidgetPixels.Capture(window.Peer.Widget);
			TextSettle.Until(() =>
			{
				pixels = WidgetPixels.Capture(window.Peer.Widget);
				var hash = new HashCode();
				for (int y = 0; y < pixels.Height; y += 2)
					for (int x = 0; x < pixels.Width; x += 2)
						hash.Add(pixels.At(x, y));
				return hash.ToHashCode();
			});
			(byte A, byte R, byte G, byte B) At(UIElement part, int dx, int dy)
			{
				Assert.True(part.Peer.Widget.ComputeBounds(window.Peer.Widget, out var b), "no bounds");
				return pixels.At((int)b.X + dx, (int)b.Y + dy);
			}
			var below = At(panel, 2, 2);
			AssertPixel(Resource("ControlFillColorDefaultBrush", theme), At(Part(button, "Chrome"), 5, 12), below, "Button");
			AssertPixel(Resource("ControlFillColorDefaultBrush", theme), At(Part(toggle, "Chrome"), 5, 12), below, "ToggleButton");
			AssertPixel(Resource("AccentFillColorDefaultBrush", theme), At(Part(on, "Chrome"), 5, 12), below, "checked ToggleButton");
			AssertPixel(Resource("ControlAltFillColorSecondaryBrush", theme), At(Part(check, "NormalRectangle"), 4, 10), below, "CheckBox");
			AssertPixel(Resource("AccentFillColorDefaultBrush", theme), At(Part(checkedBox, "NormalRectangle"), 4, 10), below, "checked CheckBox");
			AssertPixel(Resource("ControlAltFillColorSecondaryBrush", theme), At(Part(radio, "OuterEllipse"), 10, 10), below, "RadioButton");
			AssertPixel(Resource("AccentFillColorDefaultBrush", theme), At(Part(checkedRadio, "CheckOuterEllipse"), 3, 10), below, "checked RadioButton");
			window.Close();
		});
	}
}
