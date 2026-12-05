using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.Contacts;
using Windows.Devices.Input;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;
using Windows.UI.Popups;
using Windows.UI.ViewManagement;
using WinRT.Interop;
using Xunit;
using Wpf = System.Windows;
using WpfImaging = System.Windows.Media.Imaging;

namespace Gtk4.WinUI.Tests;

sealed class FakeMonitors : IMonitorSource
{
	public List<MonitorInfo> List { get; } = new List<MonitorInfo>
	{
		new MonitorInfo(11, new RectInt32(0, 0, 1920, 1080), true),
		new MonitorInfo(22, new RectInt32(1920, 0, 1280, 1024), false),
	};

	public IReadOnlyList<MonitorInfo> Monitors() => List;
}

/// <summary>DisplayArea over a described desktop, and over the real GDK display.</summary>
public sealed class DisplayAreaTests : GtkTestBase, IDisposable
{
	readonly FakeMonitors _monitors = new FakeMonitors();

	public DisplayAreaTests()
	{
		DisplayArea.Source = _monitors;
	}

	public void Dispose() => DisplayArea.Source = new GdkMonitorSource();

	[Fact]
	public void FindAll_lists_every_display_and_Primary_is_the_primary_one()
	{
		var all = DisplayArea.FindAll();
		Assert.Equal(new ulong[] { 11, 22 }, all.Select(d => d.DisplayId.Value));
		Assert.Equal(11ul, DisplayArea.Primary.DisplayId.Value);
		Assert.True(DisplayArea.Primary.IsPrimary);
		Assert.False(all[1].IsPrimary);
		Assert.Equal(new RectInt32(1920, 0, 1280, 1024), all[1].OuterBounds);
		Assert.Equal(all[1].OuterBounds, all[1].WorkArea);
	}

	[Fact]
	public void Primary_is_null_without_a_display()
	{
		_monitors.List.Clear();
		Assert.Null(DisplayArea.Primary);
		Assert.Empty(DisplayArea.FindAll());
		Assert.Null(DisplayArea.GetFromPoint(new PointInt32(1, 1), DisplayAreaFallback.Primary));
	}

	[Fact]
	public void GetFromDisplayId_finds_a_display_by_its_id()
	{
		Assert.Equal(22ul, DisplayArea.GetFromDisplayId(new DisplayId(22)).DisplayId.Value);
		Assert.Null(DisplayArea.GetFromDisplayId(new DisplayId(99)));
	}

	[Theory]
	[InlineData(0, 0, 11)]
	[InlineData(1919, 1079, 11)]
	[InlineData(1920, 0, 22)]
	[InlineData(3199, 1023, 22)]
	public void GetFromPoint_finds_the_display_that_contains_the_point(int x, int y, ulong expected) =>
		Assert.Equal(expected, DisplayArea.GetFromPoint(new PointInt32(x, y), DisplayAreaFallback.None).DisplayId.Value);

	[Fact]
	public void A_point_on_no_display_follows_the_fallback()
	{
		var outside = new PointInt32(3500, 100);
		Assert.Null(DisplayArea.GetFromPoint(outside, DisplayAreaFallback.None));
		Assert.Equal(11ul, DisplayArea.GetFromPoint(outside, DisplayAreaFallback.Primary).DisplayId.Value);
		Assert.Equal(22ul, DisplayArea.GetFromPoint(outside, DisplayAreaFallback.Nearest).DisplayId.Value);
		Assert.Equal(11ul, DisplayArea.GetFromPoint(new PointInt32(-500, 100), DisplayAreaFallback.Nearest).DisplayId.Value);
		// Below the first display's bottom edge but still left of the second one.
		Assert.Equal(11ul, DisplayArea.GetFromPoint(new PointInt32(100, 1500), DisplayAreaFallback.Nearest).DisplayId.Value);
		Assert.Throws<ArgumentOutOfRangeException>(
			() => DisplayArea.GetFromPoint(outside, (DisplayAreaFallback)7));
	}

