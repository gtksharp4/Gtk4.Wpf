using System;
using System.Collections.Generic;
using Microsoft.UI.Content;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>The Microsoft.UI.Input sources of an island: keyboard, pointer, focus, cursors, predictor.</summary>
public class InputSourceTests : GtkTestBase
{
	static (Window Window, ContentIsland Island, Button Button) Host()
	{
		var button = new Button();
		var window = new Window { NoActivate = true, Content = new StackPanel { Children = { button } } };
		return (window, window.Content.XamlRoot.ContentIsland, button);
	}

	[Fact]
	public void The_keyboard_source_raises_key_events_before_the_elements_and_handled_keeps_them_away()
	{
		Run(() =>
		{
			var (window, island, button) = Host();
			var source = InputKeyboardSource.GetForIsland(island);
			Assert.Same(source, InputKeyboardSource.GetForIsland(island));
			var log = new List<string>();
			source.KeyDown += (s, e) =>
			{
				log.Add("source down " + e.VirtualKey + " " + e.KeyStatus.IsKeyReleased);
				e.Handled = e.VirtualKey == VirtualKey.F5;
			};
			source.KeyUp += (s, e) => log.Add("source up " + e.VirtualKey + " " + e.KeyStatus.IsKeyReleased);
			button.KeyDown += (s, e) => log.Add("element down " + e.Key);
			button.Peer.RaiseKeyDownForTest(WpfInput.Key.F4);
			button.Peer.RaiseKeyUpForTest(WpfInput.Key.F4);
			button.Peer.RaiseKeyDownForTest(WpfInput.Key.F5);
			Assert.Equal(new[]
			{
				"source down F4 False", "element down F4", "source up F4 True", "source down F5 False",
			}, log);
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.F5);
		});
	}

	[Fact]
	public void Alt_keys_are_system_keys_and_the_Apps_key_raises_ContextMenuKey()
	{
		Run(() =>
		{
			var (window, island, button) = Host();
			var source = InputKeyboardSource.GetForIsland(island);
			var log = new List<string>();
			source.KeyDown += (s, e) => log.Add("down " + e.VirtualKey);
			source.SystemKeyDown += (s, e) => log.Add("system down " + e.VirtualKey + " " + e.KeyStatus.IsMenuKeyDown);
			source.SystemKeyUp += (s, e) => log.Add("system up " + e.VirtualKey);
			source.ContextMenuKey += (s, e) => log.Add("menu");
			try
			{
				button.Peer.RaiseKeyDownForTest(WpfInput.Key.X, WpfInput.ModifierKeys.Alt);
				button.Peer.RaiseKeyUpForTest(WpfInput.Key.X, WpfInput.ModifierKeys.Alt);
				button.Peer.RaiseKeyDownForTest(WpfInput.Key.Apps);
				button.Peer.RaiseKeyDownForTest(WpfInput.Key.F10, WpfInput.ModifierKeys.Shift);
			}
			finally
			{
				WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.None;
			}
			Assert.Equal(new[]
			{
				"system down X True", "system up X", "down Application", "menu", "system down F10 False", "menu",
			}, log);
		});
	}

	[Fact]
	public void The_keyboard_source_reports_typed_characters_and_key_states()
	{
		Run(() =>
		{
			var (window, island, button) = Host();
			var source = InputKeyboardSource.GetForIsland(island);
			var typed = new List<uint>();
			source.CharacterReceived += (s, e) => typed.Add(e.KeyCode);
			button.Peer.DispatchGtkKeyPressed(0x68, 0, Environment.TickCount);
			button.Peer.DispatchGtkKeyPressed(0x69, 0, Environment.TickCount);
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.H);
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.I);
			Assert.Equal(new uint[] { 'h', 'i' }, typed);
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.A);
			Assert.Equal(VirtualKeyStates.None, source.GetKeyState(VirtualKey.A));
			WpfInput.Keyboard.SetKeyDown(WpfInput.Key.A);
			try
			{
				Assert.Equal(VirtualKeyStates.Down, source.GetKeyState(VirtualKey.A));
				Assert.Equal(VirtualKeyStates.Down, source.GetCurrentKeyState(VirtualKey.A));
			}
			finally
			{
				WpfInput.Keyboard.SetKeyUp(WpfInput.Key.A);
			}
			Assert.Throws<ArgumentNullException>(() => InputKeyboardSource.GetForIsland(null!));
		});
	}

	[Fact]
	public void The_pointer_source_raises_pointer_events_before_the_elements_and_handled_stops_them()
	{
		Run(() =>
		{
			var (window, island, button) = Host();
			var source = InputPointerSource.GetForIsland(island);
			Assert.Same(source, InputPointerSource.GetForIsland(island));
			Assert.Equal(InputPointerSourceDeviceKinds.Mouse, source.DeviceKinds);
			var log = new List<string>();
			bool handle = false;
			source.PointerPressed += (s, e) =>
			{
				log.Add("source pressed " + e.CurrentPoint.Properties.PointerUpdateKind);
				e.Handled = handle;
			};
			source.PointerReleased += (s, e) => log.Add("source released " + e.CurrentPoint.Properties.PointerUpdateKind);
			source.PointerMoved += (s, e) => log.Add("source moved " + e.CurrentPoint.Position.X);
			button.PointerPressed += (s, e) => log.Add("element pressed");
			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 6), 1, true);
			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 6), 1, false);
			handle = true;
			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 6), 1, true);
			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 6), 1, false);
			Assert.Equal(new[]
			{
				"source pressed LeftButtonPressed", "element pressed", "source released LeftButtonReleased",
				"source pressed LeftButtonPressed", "source released LeftButtonReleased",
			}, log);
		});
	}

	[Fact]
	public void Pointer_event_args_carry_the_point_modifiers_and_a_transformed_point()
	{
		Run(() =>
		{
			var (window, island, button) = Host();
			var source = InputPointerSource.GetForIsland(island);
			PointerEventArgs? seen = null;
			source.PointerMoved += (s, e) => seen = e;
			WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.Shift;
			try
			{
				button.Peer.RaiseMouseMove(new Wpf.Point(3, 4));
			}
			finally
			{
				WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.None;
			}
			Assert.NotNull(seen);
			Assert.Equal(VirtualKeyModifiers.Shift, seen!.KeyModifiers);
			Assert.Single(seen.GetIntermediatePoints());
			var shifted = seen.GetIntermediateTransformedPoints(new Shift());
			Assert.Equal(seen.CurrentPoint.Position.X + 10, shifted[0].Position.X);
			Assert.Throws<ArgumentNullException>(() => seen.GetIntermediateTransformedPoints(null!));
		});
	}

	sealed class Shift : IPointerPointTransform
	{
		public IPointerPointTransform Inverse => this;

		public bool TryTransform(Point inPoint, out Point outPoint)
		{
			outPoint = new Point(inPoint.X + 10, inPoint.Y);
			return true;
		}

		public bool TryTransformBounds(Rect inRect, out Rect outRect)
		{
			outRect = inRect;
			return true;
		}
	}

	[Fact]
	public void The_pointer_source_cursor_is_the_cursor_of_the_window_content()
	{
		Run(() =>
		{
			var (window, island, button) = Host();
			var source = InputPointerSource.GetForIsland(island);
			var hand = InputSystemCursor.Create(InputSystemCursorShape.Hand);
			source.Cursor = hand;
			Assert.Same(hand, source.Cursor);
			Assert.Equal("pointer", window.Peer.Cursor!.ToString());
			source.Cursor = null!;
			Assert.Null(window.Peer.Cursor);
		});
	}

	[Fact]
	public void The_focus_controller_follows_the_focus_of_the_window_and_sets_it()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var first = new Button();
			var second = new Button();
			panel.Children.Add(first);
			panel.Children.Add(second);
			var window = new Window { NoActivate = true, Content = panel };
			var island = panel.XamlRoot.ContentIsland;
			var controller = InputFocusController.GetForIsland(island);
			Assert.Same(controller, InputFocusController.GetForIsland(island));
			(FocusManager.GetFocusedElement() as UIElement)?.Peer.SetFocusedInternal(false);
			var log = new List<string>();
			controller.GotFocus += (s, e) => log.Add("got");
			controller.LostFocus += (s, e) => log.Add("lost");
			Assert.False(controller.HasFocus);
			Assert.True(controller.TrySetFocus());
			Assert.True(controller.HasFocus);
			Assert.Same(first, FocusManager.GetFocusedElement());
			Assert.False(controller.ShouldShowKeyboardCues);
			Assert.True(first.Focus(FocusState.Keyboard));
			Assert.True(controller.ShouldShowKeyboardCues);
			second.Focus(FocusState.Programmatic);
			Assert.True(controller.TrySetFocus());
			Assert.Same(second, FocusManager.GetFocusedElement());
			second.Peer.SetFocusedInternal(false);
			Assert.False(controller.HasFocus);
			Assert.True(controller.TrySetFocus());
			Assert.Same(second, FocusManager.GetFocusedElement());
			second.Peer.SetFocusedInternal(false);
			Assert.False(controller.HasFocus);
			Assert.Equal(new[] { "got", "lost", "got", "lost" }, log);
		});
	}

	[Fact]
	public void DepartFocus_asks_the_parent_island_which_moves_focus_into_its_content_unless_a_handler_answers()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var first = new Button();
			var last = new Button();
			panel.Children.Add(first);
			panel.Children.Add(last);
			var window = new Window { NoActivate = true, Content = panel };
			var parent = panel.XamlRoot.ContentIsland;
			var compositor = window.Compositor;
			var link = ChildSiteLink.Create(parent, compositor.CreateContainerVisual());
			var child = ContentIsland.Create(compositor.CreateContainerVisual());
			link.Connect(child);
			var childController = InputFocusController.GetForIsland(child);
			var parentController = InputFocusController.GetForIsland(parent);
			(FocusManager.GetFocusedElement() as UIElement)?.Peer.SetFocusedInternal(false);
			Assert.Equal(FocusNavigationResult.Moved,
				childController.DepartFocus(FocusNavigationRequest.Create(FocusNavigationReason.Last)));
			Assert.Same(last, FocusManager.GetFocusedElement());
			Assert.Equal(FocusNavigationResult.Moved,
				childController.DepartFocus(FocusNavigationRequest.Create(FocusNavigationReason.First)));
			Assert.Same(first, FocusManager.GetFocusedElement());
			var seen = new List<FocusNavigationReason>();
			parentController.NavigateFocusRequested += (s, e) =>
			{
				seen.Add(e.Request.Reason);
				e.Result = FocusNavigationResult.NotMoved;
			};
			last.Focus(FocusState.Programmatic);
			Assert.Equal(FocusNavigationResult.NotMoved,
				childController.DepartFocus(FocusNavigationRequest.Create(FocusNavigationReason.First)));
			Assert.Equal(new[] { FocusNavigationReason.First }, seen);
			Assert.Same(last, FocusManager.GetFocusedElement());
			// An island with no parent has nothing to depart to.
			Assert.Equal(FocusNavigationResult.NotMoved,
				parentController.DepartFocus(FocusNavigationRequest.Create(FocusNavigationReason.First)));
			last.Peer.SetFocusedInternal(false);
			Assert.Throws<ArgumentNullException>(() => childController.DepartFocus(null!));
		});
	}

	[Fact]
	public void FocusNavigationRequest_keeps_its_reason_hint_and_correlation()
	{
		var id = Guid.NewGuid();
		var request = FocusNavigationRequest.Create(FocusNavigationReason.Right, new Rect(1, 2, 3, 4), id);
		Assert.Equal(FocusNavigationReason.Right, request.Reason);
		Assert.Equal(new Rect(1, 2, 3, 4), request.HintRect);
		Assert.Equal(id, request.CorrelationId);
		Assert.Null(FocusNavigationRequest.Create(FocusNavigationReason.First).HintRect);
	}

	[Fact]
	public void Desktop_resource_cursors_show_the_matching_system_cursor_and_unknown_ones_the_arrow()
	{
		Run(() =>
		{
			var byId = InputDesktopResourceCursor.Create(32649);
			Assert.Equal(32649u, byId.ResourceId);
			Assert.Null(byId.ModuleName);
			var element = new CursorCanvasProbe();
			element.Set(byId);
			Assert.Equal("pointer", element.Peer.Cursor!.ToString());
			element.Set(InputDesktopResourceCursor.CreateFromModule("shell32.dll", 7));
			Assert.Equal("default", element.Peer.Cursor!.ToString());
			var named = InputDesktopNamedResourceCursor.Create("idc_ibeam");
			Assert.Equal("idc_ibeam", named.ResourceName);
			element.Set(named);
			Assert.Equal("text", element.Peer.Cursor!.ToString());
			element.Set(InputDesktopNamedResourceCursor.CreateFromModule("app.exe", "MYCURSOR"));
			Assert.Equal("default", element.Peer.Cursor!.ToString());
			Assert.Equal("app.exe", InputDesktopNamedResourceCursor.CreateFromModule("app.exe", "x").ModuleName);
			Assert.Throws<ArgumentNullException>(() => InputDesktopNamedResourceCursor.Create(null!));
		});
	}

	sealed class CursorCanvasProbe : Canvas
	{
		public void Set(InputCursor cursor) => ProtectedCursor = cursor;
	}

	[Fact]
	public void The_pointer_predictor_has_no_prediction_and_keeps_the_prediction_time()
	{
		Run(() =>
		{
			var (window, island, button) = Host();
			var source = InputPointerSource.GetForIsland(island);
			PointerPoint? point = null;
			source.PointerMoved += (s, e) => point = e.CurrentPoint;
			button.Peer.RaiseMouseMove(new Wpf.Point(1, 1));
			using var predictor = PointerPredictor.CreateForInputPointerSource(source);
			Assert.Empty(predictor.GetPredictedPoints(point!));
			predictor.PredictionTime = TimeSpan.FromMilliseconds(30);
			Assert.Equal(TimeSpan.FromMilliseconds(30), predictor.PredictionTime);
			Assert.Throws<ArgumentNullException>(() => PointerPredictor.CreateForInputPointerSource(null!));
		});
	}

	[Fact]
	public void PhysicalKeyStatus_compares_by_value_and_the_enums_have_the_WinUI_values()
	{
		var a = new PhysicalKeyStatus(1, 2, true, false, true, false);
		Assert.Equal(a, new PhysicalKeyStatus(1, 2, true, false, true, false));
		Assert.NotEqual(a, default);
		Assert.True(a == new PhysicalKeyStatus(1, 2, true, false, true, false));
		Assert.Equal(2, (int)VirtualKeyStates.Locked);
		Assert.Equal(4, (int)InputPointerSourceDeviceKinds.Mouse);
		Assert.Equal(2, (int)FocusNavigationResult.NoFocusableElements);
		Assert.Equal(7, (int)FocusNavigationReason.Down);
	}
}
