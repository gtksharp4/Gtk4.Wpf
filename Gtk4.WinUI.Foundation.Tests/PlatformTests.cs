using System;
using System.IO;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Foundation.Collections;
using Windows.Storage;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class ApplicationDataTests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gtk4winui-appdata-" + Guid.NewGuid().ToString("N"));
	ApplicationData _data;

	public ApplicationDataTests()
	{
		_data = Create();
		ApplicationData.SetCurrent(_data);
	}

	public void Dispose()
	{
		ApplicationData.SetCurrent(null);
		if (Directory.Exists(_root))
			Directory.Delete(_root, true);
	}

	ApplicationData Create() => new ApplicationData(Path.Combine(_root, "pkg"), Path.Combine(_root, "temp"));

	[Fact]
	public void The_folders_exist_and_are_distinct()
	{
		var paths = new[]
		{
			_data.LocalFolder.Path, _data.RoamingFolder.Path, _data.TemporaryFolder.Path, _data.LocalCacheFolder.Path,
		};
		Assert.All(paths, p => Assert.True(Directory.Exists(p)));
		Assert.Equal(paths.Length, new System.Collections.Generic.HashSet<string>(paths).Count);
		Assert.Same(_data, ApplicationData.Current);
	}

	[Fact]
	public async Task Local_files_survive_a_new_ApplicationData_over_the_same_root()
	{
		var file = await _data.LocalFolder.CreateFileAsync("keep.txt");
		await FileIO.WriteTextAsync(file, "kept");
		var again = Create();
		Assert.Equal("kept", await FileIO.ReadTextAsync(await again.LocalFolder.GetFileAsync("keep.txt")));
	}

	[Fact]
	public void Reading_a_missing_setting_returns_null()
	{
		Assert.Null(_data.LocalSettings.Values["missing"]);
	}

	[Fact]
	public void Settings_store_the_supported_types_and_persist()
	{
		var values = _data.LocalSettings.Values;
		var when = new DateTimeOffset(2026, 5, 6, 7, 8, 9, TimeSpan.FromHours(2));
		var guid = Guid.NewGuid();
		values["s"] = "text <&>";
		values["b"] = true;
		values["i"] = -5;
		values["u"] = 7u;
		values["l"] = long.MinValue;
		values["d"] = 0.1;
		values["f"] = 1.5f;
		values["c"] = 'x';
		values["g"] = guid;
		values["t"] = TimeSpan.FromSeconds(90);
		values["o"] = when;

		var reloaded = Create().LocalSettings.Values;
		Assert.Equal("text <&>", reloaded["s"]);
		Assert.Equal(true, reloaded["b"]);
		Assert.Equal(-5, reloaded["i"]);
		Assert.Equal(7u, reloaded["u"]);
		Assert.Equal(long.MinValue, reloaded["l"]);
		Assert.Equal(0.1, reloaded["d"]);
		Assert.Equal(1.5f, reloaded["f"]);
		Assert.Equal('x', reloaded["c"]);
		Assert.Equal(guid, reloaded["g"]);
		Assert.Equal(TimeSpan.FromSeconds(90), reloaded["t"]);
		Assert.Equal(when, reloaded["o"]);
		Assert.Equal(11, reloaded.Count);
	}

	[Fact]
	public void Local_and_roaming_settings_are_separate()
	{
		_data.LocalSettings.Values["k"] = 1;
		Assert.False(_data.RoamingSettings.Values.ContainsKey("k"));
		Assert.Equal(ApplicationDataLocality.Roaming, _data.RoamingSettings.Locality);
	}

	[Fact]
	public void Unsupported_values_are_rejected()
	{
		var values = _data.LocalSettings.Values;
		Assert.Throws<ArgumentException>(() => values["x"] = new object());
		Assert.Throws<ArgumentException>(() => values["x"] = null!);
		Assert.Throws<ArgumentException>(() => values.Add("y", new int[0]));
	}

	[Fact]
	public void Remove_clear_and_MapChanged_report_changes()
	{
		var values = _data.LocalSettings.Values;
		var changes = new System.Collections.Generic.List<(CollectionChange, string)>();
		values.MapChanged += (sender, e) => changes.Add((e.CollectionChange, e.Key));
		values["a"] = 1;
		values["a"] = 2;
		Assert.True(values.Remove("a"));
		Assert.False(values.Remove("a"));
		values["b"] = 1;
		values.Clear();
		Assert.Equal(new[]
		{
			(CollectionChange.ItemInserted, "a"), (CollectionChange.ItemChanged, "a"),
			(CollectionChange.ItemRemoved, "a"), (CollectionChange.ItemInserted, "b"), (CollectionChange.Reset, ""),
		}, changes);
		Assert.Empty(values);
	}

	[Fact]
	public void Containers_nest_and_delete()
	{
		var settings = _data.LocalSettings;
		Assert.Throws<InvalidOperationException>(
			() => settings.CreateContainer("c", ApplicationDataCreateDisposition.Existing));
		var container = settings.CreateContainer("c", ApplicationDataCreateDisposition.Always);
		container.Values["v"] = "inner";
		Assert.Equal("inner", Create().LocalSettings.Containers["c"].Values["v"]);
		Assert.False(settings.Values.ContainsKey("v"));
		settings.DeleteContainer("c");
		Assert.Empty(settings.Containers);
	}

	[Fact]
	public async Task ClearAsync_empties_the_folders_and_settings()
	{
		await _data.LocalFolder.CreateFileAsync("x.txt");
		await _data.TemporaryFolder.CreateFileAsync("t.txt");
		_data.LocalSettings.Values["k"] = 1;
		await _data.ClearAsync(ApplicationDataLocality.Local);
		Assert.Empty(await _data.LocalFolder.GetItemsAsync());
		Assert.Empty(_data.LocalSettings.Values);
		Assert.Single(await _data.TemporaryFolder.GetItemsAsync());
		await _data.ClearAsync();
		Assert.Empty(await _data.TemporaryFolder.GetItemsAsync());
	}

	[Fact]
	public void SignalDataChanged_raises_DataChanged()
	{
		int raised = 0;
		_data.DataChanged += (sender, args) => raised++;
		_data.SignalDataChanged();
		Assert.Equal(1, raised);
	}
}