	[Fact]
	public void GetFromRect_finds_the_display_with_the_largest_overlap()
	{
		Assert.Equal(11ul, DisplayArea.GetFromRect(new RectInt32(1800, 0, 200, 100), DisplayAreaFallback.None).DisplayId.Value);
		Assert.Equal(22ul, DisplayArea.GetFromRect(new RectInt32(1900, 0, 400, 100), DisplayAreaFallback.None).DisplayId.Value);
		Assert.Equal(22ul, DisplayArea.GetFromRect(new RectInt32(2000, 200, 50, 50), DisplayAreaFallback.None).DisplayId.Value);
		Assert.Null(DisplayArea.GetFromRect(new RectInt32(5000, 5000, 10, 10), DisplayAreaFallback.None));
		Assert.Equal(22ul, DisplayArea.GetFromRect(new RectInt32(5000, 0, 10, 10), DisplayAreaFallback.Nearest).DisplayId.Value);
		Assert.Null(DisplayArea.GetFromRect(new RectInt32(1920, 0, 0, 0), DisplayAreaFallback.None));
	}

	[Fact]
	public void GetFromWindowId_uses_the_position_and_size_of_the_window()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true, Content = new StackPanel() };
			var id = window.AppWindow.Id;
			window.AppWindow.MoveAndResize(new RectInt32(2000, 100, 400, 300));
			Assert.Equal(22ul, DisplayArea.GetFromWindowId(id, DisplayAreaFallback.None).DisplayId.Value);
			window.AppWindow.Move(new PointInt32(100, 100));
			Assert.Equal(11ul, DisplayArea.GetFromWindowId(id, DisplayAreaFallback.None).DisplayId.Value);
			Assert.Equal(11ul, DisplayArea.GetFromWindowId(new WindowId(0), DisplayAreaFallback.Primary).DisplayId.Value);
			Assert.Null(DisplayArea.GetFromWindowId(new WindowId(0), DisplayAreaFallback.None));
		});
	}

	[Fact]
	public void The_GDK_source_reports_the_real_monitors_with_one_primary()
	{
		DisplayArea.Source = new GdkMonitorSource();
		Run(() =>
		{
			var all = DisplayArea.FindAll();
			Assert.NotEmpty(all);
			Assert.Single(all, d => d.IsPrimary);
			Assert.All(all, d => Assert.True(d.OuterBounds.Width > 0 && d.OuterBounds.Height > 0));
			Assert.Equal(all.Count, all.Select(d => d.DisplayId.Value).Distinct().Count());
			var again = DisplayArea.GetFromDisplayId(all[0].DisplayId);
			Assert.Equal(all[0].OuterBounds, again.OuterBounds);
		});
	}
}

/// <summary>The compact overlay presenter on a real window.</summary>
public sealed class CompactOverlayPresenterTests : GtkTestBase
{
	static Window NewWindow() => new Window { NoActivate = true, Content = new StackPanel() };

	[Theory]
	[InlineData(CompactOverlaySize.Small, 320, 180)]
	[InlineData(CompactOverlaySize.Medium, 480, 270)]
	[InlineData(CompactOverlaySize.Large, 640, 360)]
	public void The_presenter_sizes_the_window_by_InitialSize(CompactOverlaySize size, int width, int height)
	{
		Run(() =>
		{
			var window = NewWindow();
			var presenter = CompactOverlayPresenter.Create();
			presenter.InitialSize = size;
			window.AppWindow.SetPresenter(presenter);
			Assert.Equal(AppWindowPresenterKind.CompactOverlay, window.AppWindow.Presenter.Kind);
			Assert.Equal(width, window.Peer.Width);
			Assert.Equal(height, window.Peer.Height);
		});
	}

	[Fact]
	public void Create_defaults_to_Medium_and_changing_the_size_while_attached_resizes_the_window()
	{
		Run(() =>
		{
			var window = NewWindow();
			var presenter = CompactOverlayPresenter.Create();
			Assert.Equal(CompactOverlaySize.Medium, presenter.InitialSize);
			window.AppWindow.SetPresenter(presenter);
			Assert.Equal(480, window.Peer.Width);
			presenter.InitialSize = CompactOverlaySize.Large;
			Assert.Equal(640, window.Peer.Width);
			Assert.Equal(360, window.Peer.Height);
			Assert.Throws<ArgumentOutOfRangeException>(() => presenter.InitialSize = (CompactOverlaySize)5);
		});
	}

