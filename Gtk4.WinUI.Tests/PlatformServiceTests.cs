using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Win32;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.System;
using WinRT.Interop;
using Xunit;
using Wpf = System.Windows;

namespace Gtk4.WinUI.Tests;

/// <summary>A stand-in for the system dialog: records the request and answers with a canned selection.</summary>
sealed class FakeDialogs : IFileDialogPresenter
{
	public string[]? Answer { get; set; }

	public FileDialogRequest? Request { get; private set; }

	public int Shown { get; private set; }

	public string[]? Show(FileDialogRequest request)
	{
		Request = request;
		Shown++;
		return Answer;
	}
}

sealed class FakeLauncher : ILaunchBackend
{
	public List<string> Calls { get; } = new List<string>();

	public bool Result { get; set; } = true;

	public Task<bool> LaunchUriAsync(Uri uri)
	{
		Calls.Add("uri:" + uri.AbsoluteUri);
		return Task.FromResult(Result);
	}

	public Task<bool> LaunchFileAsync(string path)
	{
		Calls.Add("file:" + path);
		return Task.FromResult(Result);
	}

	public Task<bool> LaunchFolderAsync(string path)
	{
		Calls.Add("folder:" + path);
		return Task.FromResult(Result);
	}
}

/// <summary>Pickers, launcher and clipboard through fakes: no dialog opens, no browser starts, no clipboard is touched.</summary>
public sealed class PlatformServiceTests : GtkTestBase, IDisposable
{
	readonly string _temp = Path.Combine(Path.GetTempPath(), "gtk4winui-platform-" + Guid.NewGuid().ToString("N"));
	readonly FakeDialogs _dialogs = new FakeDialogs();
	readonly FakeLauncher _launcher = new FakeLauncher();

	public PlatformServiceTests()
	{
		Directory.CreateDirectory(_temp);
		PlatformServices.FileDialogs = _dialogs;
		PlatformServices.Launcher = _launcher;
		PlatformServices.WindowResolver = _ => null;
	}

	public void Dispose()
	{
		PlatformServices.FileDialogs = null!;
		PlatformServices.Launcher = null!;
		PlatformServices.WindowResolver = _ => null;
		Directory.Delete(_temp, true);
	}

	[Fact]
	public void Launcher_launches_uris_files_and_folders_through_the_backend()
	{
		Run(() =>
		{
			var file = Path.Combine(_temp, "doc.txt");
			File.WriteAllText(file, "x");
			Assert.True(Launcher.LaunchUriAsync(new Uri("https://example.com/a?b=1")).Get());
			Assert.True(Launcher.LaunchUriAsync(new Uri("https://example.com"), new LauncherOptions()).Get());
			Assert.True(Launcher.LaunchFileAsync(StorageFile.GetFileFromPathAsync(file).Get()).Get());
			Assert.True(Launcher.LaunchFolderPathAsync(_temp).Get());
			Assert.True(Launcher.LaunchFolderAsync(StorageFolder.GetFolderFromPathAsync(_temp).Get()).Get());
			Assert.Equal(new[]
			{
				"uri:https://example.com/a?b=1", "uri:https://example.com/", "file:" + file, "folder:" + _temp,
				"folder:" + _temp,
			}, _launcher.Calls);
		});
	}

	[Fact]
	public void Launcher_completes_with_false_for_targets_that_cannot_launch_and_relays_a_refusal()
	{
		Run(() =>
		{
			Assert.False(Launcher.LaunchUriAsync(new Uri("relative/path", UriKind.Relative)).Get());
			Assert.False(Launcher.LaunchFolderPathAsync(Path.Combine(_temp, "missing")).Get());
			var gone = StorageFile.GetFileFromPathAsync(Path.Combine(_temp, "gone.txt"));
			Assert.Equal(AsyncStatusOf(gone), Windows.Foundation.AsyncStatus.Error);
			Assert.Empty(_launcher.Calls);
			_launcher.Result = false;
			Assert.False(Launcher.LaunchUriAsync(new Uri("mailto:a@b.c")).Get());
			Assert.Throws<ArgumentNullException>(() => Launcher.LaunchUriAsync(null!));
		});
	}

	static Windows.Foundation.AsyncStatus AsyncStatusOf(Windows.Foundation.IAsyncOperation<StorageFile> operation)
	{
		try { operation.Get(); }
		catch (FileNotFoundException) { }
		return operation.Status;
	}