public sealed class PackageTests : IDisposable
{
	public void Dispose() => AppIdentity.Override(null);

	[Fact]
	public void The_default_identity_comes_from_the_entry_assembly_and_is_stable()
	{
		var first = Package.Current;
		Assert.False(string.IsNullOrEmpty(first.Id.Name));
		Assert.Equal(first.Id.Name + "_" + first.Id.PublisherId, first.Id.FamilyName);
		Assert.Equal(13, first.Id.PublisherId.Length);
		Assert.Same(first, Package.Current);
		Assert.Equal(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar), first.InstalledPath);
		Assert.Equal(first.InstalledPath, first.InstalledLocation.Path);
	}

	[Fact]
	public void An_explicit_identity_drives_the_package()
	{
		AppIdentity.Override(new AppIdentity("Contoso.Notes", "CN=Contoso", new Version(1, 2, 3, 4), "Notes", "Contoso"));
		var package = Package.Current;
		Assert.Equal("Contoso.Notes", package.Id.Name);
		Assert.Equal("CN=Contoso", package.Id.Publisher);
		Assert.Equal("Notes", package.DisplayName);
		Assert.Equal("Contoso", package.PublisherDisplayName);
		Assert.Equal(new PackageVersion(1, 2, 3, 4), package.Id.Version);
		Assert.Equal(1, package.Id.Version.Major);
		Assert.StartsWith("Contoso.Notes_1.2.3.4_", package.Id.FullName);
		Assert.EndsWith("__" + package.Id.PublisherId, package.Id.FullName);
	}

	[Fact]
	public void The_publisher_id_is_deterministic_and_base32()
	{
		var id = AppIdentity.ComputePublisherId("CN=Contoso");
		Assert.Equal(id, AppIdentity.ComputePublisherId("CN=Contoso"));
		Assert.NotEqual(id, AppIdentity.ComputePublisherId("CN=Fabrikam"));
		Assert.Matches("^[0-9a-hjkmnp-tv-z]{13}$", id);
	}
}
