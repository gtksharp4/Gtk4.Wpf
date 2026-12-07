using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.Interactions;
using Microsoft.UI.Content;
using Microsoft.UI.Input;
using Microsoft.UI.Input.Interop;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Printing;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;
using Windows.UI.Core;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Win32Interop ids, windows made without a XAML Window, and the startup state.</summary>
public sealed class AppWindowCreateTests : GtkTestBase, IDisposable
{
	readonly FakeMonitors _monitors = new FakeMonitors();

	public AppWindowCreateTests()
	{
		DisplayArea.Source = _monitors;
	}

	public void Dispose() => DisplayArea.Source = new GdkMonitorSource();

	[Fact]
	public void A_display_id_and_its_monitor_handle_map_to_each_other_and_unknown_ones_map_to_nothing()
	{
		Run(() =>
		{
			var id = Win32Interop.GetDisplayIdFromMonitor(new IntPtr(22));
			Assert.Equal(22UL, id.Value);
			Assert.Equal(new IntPtr(22), Win32Interop.GetMonitorFromDisplayId(id));
			Assert.Equal(0UL, Win32Interop.GetDisplayIdFromMonitor(new IntPtr(99)).Value);
			Assert.Equal(0UL, Win32Interop.GetDisplayIdFromMonitor(IntPtr.Zero).Value);
			Assert.Equal(IntPtr.Zero, Win32Interop.GetMonitorFromDisplayId(new DisplayId(99)));
			Assert.Equal(IntPtr.Zero, Win32Interop.GetMonitorFromDisplayId(default));
			Assert.Equal(DisplayArea.GetFromDisplayId(id).DisplayId.Value, id.Value);
		});
	}

	[Fact]
	public void An_icon_handle_given_to_Win32Interop_comes_back_from_its_id_and_a_stranger_id_gives_nothing()
	{
		Run(() =>
		{
			var icon = new IntPtr(0x7777);
			Assert.Equal(IntPtr.Zero, Win32Interop.GetIconFromIconId(new IconId(0x7777)));
			var id = Win32Interop.GetIconIdFromIcon(icon);
			Assert.Equal(0x7777UL, id.Value);
			Assert.Equal(icon, Win32Interop.GetIconFromIconId(id));
			Assert.Equal(0UL, Win32Interop.GetIconIdFromIcon(IntPtr.Zero).Value);
			Assert.Equal(IntPtr.Zero, Win32Interop.GetIconFromIconId(default));
		});
	}

	[Fact]
	public void Create_makes_a_window_with_an_id_that_finds_it_and_Destroy_ends_it()
	{
		Run(() =>
		{
			var window = AppWindow.Create();
			try
			{
				Assert.NotEqual(0UL, window.Id.Value);
				Assert.Same(window, AppWindow.GetFromWindowId(window.Id));
				Assert.NotEqual(IntPtr.Zero, Win32Interop.GetWindowFromWindowId(window.Id));
				Assert.Equal(0UL, window.OwnerWindowId.Value);
				Assert.IsType<OverlappedPresenter>(window.Presenter);
				window.Title = "Standalone";
				Assert.Equal("Standalone", window.Title);
				window.Resize(new SizeInt32(321, 234));
				Assert.Equal(new SizeInt32(321, 234), window.Size);
				Assert.False(window.IsVisible);
				int destroyed = 0;
				window.Destroying += (s, e) => destroyed++;
				window.Destroy();
				Assert.Equal(1, destroyed);
				Assert.Null(AppWindow.GetFromWindowId(window.Id));
				Assert.Equal(IntPtr.Zero, Win32Interop.GetWindowFromWindowId(window.Id));
			}
			finally
			{
				window.Destroy();
			}
		});
	}

	[Fact]
	public void Two_created_windows_have_different_ids()
	{
		Run(() =>
		{
			var one = AppWindow.Create();
			var two = AppWindow.Create();
			try
			{
				Assert.NotEqual(one.Id.Value, two.Id.Value);
				Assert.Same(one, AppWindow.GetFromWindowId(one.Id));
				Assert.Same(two, AppWindow.GetFromWindowId(two.Id));
			}
			finally
			{
				one.Destroy();
				two.Destroy();
			}
		});
	}

	[Fact]
	public void Show_without_activation_makes_it_visible_and_Hide_hides_it()
	{
		Run(() =>
		{
			var window = AppWindow.Create();
			try
			{
				var changes = new List<bool>();
				window.Changed += (s, e) =>
				{
					if (e.DidVisibilityChange)
						changes.Add(window.IsVisible);
				};
				window.Show(false);
				Assert.True(Pump(() => window.IsVisible), "The window was not shown.");
				window.Hide();
				Assert.True(Pump(() => !window.IsVisible), "The window was not hidden.");
				Assert.Equal(new[] { true, false }, changes);
			}
			finally
			{
				window.Destroy();
			}
		});
	}

