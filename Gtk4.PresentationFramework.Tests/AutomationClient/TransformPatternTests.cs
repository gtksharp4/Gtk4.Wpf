using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.AutomationClient;

public class TransformPatternTests : UiaTestBase
{
	[StructLayout(LayoutKind.Sequential)]
	struct NativeRect
	{
		public int Left, Top, Right, Bottom;
	}

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

	static TransformPattern WindowTransform() =>
		(TransformPattern)Find("MainWindow").GetCurrentPattern(TransformPattern.Pattern);

	[Fact]
	public void The_pattern_identifiers_are_the_UIA_ones() => Run(() =>
	{
		Assert.Same(TransformPatternIdentifiers.Pattern, TransformPattern.Pattern);
		Assert.Equal(10016, TransformPattern.Pattern.Id);
		Assert.Equal(30087, TransformPattern.CanMoveProperty.Id);
		Assert.Equal(30088, TransformPattern.CanResizeProperty.Id);
		Assert.Equal(30089, TransformPattern.CanRotateProperty.Id);
	});

	[Fact]
	public void A_window_supports_the_pattern_and_a_button_does_not() => Run(() =>
	{
		OpenForm();
		Assert.True(Find("MainWindow").TryGetCurrentPattern(TransformPattern.Pattern, out _));
		Assert.False(Find("Ok").TryGetCurrentPattern(TransformPattern.Pattern, out _));
	});

	[Fact]
	public void Current_reports_resize_rotate_and_move_support_of_the_window() => Run(() =>
	{
		OpenForm();
		var info = WindowTransform().Current;
		Assert.True(info.CanResize);
		Assert.False(info.CanRotate);
		Assert.Equal(OperatingSystem.IsWindows(), info.CanMove);
		Assert.Equal(true, Find("MainWindow").GetCurrentPropertyValue(TransformPattern.CanResizeProperty));
		Assert.Equal(false, Find("MainWindow").GetCurrentPropertyValue(TransformPattern.CanRotateProperty));
	});

	[Fact]
	public void Resize_sets_the_window_size() => Run(() =>
	{
		var f = OpenForm();
		WindowTransform().Resize(320, 410);
		Assert.Equal(320, f.Window.Width);
		Assert.Equal(410, f.Window.Height);
	});

	[Fact]
	public void Resize_of_a_fixed_size_window_and_Rotate_throw_InvalidOperationException() => Run(() =>
	{
		var f = OpenForm();
		var transform = WindowTransform();
		Assert.Throws<InvalidOperationException>(() => transform.Rotate(90));
		f.Window.ResizeMode = ResizeMode.NoResize;
		Assert.False(transform.Current.CanResize);
		Assert.Throws<InvalidOperationException>(() => transform.Resize(100, 100));
	});

	[Fact]
	public void Move_throws_where_the_window_has_no_native_handle()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows windows have a native handle.");
		Run(() =>
		{
			OpenForm();
			Assert.Throws<InvalidOperationException>(() => WindowTransform().Move(10, 10));
		});
	}

	[Fact]
	public void Move_positions_the_native_window_on_Windows()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Positioning needs a native Windows handle.");
		Run(() =>
		{
			var f = OpenForm();
			WindowTransform().Move(120, 80);
			var handle = new System.Windows.Interop.WindowInteropHelper(f.Window).Handle;
			Assert.True(GetWindowRect(handle, out var rect));
			Assert.Equal(120, rect.Left);
			Assert.Equal(80, rect.Top);
		});
	}
}