	[Fact]
	public void Microsoft_FileOpenPicker_maps_its_settings_to_the_dialog_and_returns_the_path()
	{
		Run(() =>
		{
			_dialogs.Answer = new[] { Path.Combine(_temp, "pic.png") };
			var picker = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(new WindowId(0))
			{
				Title = "Choose",
				SuggestedStartFolder = _temp,
			};
			picker.FileTypeFilter.Add(".png");
			picker.FileTypeFilter.Add("jpg");
			var result = picker.PickSingleFileAsync().Get();
			Assert.Equal(Path.Combine(_temp, "pic.png"), result.Path);
			var request = _dialogs.Request!;
			Assert.Equal(FileDialogKind.Open, request.Kind);
			Assert.Equal("Choose", request.Title);
			Assert.Equal(_temp, request.InitialDirectory);
			Assert.False(request.Multiselect);
			Assert.Equal(new[] { "*.png", "*.jpg" }, request.Filters.Single().Patterns);
		});
	}

	[Fact]
	public void A_cancelled_dialog_gives_null_for_one_file_and_an_empty_list_for_many()
	{
		Run(() =>
		{
			_dialogs.Answer = null;
			var picker = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(new WindowId(0));
			Assert.Null(picker.PickSingleFileAsync().Get());
			Assert.Empty(picker.PickMultipleFilesAsync().Get());
			Assert.True(_dialogs.Request!.Multiselect);
			var folder = new Microsoft.Windows.Storage.Pickers.FolderPicker(new WindowId(0));
			Assert.Null(folder.PickSingleFolderAsync().Get());
			Assert.Equal(FileDialogKind.Folder, _dialogs.Request.Kind);
		});
	}

	[Fact]
	public void Microsoft_pickers_return_every_selection_and_apply_the_default_extension()
	{
		Run(() =>
		{
			var open = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(new WindowId(0));
			open.FileTypeChoices["Text"] = new List<string> { ".txt", ".md" };
			open.FileTypeChoices["All"] = new List<string> { "*" };
			open.InitialFileTypeIndex = 1;
			_dialogs.Answer = new[] { "/a/one.txt", "/a/two.md" };
			Assert.Equal(new[] { "/a/one.txt", "/a/two.md" }, open.PickMultipleFilesAsync().Get().Select(r => r.Path));
			Assert.Equal(new[] { "Text", "All" }, _dialogs.Request!.Filters.Select(f => f.Name));
			Assert.Equal(new[] { "*.txt", "*.md" }, _dialogs.Request.Filters[0].Patterns);
			Assert.Equal(1, _dialogs.Request.FilterIndex);

			var save = new Microsoft.Windows.Storage.Pickers.FileSavePicker(new WindowId(0))
			{
				SuggestedFileName = "report",
				DefaultFileExtension = "csv",
			};
			_dialogs.Answer = new[] { Path.Combine(_temp, "report") };
			var saved = save.PickSaveFileAsync().Get();
			Assert.Equal(Path.Combine(_temp, "report.csv"), saved.Path);
			Assert.False(File.Exists(saved.Path));
			Assert.Equal(FileDialogKind.Save, _dialogs.Request.Kind);
			Assert.Equal("report", _dialogs.Request.FileName);

			_dialogs.Answer = new[] { _temp };
			var folder = new Microsoft.Windows.Storage.Pickers.FolderPicker(new WindowId(0)).PickSingleFolderAsync().Get();
			Assert.Equal(_temp, folder.Path);
		});
	}

	[Fact]
	public void Legacy_pickers_return_StorageFile_and_StorageFolder_and_the_save_picker_creates_the_file()
	{
		Run(() =>
		{
			var existing = Path.Combine(_temp, "in.txt");
			File.WriteAllText(existing, "data");
			_dialogs.Answer = new[] { existing };
			var open = new Windows.Storage.Pickers.FileOpenPicker
			{
				SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.Unspecified,
			};
			open.FileTypeFilter.Add("*");
			var file = open.PickSingleFileAsync().Get();
			Assert.Equal(existing, file.Path);
			Assert.Empty(_dialogs.Request!.Filters);

			var save = new Windows.Storage.Pickers.FileSavePicker { DefaultFileExtension = ".log" };
			save.FileTypeChoices.Add("Log", new List<string> { ".log" });
			_dialogs.Answer = new[] { Path.Combine(_temp, "out") };
			var created = save.PickSaveFileAsync().Get();
			Assert.Equal(Path.Combine(_temp, "out.log"), created.Path);
			Assert.True(File.Exists(created.Path));
			Assert.Equal("Log", _dialogs.Request.Filters.Single().Name);

			_dialogs.Answer = new[] { _temp };
			Assert.Equal(_temp, new Windows.Storage.Pickers.FolderPicker().PickSingleFolderAsync().Get().Path);
			_dialogs.Answer = null;
			Assert.Null(new Windows.Storage.Pickers.FolderPicker().PickSingleFolderAsync().Get());
		});
	}