	[Fact]
	public void A_created_window_takes_the_presenter_and_the_owner_it_is_given()
	{
		Run(() =>
		{
			var owner = new Window { NoActivate = true, Content = new Grid() };
			var presenter = OverlappedPresenter.CreateForDialog();
			var window = AppWindow.Create(presenter, owner.AppWindow.Id);
			try
			{
				Assert.Same(presenter, window.Presenter);
				Assert.Equal(owner.AppWindow.Id.Value, window.OwnerWindowId.Value);
				Assert.False(presenter.IsResizable);
			}
			finally
			{
				window.Destroy();
				owner.Close();
			}
			Assert.Throws<ArgumentException>(() => AppWindow.Create(OverlappedPresenter.Create(), new WindowId(424242)));
		});
	}

	[Fact]
	public void A_window_made_with_a_queue_keeps_it_and_refuses_another()
	{
		Run(() =>
		{
			var created = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread() == null;
			var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()
				?? Microsoft.UI.Dispatching.DispatcherQueue.CreateForCurrentThread();
			var window = AppWindow.Create(OverlappedPresenter.Create(), default, queue);
			try
			{
				Assert.Same(queue, window.DispatcherQueue);
				Assert.Throws<InvalidOperationException>(() => window.AssociateWithDispatcherQueue(queue));
				Assert.Throws<ArgumentNullException>(() => window.AssociateWithDispatcherQueue(null!));
			}
			finally
			{
				window.Destroy();
			}
			var xaml = new Window { NoActivate = true };
			try
			{
				Assert.Throws<InvalidOperationException>(() => xaml.AppWindow.AssociateWithDispatcherQueue(queue));
			}
			finally
			{
				xaml.Close();
				if (created)
					Microsoft.UI.Dispatching.DispatcherQueue.ResetCurrentThread();
			}
		});
	}

	[Fact]
	public void A_window_made_without_a_queue_can_be_given_one_once()
	{
		Run(() =>
		{
			var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()
				?? Microsoft.UI.Dispatching.DispatcherQueue.CreateForCurrentThread();
			Microsoft.UI.Dispatching.DispatcherQueue.ResetCurrentThread();
			var window = AppWindow.Create();
			try
			{
				Assert.Null(window.DispatcherQueue);
				window.AssociateWithDispatcherQueue(queue);
				Assert.Same(queue, window.DispatcherQueue);
				Assert.Throws<InvalidOperationException>(() => window.AssociateWithDispatcherQueue(queue));
			}
			finally
			{
				window.Destroy();
			}
		});
	}

	[Fact]
	public void MoveAndResize_with_a_display_places_the_window_relative_to_that_display()
	{
		Run(() =>
		{
			var window = AppWindow.Create();
			try
			{
				var second = DisplayArea.GetFromDisplayId(new DisplayId(22));
				window.MoveAndResize(new RectInt32(30, 40, 500, 300), second);
				Assert.Equal(new SizeInt32(500, 300), window.Size);
				if (!OperatingSystem.IsWindows())
					Assert.Equal(new PointInt32(1950, 40), window.Position);
				Assert.Throws<ArgumentNullException>(() => window.MoveAndResize(new RectInt32(0, 0, 1, 1), null!));
			}
			finally
			{
				window.Destroy();
			}
		});
	}

	[Fact]
	public void ShowOnceWithRequestedStartupState_shows_the_window_and_later_calls_show_it_again()
	{
		Run(() =>
		{
			var window = AppWindow.Create();
			try
			{
				var state = OverlappedPresenter.RequestedStartupState;
				Assert.Equal(state, OverlappedPresenter.RequestedStartupState);
				window.ShowOnceWithRequestedStartupState();
				Assert.True(Pump(() => window.IsVisible), "The window was not shown.");
				window.Hide();
				Assert.True(Pump(() => !window.IsVisible));
				window.ShowOnceWithRequestedStartupState();
				Assert.True(Pump(() => window.IsVisible), "The second call did not show the window.");
				if (state == OverlappedPresenterState.Restored)
					Assert.Equal(OverlappedPresenterState.Restored, ((OverlappedPresenter)window.Presenter).State);
			}
			finally
			{
				window.Destroy();
			}
		});
	}

