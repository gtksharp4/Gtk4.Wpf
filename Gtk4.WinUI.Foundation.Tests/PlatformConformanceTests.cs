using System;
using System.Linq;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>
/// The platform services (phase 6) are covered by the general conformance test; this pins that each family is
/// present in our assemblies and resolves in the real Windows SDK or Windows App SDK metadata.
/// </summary>
public sealed class PlatformConformanceTests : IClassFixture<SurfaceFixture>
{
	readonly SurfaceContext _context;

	public PlatformConformanceTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Theory]
	[InlineData("Windows.Foundation.IAsyncOperation`1")]
	[InlineData("Windows.Foundation.IAsyncAction")]
	[InlineData("System.WindowsRuntimeSystemExtensions")]
	[InlineData("Windows.Storage.StorageFile")]
	[InlineData("Windows.Storage.StorageFolder")]
	[InlineData("Windows.Storage.FileIO")]
	[InlineData("Windows.Storage.PathIO")]
	[InlineData("Windows.Storage.ApplicationData")]
	[InlineData("Windows.Storage.ApplicationDataContainer")]
	[InlineData("Windows.Storage.KnownFolders")]
	[InlineData("Windows.Storage.Streams.IRandomAccessStream")]
	[InlineData("Windows.Storage.Streams.InMemoryRandomAccessStream")]
	[InlineData("System.IO.WindowsRuntimeStreamExtensions")]
	[InlineData("System.IO.WindowsRuntimeStorageExtensions")]
	[InlineData("Windows.Storage.Pickers.FileOpenPicker")]
	[InlineData("Windows.Storage.Pickers.FileSavePicker")]
	[InlineData("Windows.Storage.Pickers.FolderPicker")]
	[InlineData("Microsoft.Windows.Storage.Pickers.FileOpenPicker")]
	[InlineData("Microsoft.Windows.Storage.Pickers.FileSavePicker")]
	[InlineData("Microsoft.Windows.Storage.Pickers.FolderPicker")]
	[InlineData("Microsoft.Windows.Storage.Pickers.PickFileResult")]
	[InlineData("Microsoft.UI.WindowId")]
	[InlineData("WinRT.Interop.InitializeWithWindow")]
	[InlineData("Windows.ApplicationModel.DataTransfer.Clipboard")]
	[InlineData("Windows.ApplicationModel.DataTransfer.DataPackage")]
	[InlineData("Windows.ApplicationModel.DataTransfer.DataPackageView")]
	[InlineData("Windows.System.Launcher")]
	[InlineData("Windows.System.LauncherOptions")]
	[InlineData("Windows.ApplicationModel.Package")]
	[InlineData("Windows.ApplicationModel.PackageId")]
	[InlineData("Microsoft.UI.Xaml.Automation.AutomationProperties")]
	public void The_type_exists_here_and_in_the_real_projection(string name)
	{
		Assert.Contains(name, _context.OurTypes().Select(t => t.FullName));
		Assert.NotNull(_context.FindReal(name));
	}

	[Fact]
	public void The_implemented_members_keep_their_WinRT_shape()
	{
		var storage = _context.OurTypes().Single(t => t.FullName == "Windows.Storage.StorageFile");
		var method = storage.GetMethod("GetFileFromPathAsync")!;
		Assert.Equal("Windows.Foundation.IAsyncOperation`1[Windows.Storage.StorageFile]", method.ReturnType.ToString());
		Assert.Equal("path", method.GetParameters().Single().Name);
		var launcher = _context.OurTypes().Single(t => t.FullName == "Windows.System.Launcher");
		var launch = launcher.GetMethods().Where(m => m.Name == "LaunchUriAsync").ToList();
		Assert.Equal(2, launch.Count);
		Assert.All(launch, m => Assert.Equal("Windows.Foundation.IAsyncOperation`1[System.Boolean]", m.ReturnType.ToString()));
	}
}