	[Fact]
	public void Replacing_the_presenter_restores_the_size_and_the_resize_mode()
	{
		Run(() =>
		{
			var window = NewWindow();
			window.AppWindow.Resize(new SizeInt32(900, 700));
			var before = window.Peer.ResizeMode;
			window.AppWindow.SetPresenter(AppWindowPresenterKind.CompactOverlay);
			Assert.Equal(Wpf.ResizeMode.CanMinimize, window.Peer.ResizeMode);
			window.AppWindow.SetPresenter(AppWindowPresenterKind.Overlapped);
			Assert.Equal(900, window.Peer.Width);
			Assert.Equal(700, window.Peer.Height);
			Assert.Equal(before, window.Peer.ResizeMode);
		});
	}

	[Fact]
	public void The_overlay_drops_the_limits_of_the_overlapped_presenter_and_unmaximizes_the_window()
	{
		Run(() =>
		{
			var window = NewWindow();
			var overlapped = OverlappedPresenter.Create();
			overlapped.PreferredMinimumWidth = 800;
			overlapped.PreferredMinimumHeight = 600;
			window.AppWindow.SetPresenter(overlapped);
			window.Peer.WindowState = Wpf.WindowState.Maximized;
			Assert.Equal(800, window.Peer.MinWidth);

			window.AppWindow.SetPresenter(CompactOverlayPresenter.Create());
			Assert.Equal(0, window.Peer.MinWidth);
			Assert.Equal(0, window.Peer.MinHeight);
			Assert.Equal(double.PositiveInfinity, window.Peer.MaxWidth);
			Assert.Equal(Wpf.WindowState.Normal, window.Peer.WindowState);
			Assert.Equal(480, window.Peer.Width);

			window.AppWindow.SetPresenter(overlapped);
			Assert.Equal(800, window.Peer.MinWidth);
			Assert.Equal(600, window.Peer.MinHeight);
		});
	}
}

sealed class FakeMessagePresenter : IMessageDialogPresenter
{
	public MessageDialogRequest? Request { get; private set; }

	public int Shown { get; private set; }

	public int Answer { get; set; }

	public Task<int> ShowAsync(MessageDialogRequest request)
	{
		Request = request;
		Shown++;
		return Task.FromResult(Answer);
	}
}

/// <summary>MessageDialog through a fake presenter: no dialog is shown.</summary>
public sealed class MessageDialogTests : GtkTestBase, IDisposable
{
	readonly FakeMessagePresenter _presenter = new FakeMessagePresenter();

	public MessageDialogTests()
	{
		MessageDialog.Presenter = _presenter;
		PlatformServices.WindowResolver = _ => null;
	}

	public void Dispose()
	{
		MessageDialog.Presenter = null!;
		PlatformServices.WindowResolver = _ => null;
	}

	[Fact]
	public void The_dialog_stores_what_it_is_given()
	{
		var dialog = new MessageDialog("Body", "Heading");
		Assert.Equal("Body", dialog.Content);
		Assert.Equal("Heading", dialog.Title);
		Assert.Empty(dialog.Commands);
		Assert.Equal(0u, dialog.DefaultCommandIndex);
		Assert.Equal(uint.MaxValue, dialog.CancelCommandIndex);
		Assert.Equal(MessageDialogOptions.None, dialog.Options);
		Assert.Equal(string.Empty, new MessageDialog("only").Title);
		Assert.Equal(string.Empty, new MessageDialog(null!, null!).Content);
	}