	[Theory]
	[InlineData(0u, (ushort)3, OverlappedPresenterState.Restored)]
	[InlineData(1u, (ushort)3, OverlappedPresenterState.Maximized)]
	[InlineData(1u, (ushort)2, OverlappedPresenterState.Minimized)]
	[InlineData(1u, (ushort)6, OverlappedPresenterState.Minimized)]
	[InlineData(1u, (ushort)7, OverlappedPresenterState.Minimized)]
	[InlineData(1u, (ushort)1, OverlappedPresenterState.Restored)]
	[InlineData(1u, (ushort)10, OverlappedPresenterState.Restored)]
	public void The_startup_show_command_maps_to_a_presenter_state_only_when_the_launcher_gave_one(
		uint flags, ushort show, OverlappedPresenterState expected)
	{
		Assert.Equal(expected, StartupState.Map(flags, show));
	}
}

/// <summary>Cursors, pointer points, the pre-translate keyboard source and pen interop.</summary>
public sealed class InputCoverageEightTests : GtkTestBase
{
	sealed class CursorCanvas : Canvas
	{
		public InputCursor? Cursor
		{
			get => ProtectedCursor;
			set => ProtectedCursor = value!;
		}
	}

	[Theory]
	[InlineData(CoreCursorType.Arrow, InputSystemCursorShape.Arrow)]
	[InlineData(CoreCursorType.Hand, InputSystemCursorShape.Hand)]
	[InlineData(CoreCursorType.IBeam, InputSystemCursorShape.IBeam)]
	[InlineData(CoreCursorType.SizeNorthwestSoutheast, InputSystemCursorShape.SizeNorthwestSoutheast)]
	[InlineData(CoreCursorType.UniversalNo, InputSystemCursorShape.UniversalNo)]
	[InlineData(CoreCursorType.Person, InputSystemCursorShape.Person)]
	public void A_core_cursor_of_a_standard_type_is_the_system_cursor_of_that_shape(
		CoreCursorType type, InputSystemCursorShape shape)
	{
		Run(() =>
		{
			var cursor = InputCursor.CreateFromCoreCursor(new CoreCursor(type, 0));
			Assert.Equal(shape, Assert.IsType<InputSystemCursor>(cursor).CursorShape);
		});
	}

	[Fact]
	public void A_custom_core_cursor_is_a_custom_cursor_that_shows_the_arrow()
	{
		Run(() =>
		{
			var cursor = InputCursor.CreateFromCoreCursor(new CoreCursor(CoreCursorType.Custom, 301));
			Assert.IsAssignableFrom<InputCustomCursor>(cursor);
			var element = new CursorCanvas { Cursor = cursor };
			Assert.Equal("default", element.Peer.Cursor!.ToString());
			Assert.Throws<ArgumentNullException>(() => InputCursor.CreateFromCoreCursor(null!));
			Assert.Throws<ArgumentException>(
				() => InputCursor.CreateFromCoreCursor(new CoreCursor((CoreCursorType)99, 0)));
		});
	}

	[Fact]
	public void The_current_point_of_the_mouse_follows_the_button_state_and_other_pointers_do_not_exist()
	{
		Run(() =>
		{
			var point = PointerPoint.GetCurrentPoint(1);
			Assert.Equal(1u, point.PointerId);
			Assert.Equal(PointerDeviceType.Mouse, point.PointerDeviceType);
			Assert.Equal(WpfInput.Mouse.LeftButton == WpfInput.MouseButtonState.Pressed, point.Properties.IsLeftButtonPressed);
			Assert.Equal(point.IsInContact,
				point.Properties.IsLeftButtonPressed || point.Properties.IsRightButtonPressed
				|| point.Properties.IsMiddleButtonPressed);
			Assert.Throws<ArgumentException>(() => PointerPoint.GetCurrentPoint(2));
		});
	}

	sealed class Shift : IPointerPointTransform
	{
		public bool Fail { get; set; }

		public IPointerPointTransform Inverse => this;

		public bool TryTransform(Point inPoint, out Point outPoint)
		{
			outPoint = new Point(inPoint.X + 10, inPoint.Y + 20);
			return !Fail;
		}

		public bool TryTransformBounds(Rect inRect, out Rect outRect)
		{
			outRect = inRect;
			return !Fail;
		}
	}

	[Fact]
	public void A_transformed_point_has_the_transformed_position_and_keeps_the_rest()
	{
		Run(() =>
		{
			var point = PointerPoint.GetCurrentPoint(1);
			var transform = new Shift();
			var moved = point.GetTransformedPoint(transform);
			Assert.Equal(point.Position.X + 10, moved.Position.X);
			Assert.Equal(point.Position.Y + 20, moved.Position.Y);
			Assert.Same(point.Properties, moved.Properties);
			Assert.Equal(point.PointerId, moved.PointerId);
			Assert.Equal(point.Position, point.GetTransformedPoint(new Shift { Fail = true }).Position);
			Assert.Throws<ArgumentNullException>(() => point.GetTransformedPoint(null!));
		});
	}

