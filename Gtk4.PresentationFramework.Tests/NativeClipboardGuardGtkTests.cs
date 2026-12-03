using System.Collections.Specialized;
using System.Windows;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

public class NativeClipboardGuardGtkTests : WpfGtkTestBase
{
	[Fact]
	public void The_test_run_never_pushes_content_to_the_desktop_clipboard() => Run(() =>
	{
		Assert.False(GtkClipboardBackend.NativeEnabled);
		var native = Gdk.Display.Default?.Clipboard;
		Assert.NotNull(native);
		var backend = new GtkClipboardBackend();

		backend.SetText("guard text");
		backend.SetDataObject(new DataObject(DataFormats.FileDrop, new[] { "/tmp/guard.txt" }));
		backend.Clear();

		// IsLocal is true only while this process owns the native clipboard content.
		Assert.False(native!.IsLocal);
		Assert.Null(backend.GetText());
	});

	[Fact]
	public void The_in_memory_mirror_still_serves_reads_with_the_native_clipboard_off() => Run(() =>
	{
		var backend = new GtkClipboardBackend();
		backend.SetText("mirrored");
		Assert.Equal("mirrored", backend.GetText());
		Assert.True(backend.ContainsText());
	});
}