	[Fact]
	public void ShowAsync_hands_the_presenter_the_labels_and_indexes_and_returns_the_pressed_command()
	{
		Run(() =>
		{
			var seen = new List<string>();
			var dialog = new MessageDialog("Save changes?", "Closing");
			dialog.Commands.Add(new UICommand("Save", c => seen.Add("save:" + c.Label), 1));
			dialog.Commands.Add(new UICommand("Discard", c => seen.Add("discard")));
			dialog.Commands.Add(new UICommand("Cancel"));
			dialog.DefaultCommandIndex = 1;
			dialog.CancelCommandIndex = 2;
			_presenter.Answer = 0;
			var chosen = dialog.ShowAsync().Get();
			Assert.Equal("Save", chosen.Label);
			Assert.Equal(1, chosen.Id);
			Assert.Equal(new[] { "save:Save" }, seen);
			var request = _presenter.Request!;
			Assert.Equal("Closing", request.Title);
			Assert.Equal("Save changes?", request.Content);
			Assert.Equal(new[] { "Save", "Discard", "Cancel" }, request.Labels);
			Assert.Equal(1, request.DefaultIndex);
			Assert.Equal(2, request.CancelIndex);
			_presenter.Answer = 1;
			Assert.Equal("Discard", dialog.ShowAsync().Get().Label);
			Assert.Equal(new[] { "save:Save", "discard" }, seen);
		});
	}

	[Fact]
	public void A_dismissed_dialog_completes_with_the_cancel_command_or_null()
	{
		Run(() =>
		{
			var cancelled = false;
			var dialog = new MessageDialog("Sure?");
			dialog.Commands.Add(new UICommand("Yes"));
			dialog.Commands.Add(new UICommand("No", c => cancelled = true));
			_presenter.Answer = -1;
			Assert.Null(dialog.ShowAsync().Get());
			Assert.False(cancelled);
			dialog.CancelCommandIndex = 1;
			var result = dialog.ShowAsync().Get();
			Assert.Equal("No", result.Label);
			Assert.True(cancelled);
			dialog.CancelCommandIndex = 7;
			Assert.Equal(-1, ShowAndGetCancelIndex(dialog));
		});
	}

	int ShowAndGetCancelIndex(MessageDialog dialog)
	{
		dialog.ShowAsync().Get();
		return _presenter.Request!.CancelIndex;
	}

	[Fact]
	public void Without_commands_a_Close_command_is_shown_and_returned()
	{
		Run(() =>
		{
			_presenter.Answer = 0;
			var result = new MessageDialog("Hello").ShowAsync().Get();
			Assert.Equal("Close", result.Label);
			Assert.Equal(new[] { "Close" }, _presenter.Request!.Labels);
			Assert.Equal(-1, _presenter.Request.CancelIndex);
		});
	}

	[Fact]
	public void An_out_of_range_default_command_falls_back_to_the_first()
	{
		Run(() =>
		{
			var dialog = new MessageDialog("x") { DefaultCommandIndex = 5 };
			dialog.Commands.Add(new UICommand("A"));
			dialog.ShowAsync().Get();
			Assert.Equal(0, _presenter.Request!.DefaultIndex);
		});
	}

	[Fact]
	public void A_fourth_command_and_a_null_command_are_rejected()
	{
		var dialog = new MessageDialog("x");
		dialog.Commands.Add(new UICommand("1"));
		dialog.Commands.Add(new UICommand("2"));
		dialog.Commands.Add(new UICommand("3"));
		Assert.Throws<InvalidOperationException>(() => dialog.Commands.Add(new UICommand("4")));
		Assert.Throws<ArgumentNullException>(() => new MessageDialog("y").Commands.Add(null!));
		dialog.Commands.RemoveAt(0);
		dialog.Commands.Add(new UICommand("4"));
		Assert.Equal(3, dialog.Commands.Count);
	}

	[Fact]
	public void The_window_given_to_InitializeWithWindow_owns_the_dialog()
	{
		Run(() =>
		{
			var owner = new Wpf.Window();
			PlatformServices.WindowResolver = id => id == 77 ? owner : null;
			var dialog = new MessageDialog("x");
			InitializeWithWindow.Initialize(dialog, (IntPtr)77);
			dialog.ShowAsync().Get();
			Assert.Same(owner, _presenter.Request!.Owner);
			dialog.ShowAsync().Get();
			Assert.Same(owner, _presenter.Request.Owner);
			new MessageDialog("y").ShowAsync().Get();
			Assert.Null(_presenter.Request.Owner);
		});
	}