	[Fact]
	public void ProcessInertia_does_nothing_as_the_layer_makes_no_inertia()
	{
		var recognizer = new GestureRecognizer { AutoProcessInertia = false };
		recognizer.ProcessInertia();
		Assert.False(recognizer.IsInertial);
		Assert.False(recognizer.IsActive);
	}

	[Fact]
	public void The_pre_translate_source_is_one_per_island_and_its_hook_sees_the_keys_before_the_elements()
	{
		Run(() =>
		{
			var button = new Button();
			var window = new Window { NoActivate = true, Content = new StackPanel { Children = { button } } };
			var island = window.Content.XamlRoot.ContentIsland;
			var source = InputPreTranslateKeyboardSource.GetForIsland(island);
			Assert.Same(source, InputPreTranslateKeyboardSource.GetForIsland(island));
			var log = new List<string>();
			source.Hook = (key, up) =>
			{
				log.Add("hook " + key + " " + up);
				return key == VirtualKey.F6;
			};
			InputKeyboardSource.GetForIsland(island).KeyDown += (s, e) => log.Add("source " + e.VirtualKey);
			button.KeyDown += (s, e) => log.Add("element " + e.Key);
			try
			{
				button.Peer.RaiseKeyDownForTest(WpfInput.Key.F4);
				button.Peer.RaiseKeyUpForTest(WpfInput.Key.F4);
				button.Peer.RaiseKeyDownForTest(WpfInput.Key.F6);
			}
			finally
			{
				WpfInput.Keyboard.SetKeyUp(WpfInput.Key.F4);
				WpfInput.Keyboard.SetKeyUp(WpfInput.Key.F6);
				source.Hook = null;
			}
			window.Close();
			Assert.Equal(new[]
			{
				"hook F4 False", "source F4", "element F4", "hook F4 True", "hook F6 False",
			}, log);
			Assert.Throws<ArgumentNullException>(() => InputPreTranslateKeyboardSource.GetForIsland(null!));
		});
	}

	[Fact]
	public void No_pen_is_found_for_a_mouse_point()
	{
		Run(() =>
		{
			var point = PointerPoint.GetCurrentPoint(1);
			Assert.Null(PenDeviceInterop.FromPointerPoint(point));
			Assert.Null(Windows.Devices.Input.PenDevice.GetFromPointerId(1));
			Assert.Throws<ArgumentNullException>(() => PenDeviceInterop.FromPointerPoint(null!));
		});
	}
}

/// <summary>Island members, printing event arguments and the composition interop members.</summary>
public sealed class CompositionHostingCoverageEightTests : GtkTestBase, IDisposable
{
	public CompositionHostingCoverageEightTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	[Fact]
	public void The_island_keeps_IsHitTestVisibleWhenTransparent_and_offers_the_provider_its_handlers_supply()
	{
		Run(() =>
		{
			var compositor = new Compositor();
			using var island = ContentIsland.Create(compositor.CreateContainerVisual());
			Assert.False(island.IsHitTestVisibleWhenTransparent);
			island.IsHitTestVisibleWhenTransparent = true;
			Assert.True(island.IsHitTestVisibleWhenTransparent);
			Assert.Null(island.SystemBackdrop);
			Assert.Null(island.GetAutomationHostProvider());
			var provider = new object();
			island.AutomationProviderRequested += (s, e) =>
			{
				e.AutomationProvider = provider;
				e.Handled = true;
			};
			Assert.Same(provider, island.GetAutomationHostProvider());
		});
	}

	[Fact]
	public void The_print_event_arguments_can_be_made_empty()
	{
		var add = new AddPagesEventArgs();
		var paginate = new PaginateEventArgs();
		var preview = new GetPreviewPageEventArgs();
		Assert.Null(add.PrintTaskOptions);
		Assert.Null(paginate.PrintTaskOptions);
		Assert.Equal(0, paginate.CurrentPreviewPageNumber);
		Assert.Equal(0, preview.PageNumber);
	}

	sealed class Resolver : IAnimationObject
	{
		readonly CompositionObject _target;
		readonly string _name;
		readonly bool _writable;

		public bool Delegate = true;

		public Resolver(CompositionObject target, string name, bool writable)
		{
			_target = target;
			_name = name;
			_writable = writable;
		}

