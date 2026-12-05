using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Windows.Storage;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>The Windows App SDK ApplicationData, kept in a temporary publisher folder.</summary>
public sealed class UnpackagedAppDataTests : IDisposable
{
	readonly string _publisher = "Gtk4Test" + Guid.NewGuid().ToString("N");
	readonly string _root;

	public UnpackagedAppDataTests()
	{
		_root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), _publisher);
	}

	public void Dispose()
	{
		if (Directory.Exists(_root))
			Directory.Delete(_root, true);
	}

	[Fact]
	public void GetForUnpackaged_keeps_its_folders_below_the_publisher_and_product()
	{
		using var data = ApplicationData.GetForUnpackaged(_publisher, "App");
		string product = Path.Combine(_root, "App");
		Assert.Equal(Path.Combine(product, "LocalState"), data.LocalPath);
		Assert.Equal(Path.Combine(product, "LocalCache"), data.LocalCachePath);
		Assert.Equal(Path.Combine(product, "SharedLocal"), data.SharedLocalPath);
		Assert.Equal(Path.Combine(product, "TempState"), data.TemporaryPath);
		Assert.True(Directory.Exists(data.LocalPath));
		Assert.Equal(data.LocalPath, data.LocalFolder.Path);
		Assert.False(data.IsMachinePathSupported);
		Assert.Throws<ArgumentException>(() => ApplicationData.GetForUnpackaged("", "App"));
	}

	[Fact]
	public void Settings_persist_across_instances_and_containers_nest()
	{
		using (var data = ApplicationData.GetForUnpackaged(_publisher, "App"))
		{
			data.LocalSettings.Values["Count"] = 7;
			var child = data.LocalSettings.CreateContainer("Window", ApplicationDataCreateDisposition.Always);
			child.Values["Title"] = "Main";
			Assert.Equal("Window", child.Name);
			Assert.Equal(ApplicationDataLocality.Local, child.Locality);
		}
		using (var again = ApplicationData.GetForUnpackaged(_publisher, "App"))
		{
			Assert.Equal(7, again.LocalSettings.Values["Count"]);
			Assert.Contains("Window", again.LocalSettings.Containers.Keys);
			Assert.Equal("Main", again.LocalSettings.Containers["Window"].Values["Title"]);
			Assert.Throws<InvalidOperationException>(() =>
				again.LocalSettings.CreateContainer("Nope", ApplicationDataCreateDisposition.Existing));
			again.LocalSettings.DeleteContainer("Window");
			Assert.DoesNotContain("Window", again.LocalSettings.Containers.Keys);
			Assert.False(again.LocalSettings.Containers.Remove("Window"));
		}
	}

	[Fact]
	public async Task ClearAsync_empties_only_the_chosen_locality()
	{
		using var data = ApplicationData.GetForUnpackaged(_publisher, "App");
		File.WriteAllText(Path.Combine(data.LocalPath, "a.txt"), "a");
		File.WriteAllText(Path.Combine(data.LocalCachePath, "b.txt"), "b");
		data.LocalSettings.Values["K"] = "V";
		await data.ClearAsync(ApplicationDataLocality.LocalCache);
		Assert.Empty(Directory.GetFiles(data.LocalCachePath));
		Assert.Single(Directory.GetFiles(data.LocalPath));
		await data.ClearAsync(ApplicationDataLocality.Local);
		Assert.Empty(Directory.GetFiles(data.LocalPath));
		Assert.False(data.LocalSettings.Values.ContainsKey("K"));
		await Assert.ThrowsAsync<NotSupportedException>(async () => await data.ClearAsync(ApplicationDataLocality.Machine));
	}

	[Fact]
	public void GetDefault_shares_the_folders_of_the_Windows_Storage_data()
	{
		string root = Path.Combine(_root, "default");
		global::Windows.Storage.ApplicationData.SetCurrent(
			new global::Windows.Storage.ApplicationData(root, Path.Combine(root, "TempState")));
		try
		{
			using var data = ApplicationData.GetDefault();
			var current = global::Windows.Storage.ApplicationData.Current;
			Assert.Equal(current.LocalFolder.Path, data.LocalPath);
			Assert.Equal(current.TemporaryFolder.Path, data.TemporaryPath);
			data.LocalSettings.Values["Shared"] = "x";
			Assert.Equal("x", current.LocalSettings.Values["Shared"]);
		}
		finally
		{
			global::Windows.Storage.ApplicationData.SetCurrent(null);
		}
	}
}