	[Fact]
	public void UICommand_constructors_set_label_action_and_id()
	{
		var empty = new UICommand();
		Assert.Equal(string.Empty, empty.Label);
		Assert.Null(empty.Invoked);
		Assert.Null(empty.Id);
		var full = new UICommand("Go", _ => { }, "go-id");
		Assert.Equal("Go", full.Label);
		Assert.NotNull(full.Invoked);
		Assert.Equal("go-id", full.Id);
		Assert.Equal(string.Empty, new UICommand(null!).Label);
	}
}

sealed class FakeContrast : IHighContrastSource
{
	public string Value { get; set; } = string.Empty;

	public Action? Changed { get; private set; }

	public int Watchers { get; private set; }

	public string Scheme() => Value;

	public IDisposable Watch(Action changed)
	{
		Watchers++;
		Changed = changed;
		return new Handle(this);
	}

	sealed class Handle : IDisposable
	{
		readonly FakeContrast _owner;

		public Handle(FakeContrast owner)
		{
			_owner = owner;
		}

		public void Dispose()
		{
			_owner.Watchers--;
			_owner.Changed = null;
		}
	}
}

sealed class FakeDevices : IInputDeviceSource
{
	public List<InputDevice> List { get; } = new List<InputDevice>();

	public IReadOnlyList<InputDevice> Devices() => List;
}

/// <summary>AccessibilitySettings and the input capabilities over described desktops, then over the real one.</summary>
public sealed class DesktopSettingsTests : IDisposable
{
	readonly FakeContrast _contrast = new FakeContrast();
	readonly FakeDevices _devices = new FakeDevices();

	public DesktopSettingsTests()
	{
		HighContrastState.Source = _contrast;
		InputDevices.Source = _devices;
	}

	public void Dispose()
	{
		HighContrastState.Source = new GtkHighContrastSource();
		InputDevices.Source = new GdkInputDeviceSource();
	}

	[Fact]
	public void High_contrast_follows_the_scheme_of_the_desktop()
	{
		var settings = new AccessibilitySettings();
		Assert.False(settings.HighContrast);
		Assert.Equal(string.Empty, settings.HighContrastScheme);
		_contrast.Value = "HighContrastInverse";
		Assert.True(settings.HighContrast);
		Assert.Equal("HighContrastInverse", settings.HighContrastScheme);
	}

	[Fact]
	public void HighContrastChanged_is_raised_when_the_scheme_changes_and_only_then()
	{
		var settings = new AccessibilitySettings();
		var raised = new List<bool>();
		global::Windows.Foundation.TypedEventHandler<AccessibilitySettings, object> handler =
			(sender, args) => raised.Add(sender.HighContrast);
		settings.HighContrastChanged += handler;
		Assert.Equal(1, _contrast.Watchers);
		_contrast.Changed!();
		Assert.Empty(raised);
		_contrast.Value = "HighContrast";
		_contrast.Changed!();
		_contrast.Changed!();
		Assert.Equal(new[] { true }, raised);
		_contrast.Value = string.Empty;
		_contrast.Changed!();
		Assert.Equal(new[] { true, false }, raised);
		settings.HighContrastChanged -= handler;
		Assert.Equal(0, _contrast.Watchers);
	}

	[Fact]
	public void The_watch_lasts_while_any_handler_is_subscribed()
	{
		var settings = new AccessibilitySettings();
		global::Windows.Foundation.TypedEventHandler<AccessibilitySettings, object> a = (s, e) => { };
		global::Windows.Foundation.TypedEventHandler<AccessibilitySettings, object> b = (s, e) => { };
		settings.HighContrastChanged += a;
		settings.HighContrastChanged += b;
		Assert.Equal(1, _contrast.Watchers);
		settings.HighContrastChanged -= a;
		Assert.Equal(1, _contrast.Watchers);
		settings.HighContrastChanged -= b;
		Assert.Equal(0, _contrast.Watchers);
	}