		public void PopulatePropertyInfo(string propertyName, AnimationPropertyInfo propertyInfo)
		{
			if (!Delegate)
			{
				propertyInfo.AccessMode = AnimationPropertyAccessMode.ReadWrite;
				return;
			}
			_target.PopulatePropertyInfo(_name, propertyInfo);
			if (!_writable)
				propertyInfo.AccessMode = AnimationPropertyAccessMode.ReadOnly;
		}
	}

	[Fact]
	public void An_animation_started_through_an_animation_object_drives_the_property_it_resolves_to()
	{
		var compositor = new Compositor();
		var visual = compositor.CreateSpriteVisual();
		var animation = compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(1f, 0f);
		animation.Duration = TimeSpan.FromSeconds(1);
		CompositionObject.StartAnimationWithIAnimationObject(new Resolver(visual, "Opacity", true), "Fade", animation);
		AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
		Assert.Equal(0.5f, visual.Opacity, 3);
		AnimationClock.Advance(TimeSpan.FromSeconds(2));
		Assert.Equal(0f, visual.Opacity);
	}

	[Fact]
	public void An_animation_object_that_cannot_be_written_refuses_the_animation()
	{
		var compositor = new Compositor();
		var visual = compositor.CreateSpriteVisual();
		var animation = compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(1f, 0f);
		Assert.Throws<ArgumentException>(() =>
			CompositionObject.StartAnimationWithIAnimationObject(new Resolver(visual, "Opacity", false), "Fade", animation));
		Assert.Throws<ArgumentException>(() => CompositionObject.StartAnimationWithIAnimationObject(
			new Resolver(visual, "Opacity", true) { Delegate = false }, "Fade", animation));
		Assert.Throws<ArgumentNullException>(() =>
			CompositionObject.StartAnimationWithIAnimationObject(null!, "Fade", animation));
	}

	[Fact]
	public void A_group_started_through_an_animation_object_starts_each_animation_on_its_target()
	{
		var compositor = new Compositor();
		var visual = compositor.CreateSpriteVisual();
		var fade = compositor.CreateScalarKeyFrameAnimation();
		fade.InsertKeyFrame(1f, 0f);
		fade.Duration = TimeSpan.FromSeconds(1);
		fade.Target = "Opacity";
		var group = compositor.CreateAnimationGroup();
		group.Add(fade);
		CompositionObject.StartAnimationGroupWithIAnimationObject(new Resolver(visual, "Opacity", true), group);
		AnimationClock.Advance(TimeSpan.FromMilliseconds(250));
		Assert.Equal(0.75f, visual.Opacity, 3);
	}

	[Fact]
	public void An_interaction_source_can_be_made_from_an_element_and_not_from_a_stranger()
	{
		Run(() =>
		{
			var element = new Grid();
			var source = VisualInteractionSource.CreateFromIVisualElement(element);
			Assert.NotNull(source);
			Assert.Throws<ArgumentNullException>(() => VisualInteractionSource.CreateFromIVisualElement(null!));
			Assert.Throws<ArgumentException>(() => VisualInteractionSource.CreateFromIVisualElement(new Stranger()));
		});
	}

	sealed class Stranger : IVisualElement
	{
	}

	[Fact]
	public void The_pointer_position_property_set_follows_the_pointer_over_the_element()
	{
		Run(() =>
		{
			var element = new Grid { Width = 200, Height = 100 };
			var set = ElementCompositionPreview.GetPointerPositionPropertySet(element);
			Assert.Same(set, ElementCompositionPreview.GetPointerPositionPropertySet(element));
			Assert.Equal(CompositionGetValueStatus.Succeeded, set.TryGetVector3("Position", out var start));
			Assert.Equal(Vector3.Zero, start);
			element.Peer.RaiseMouseMove(new System.Windows.Point(30, 40));
			Assert.Equal(CompositionGetValueStatus.Succeeded, set.TryGetVector3("Position", out var moved));
			Assert.Equal(new Vector3(30, 40, 0), moved);
			Assert.Throws<ArgumentNullException>(() => ElementCompositionPreview.GetPointerPositionPropertySet(null!));
		});
	}

	sealed class RenderTask : Microsoft.UI.Xaml.Media.Imaging.XamlRenderingBackgroundTask
	{
		public int Runs;

		protected override void OnRun(Windows.ApplicationModel.Background.IBackgroundTaskInstance taskInstance) => Runs++;

		public void Call() => OnRun(null!);
	}

	[Fact]
	public void A_rendering_background_task_can_be_derived_and_its_override_called()
	{
		var task = new RenderTask();
		task.Call();
		Assert.Equal(1, task.Runs);
	}
}