	[Fact]
	public void InitializeWithWindow_and_WindowId_route_the_owner_window_to_the_dialog()
	{
		Run(() =>
		{
			var owner = new Wpf.Window();
			ulong seen = 0;
			PlatformServices.WindowResolver = handle =>
			{
				seen = handle;
				return owner;
			};
			_dialogs.Answer = null;
			var legacy = new Windows.Storage.Pickers.FileOpenPicker();
			InitializeWithWindow.Initialize(legacy, (IntPtr)1234);
			legacy.PickSingleFileAsync().Get();
			Assert.Same(owner, _dialogs.Request!.Owner);
			Assert.Equal(1234ul, seen);

			new Microsoft.Windows.Storage.Pickers.FileOpenPicker(new WindowId(77)).PickSingleFileAsync().Get();
			Assert.Equal(77ul, seen);

			legacy = new Windows.Storage.Pickers.FileOpenPicker();
			legacy.PickSingleFileAsync().Get();
			Assert.Null(_dialogs.Request.Owner);
			Assert.Throws<ArgumentNullException>(() => InitializeWithWindow.Initialize(null!, IntPtr.Zero));
		});
	}

	[Fact]
	public void Clipboard_round_trips_text_html_and_custom_formats_through_the_backend()
	{
		Run(() =>
		{
			var original = Wpf.Clipboard.Backend;
			Wpf.Clipboard.Backend = new Wpf.InMemoryClipboardBackend();
			int changes = 0;
			EventHandler<object> handler = (s, e) => changes++;
			Clipboard.ContentChanged += handler;
			try
			{
				Assert.Empty(Clipboard.GetContent().AvailableFormats);

				var package = new DataPackage();
				package.SetText("hello");
				package.SetHtmlFormat("<b>hi</b>");
				package.SetData("custom/format", "payload");
				Clipboard.SetContent(package);

				Assert.Equal("hello", Wpf.Clipboard.GetText());
				var view = Clipboard.GetContent();
				Assert.True(view.Contains(StandardDataFormats.Text));
				Assert.True(view.Contains(StandardDataFormats.Html));
				Assert.Equal("hello", view.GetTextAsync().Get());
				Assert.Equal("<b>hi</b>", view.GetHtmlFormatAsync().Get());
				Assert.Equal("payload", view.GetDataAsync("custom/format").Get());
				Assert.False(view.Contains(StandardDataFormats.Rtf));
				Assert.Throws<InvalidOperationException>(() => view.GetRtfAsync().Get());
				Assert.Equal(1, changes);

				Clipboard.Clear();
				Assert.Empty(Clipboard.GetContent().AvailableFormats);
				Assert.Equal(2, changes);
			}
			finally
			{
				Clipboard.ContentChanged -= handler;
				Wpf.Clipboard.Backend = original;
			}
		});
	}

	[Fact]
	public void Clipboard_shows_text_another_component_set_through_the_WPF_clipboard()
	{
		Run(() =>
		{
			var original = Wpf.Clipboard.Backend;
			Wpf.Clipboard.Backend = new Wpf.InMemoryClipboardBackend();
			try
			{
				Wpf.Clipboard.SetText("from wpf");
				var view = Clipboard.GetContent();
				Assert.Equal(new[] { StandardDataFormats.Text }, view.AvailableFormats);
				Assert.Equal("from wpf", view.GetTextAsync().Get());
			}
			finally
			{
				Wpf.Clipboard.Backend = original;
			}
		});
	}

	[Fact]
	public void AutomationProperties_mirror_onto_the_peer_and_the_UIA_peer()
	{
		Run(() =>
		{
			var label = new TextBlock { Text = "Name:" };
			var box = new Button { Content = "Go" };
			Assert.Equal(string.Empty, AutomationProperties.GetName(box));
			Assert.Null(AutomationProperties.GetLabeledBy(box));

			AutomationProperties.SetName(box, "Run it");
			AutomationProperties.SetAutomationId(box, "RunButton");
			AutomationProperties.SetHelpText(box, "Starts the run");
			AutomationProperties.SetLabeledBy(box, label);

			Assert.Equal("Run it", AutomationProperties.GetName(box));
			Assert.Equal("RunButton", box.GetValue(AutomationProperties.AutomationIdProperty));
			Assert.Same(label, AutomationProperties.GetLabeledBy(box));

			Assert.Equal("Run it", Wpf.Automation.AutomationProperties.GetName(box.Peer));
			var peer = Wpf.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(box.Peer)!;
			Assert.Equal("Run it", peer.GetName());
			Assert.Equal("RunButton", peer.GetAutomationId());
			Assert.Equal("Starts the run", peer.GetHelpText());
			Assert.Same(label.Peer, ((Wpf.Automation.Peers.UIElementAutomationPeer)peer.GetLabeledBy()!).Owner);

			AutomationProperties.SetLabeledBy(box, null!);
			Assert.Null(peer.GetLabeledBy());
			Assert.Throws<ArgumentNullException>(() => AutomationProperties.GetName(null!));
		});
	}
}