	[Fact]
	public void Removing_a_handler_that_was_never_added_keeps_the_watch_of_the_others()
	{
		var settings = new AccessibilitySettings();
		var raised = 0;
		global::Windows.Foundation.TypedEventHandler<AccessibilitySettings, object> a = (s, e) => raised++;
		global::Windows.Foundation.TypedEventHandler<AccessibilitySettings, object> unrelated = (s, e) => { };
		settings.HighContrastChanged += a;
		settings.HighContrastChanged -= unrelated;
		Assert.Equal(1, _contrast.Watchers);
		_contrast.Value = "HighContrast";
		_contrast.Changed!();
		Assert.Equal(1, raised);
		settings.HighContrastChanged -= a;
		Assert.Equal(0, _contrast.Watchers);
	}
	[Fact]
	public void Without_devices_nothing_is_present()
	{
		Assert.Equal(0, new KeyboardCapabilities().KeyboardPresent);
		var mouse = new MouseCapabilities();
		Assert.Equal(0, mouse.MousePresent);
		Assert.Equal(0u, mouse.NumberOfButtons);
		Assert.Equal(0, mouse.VerticalWheelPresent);
		Assert.Equal(0, mouse.HorizontalWheelPresent);
		Assert.Equal(0, mouse.SwapButtons);
		var touch = new TouchCapabilities();
		Assert.Equal(0, touch.TouchPresent);
		Assert.Equal(0u, touch.Contacts);
	}

	[Fact]
	public void A_keyboard_and_a_mouse_are_reported_with_the_documented_defaults()
	{
		_devices.List.Add(new InputDevice(InputDeviceKind.Keyboard, 0));
		_devices.List.Add(new InputDevice(InputDeviceKind.Mouse, 0));
		Assert.Equal(1, new KeyboardCapabilities().KeyboardPresent);
		var mouse = new MouseCapabilities();
		Assert.Equal(1, mouse.MousePresent);
		Assert.Equal(3u, mouse.NumberOfButtons);
		Assert.Equal(1, mouse.VerticalWheelPresent);
		Assert.Equal(0, mouse.HorizontalWheelPresent);
		Assert.Equal(0, new TouchCapabilities().TouchPresent);
	}

	[Fact]
	public void A_touchpad_counts_as_a_mouse_and_a_touch_screen_reports_its_contacts()
	{
		_devices.List.Add(new InputDevice(InputDeviceKind.Touchpad, 0));
		Assert.Equal(1, new MouseCapabilities().MousePresent);
		_devices.List.Add(new InputDevice(InputDeviceKind.Touchscreen, 5));
		_devices.List.Add(new InputDevice(InputDeviceKind.Touchscreen, 10));
		var touch = new TouchCapabilities();
		Assert.Equal(1, touch.TouchPresent);
		Assert.Equal(10u, touch.Contacts);
	}

	[Fact]
	public void The_real_sources_answer_without_throwing()
	{
		HighContrastState.Source = new GtkHighContrastSource();
		InputDevices.Source = new GdkInputDeviceSource();
		Assert.NotNull(new AccessibilitySettings().HighContrastScheme);
		Assert.InRange(new KeyboardCapabilities().KeyboardPresent, 0, 1);
		Assert.InRange(new MouseCapabilities().MousePresent, 0, 1);
		Assert.InRange(new TouchCapabilities().TouchPresent, 0, 1);
	}
}

