using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Interop;

public class WindowInteropHelperTests : WpfGtkTestBase
{
	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	static extern bool IsWindow(IntPtr hWnd);

	[Fact]
	public void A_null_window_is_rejected()
	{
		Assert.Throws<ArgumentNullException>(() => new WindowInteropHelper(null!));
	}

	[Fact]
	public void The_handle_is_zero_until_the_native_window_exists() => Run(() =>
	{
		var window = new WpfWindow();
		Assert.Equal(IntPtr.Zero, new WindowInteropHelper(window).Handle);
	});

	[Fact]
	public void EnsureHandle_creates_the_native_window_without_showing_it_and_raises_SourceInitialized() => Run(() =>
	{
		var window = new WpfWindow();
		int initialized = 0;
		window.SourceInitialized += (s, e) => initialized++;
		var helper = new WindowInteropHelper(window);

		var handle = helper.EnsureHandle();
		Assert.Equal(1, initialized);
		Assert.False(window.IsVisible);
		Assert.False(window.IsLoaded);
		Assert.Equal(1, initialized);
		Assert.Equal(handle, helper.Handle);
		Assert.Equal(handle, helper.EnsureHandle());
		Assert.Equal(1, initialized);
		if (OperatingSystem.IsWindows())
		{
			Assert.True(window.Widget.IsRealized);
			Assert.NotEqual(IntPtr.Zero, handle);
			Assert.True(IsWindow(handle));
		}
		else
		{
			// X11, Wayland and Quartz expose no handle, so EnsureHandle does not realize (map) the window there.
			Assert.Equal(IntPtr.Zero, handle);
		}
		window.Close();
	});

	[Fact]
	public void EnsureHandle_after_close_throws() => Run(() =>
	{
		var window = new WpfWindow();
		window.Show();
		window.Close();
		Assert.Throws<InvalidOperationException>(() => new WindowInteropHelper(window).EnsureHandle());
	});

	[Fact]
	public void Owner_follows_the_Owner_window_and_assigning_a_handle_or_zero_changes_it() => Run(() =>
	{
		var app = new Application();
		var owner = new WpfWindow();
		var owned = new WpfWindow();
		var ownerHelper = new WindowInteropHelper(owner);
		var ownedHelper = new WindowInteropHelper(owned);
		ownerHelper.EnsureHandle();
		ownedHelper.EnsureHandle();
		try
		{
			Assert.Equal(IntPtr.Zero, ownedHelper.Owner);

			owned.Owner = owner;
			Assert.Equal(ownerHelper.Handle, ownedHelper.Owner);

			ownedHelper.Owner = IntPtr.Zero;
			Assert.Null(owned.Owner);

			// Only the native handle of a window of this application can name an owner.
			ownedHelper.Owner = (IntPtr)0x1234;
			Assert.Null(owned.Owner);
			if (ownerHelper.Handle != IntPtr.Zero)
			{
				ownedHelper.Owner = ownerHelper.Handle;
				Assert.Same(owner, owned.Owner);
			}
		}
		finally
		{
			owned.Close();
			owner.Close();
		}
	});
}
