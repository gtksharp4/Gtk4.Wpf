using Windows.ApplicationModel.DataTransfer;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class NativeClipboardGuardTests : GtkTestBase
{
	[Fact]
	public void The_test_run_never_pushes_WinUI_clipboard_content_to_the_desktop_clipboard() => Run(() =>
	{
		Assert.False(System.Windows.GtkClipboardBackend.NativeEnabled);
		var native = Gdk.Display.Default?.Clipboard;
		Assert.NotNull(native);

		var package = new DataPackage();
		package.SetText("guard text");
		Clipboard.SetContent(package);

		// IsLocal is true only while this process owns the native clipboard content.
		Assert.False(native!.IsLocal);
		Assert.True(Clipboard.GetContent().Contains(StandardDataFormats.Text));
		Clipboard.Clear();
	});
}