/// <summary>Thumbnails and image properties through the real engine, on PNG files written by WPF imaging.</summary>
public sealed class ThumbnailEngineTests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gtk4winui-thumbs-" + Guid.NewGuid().ToString("N"));

	public ThumbnailEngineTests()
	{
		Directory.CreateDirectory(_root);
		StorageFile.ThumbnailEngine = null;
	}

	public void Dispose()
	{
		StorageFile.ThumbnailEngine = null;
		Directory.Delete(_root, true);
	}

	string WritePng(string name, int width, int height)
	{
		var pixels = new byte[width * height * 4];
		for (int i = 0; i < width * height; i++)
		{
			pixels[i * 4] = 200;
			pixels[i * 4 + 1] = (byte)(i % width);
			pixels[i * 4 + 2] = 40;
			pixels[i * 4 + 3] = 255;
		}
		var source = WpfImaging.BitmapSource.Create(width, height, 96, 96,
			System.Windows.Media.PixelFormats.Bgra32, null, pixels, width * 4);
		var encoder = new WpfImaging.PngBitmapEncoder();
		encoder.Frames.Add(WpfImaging.BitmapFrame.Create(source));
		var path = Path.Combine(_root, name);
		using (var file = File.Create(path))
			encoder.Save(file);
		return path;
	}

	static async Task<(uint Width, uint Height)> Decode(StorageItemThumbnail thumbnail)
	{
		var decoder = await BitmapDecoder.CreateAsync(thumbnail);
		return (decoder.PixelWidth, decoder.PixelHeight);
	}

	[Fact]
	public async Task A_big_image_is_scaled_so_that_its_longer_edge_is_the_requested_size()
	{
		var file = await StorageFile.GetFileFromPathAsync(WritePng("wide.png", 400, 200));
		using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.PicturesView, 100);
		Assert.Equal(ThumbnailType.Image, thumbnail.Type);
		Assert.Equal("image/png", thumbnail.ContentType);
		Assert.Equal(400u, thumbnail.OriginalWidth);
		Assert.Equal(200u, thumbnail.OriginalHeight);
		Assert.Equal((100u, 50u), await Decode(thumbnail));
	}

	[Fact]
	public async Task A_small_image_is_not_enlarged()
	{
		var file = await StorageFile.GetFileFromPathAsync(WritePng("small.png", 30, 60));
		using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 256);
		Assert.Equal((30u, 60u), await Decode(thumbnail));
		Assert.Equal(30u, thumbnail.OriginalWidth);
	}

	[Fact]
	public async Task A_text_file_gets_a_square_icon_of_the_requested_size()
	{
		var path = Path.Combine(_root, "readme.txt");
		File.WriteAllText(path, "hello");
		var file = await StorageFile.GetFileFromPathAsync(path);
		using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.ListView, 48);
		Assert.Equal(ThumbnailType.Icon, thumbnail.Type);
		Assert.Equal((48u, 48u), await Decode(thumbnail));
		Assert.Equal(48u, thumbnail.OriginalWidth);
		var decoder = await BitmapDecoder.CreateAsync(thumbnail);
		var pixels = (await decoder.GetPixelDataAsync()).DetachPixelData();
		Assert.Contains(pixels.Where((b, i) => i % 4 == 3), a => a == 0);
		Assert.Contains(pixels.Where((b, i) => i % 4 == 3), a => a == 255);
	}

	[Fact]
	public async Task A_corrupt_image_falls_back_to_the_icon_and_icons_differ_by_extension()
	{
		var broken = Path.Combine(_root, "broken.png");
		File.WriteAllBytes(broken, new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52,
			0, 0, 0, 8, 0, 0, 0, 8, 1, 2, 3, 4, 5, 6, 7, 8 });
		var file = await StorageFile.GetFileFromPathAsync(broken);
		using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 64);
		Assert.Equal(ThumbnailType.Icon, thumbnail.Type);

		var engine = (Gtk4.WinUI.Platform.ThumbnailEngine)Gtk4.WinUI.Platform.ThumbnailEngine.Create();
		Assert.NotEqual(Convert.ToBase64String(engine.RenderIcon(".txt", 64)), Convert.ToBase64String(engine.RenderIcon(".zip", 64)));
		Assert.Equal(engine.RenderIcon(".txt", 64), engine.RenderIcon("TXT", 64));
	}

	[Fact]
	public async Task ImageProperties_reads_the_size_of_a_real_PNG()
	{
		var file = await StorageFile.GetFileFromPathAsync(WritePng("props.png", 123, 45));
		var props = await file.Properties.GetImagePropertiesAsync();
		Assert.Equal(123u, props.Width);
		Assert.Equal(45u, props.Height);
	}
}

/// <summary>PersonPicture.Contact and FileSavePicker.SuggestedSaveFile.</summary>
public sealed class ContactAndSaveFileTests : GtkTestBase, IDisposable
{
	readonly string _temp = Path.Combine(Path.GetTempPath(), "gtk4winui-save-" + Guid.NewGuid().ToString("N"));
	readonly FakeDialogs _dialogs = new FakeDialogs();

	public ContactAndSaveFileTests()
	{
		Directory.CreateDirectory(_temp);
		PlatformServices.FileDialogs = _dialogs;
		PlatformServices.WindowResolver = _ => null;
	}

	public void Dispose()
	{
		PlatformServices.FileDialogs = null!;
		Directory.Delete(_temp, true);
	}

	[Fact]
	public void A_contact_gives_the_initials_of_its_first_and_last_names()
	{
		Run(() =>
		{
			var picture = new PersonPicture();
			Assert.Null(picture.Contact);
			picture.Contact = new Contact { FirstName = "grace", LastName = "Hopper" };
			Assert.Equal("GH", picture.TemplateSettings.ActualInitials);
			picture.Contact = new Contact { FirstName = "Plato" };
			Assert.Equal("P", picture.TemplateSettings.ActualInitials);
			picture.Contact = new Contact { LastName = "Turing", MiddleName = "M" };
			Assert.Equal("T", picture.TemplateSettings.ActualInitials);
		});
	}

	[Fact]
	public void Initials_and_DisplayName_win_over_the_Contact_which_is_used_only_when_both_are_empty()
	{
		Run(() =>
		{
			var picture = new PersonPicture { Initials = "ZZ", DisplayName = "Someone Else" };
			picture.Contact = new Contact { Name = "Ada Lovelace" };
			Assert.Equal("ZZ", picture.TemplateSettings.ActualInitials);
			picture.Initials = string.Empty;
			Assert.Equal("SE", picture.TemplateSettings.ActualInitials);
			picture.DisplayName = string.Empty;
			Assert.Equal("AL", picture.TemplateSettings.ActualInitials);
			picture.Contact = null!;
			Assert.Equal(string.Empty, picture.TemplateSettings.ActualInitials);
		});
	}

	[Fact]
	public void A_group_picture_shows_no_initials_even_with_a_contact()
	{
		Run(() =>
		{
			var picture = new PersonPicture { IsGroup = true, Contact = new Contact { FirstName = "A", LastName = "B" } };
			Assert.Equal(string.Empty, picture.TemplateSettings.ActualInitials);
		});
	}

	[Fact]
	public void The_suggested_save_file_gives_the_dialog_its_name_and_folder()
	{
		Run(() =>
		{
			var suggested = new StorageFile(Path.Combine(_temp, "draft.txt"));
			var picker = new Windows.Storage.Pickers.FileSavePicker
			{
				SuggestedFileName = "ignored",
				SuggestedSaveFile = suggested,
			};
			_dialogs.Answer = new[] { Path.Combine(_temp, "final.txt") };
			var saved = picker.PickSaveFileAsync().Get();
			Assert.Equal(_temp, _dialogs.Request!.InitialDirectory);
			Assert.Equal("draft.txt", _dialogs.Request.FileName);
			Assert.Equal(Path.Combine(_temp, "final.txt"), saved.Path);
			Assert.True(File.Exists(saved.Path));
			Assert.Same(suggested, picker.SuggestedSaveFile);
		});
	}

	[Fact]
	public void Without_a_suggested_save_file_the_suggested_file_name_is_used()
	{
		Run(() =>
		{
			var picker = new Windows.Storage.Pickers.FileSavePicker { SuggestedFileName = "report" };
			Assert.Null(picker.SuggestedSaveFile);
			_dialogs.Answer = null;
			Assert.Null(picker.PickSaveFileAsync().Get());
			Assert.Equal("report", _dialogs.Request!.FileName);
		});
	}
}
