using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.Windows.ApplicationModel.Background;
using Microsoft.Windows.ApplicationModel.DynamicDependency;
using Microsoft.Windows.Management.Deployment;
using Microsoft.Windows.PushNotifications;
using Microsoft.Windows.Storage;
using Windows.ApplicationModel.Background;
using Windows.UI;
using Windows.UI.Core;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class ColorHelperDisplayNameTests
{
	[Fact]
	public void A_named_colour_gives_its_name_and_a_near_one_the_nearest_name()
	{
		Assert.Equal("Red", ColorHelper.ToDisplayName(Colors.Red));
		Assert.Equal("Black", ColorHelper.ToDisplayName(Colors.Black));
		Assert.Equal("Red", ColorHelper.ToDisplayName(Color.FromArgb(255, 254, 1, 0)));
		Assert.Equal("Black", ColorHelper.ToDisplayName(Color.FromArgb(255, 1, 2, 3)));
	}

	[Fact]
	public void A_fully_transparent_colour_is_Transparent_whatever_its_rgb()
	{
		Assert.Equal("Transparent", ColorHelper.ToDisplayName(Color.FromArgb(0, 12, 34, 56)));
		Assert.Equal("Transparent", ColorHelper.ToDisplayName(Colors.Transparent));
	}
}

public sealed class PublisherCacheTests : IDisposable
{
	readonly string _publisher = "Gtk4Test" + Guid.NewGuid().ToString("N");
	readonly string _root;

	public PublisherCacheTests()
	{
		_root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), _publisher);
	}

	public void Dispose()
	{
		if (Directory.Exists(_root))
			Directory.Delete(_root, true);
	}

	[Fact]
	public void Two_products_of_one_publisher_share_the_publisher_cache_folder()
	{
		using var one = ApplicationData.GetForUnpackaged(_publisher, "One");
		using var two = ApplicationData.GetForUnpackaged(_publisher, "Two");
		string path = one.GetPublisherCachePath("Shared");
		Assert.Equal(Path.Combine(_root, "PublisherCache", "Shared"), path);
		Assert.Equal(path, two.GetPublisherCachePath("Shared"));
		Assert.True(Directory.Exists(path));
		Assert.Equal(path, one.GetPublisherCacheFolder("Shared").Path);
		Assert.NotEqual(one.LocalPath, path);
	}

	[Fact]
	public async Task Clearing_the_publisher_cache_empties_it_and_keeps_the_folder()
	{
		using var data = ApplicationData.GetForUnpackaged(_publisher, "App");
		string path = data.GetPublisherCachePath("Cache");
		File.WriteAllText(Path.Combine(path, "a.txt"), "x");
		Directory.CreateDirectory(Path.Combine(path, "sub"));
		File.WriteAllText(Path.Combine(path, "sub", "b.txt"), "y");
		await data.ClearPublisherCacheFolderAsync("Cache");
		Assert.True(Directory.Exists(path));
		Assert.Empty(Directory.GetFileSystemEntries(path));
	}

	[Theory]
	[InlineData("")]
	[InlineData("a/b")]
	public void A_name_that_is_not_one_path_segment_is_refused(string name)
	{
		using var data = ApplicationData.GetForUnpackaged(_publisher, "App");
		Assert.Throws<ArgumentException>(() => data.GetPublisherCachePath(name));
		Assert.Throws<ArgumentException>(() => data.GetPublisherCacheFolder(name));
	}

	[Fact]
	public void The_machine_folder_is_null_as_the_machine_path_is_not_supported()
	{
		using var data = ApplicationData.GetForUnpackaged(_publisher, "App");
		Assert.False(data.IsMachinePathSupported);
		Assert.Equal(string.Empty, data.MachinePath);
		Assert.Null(data.MachineFolder);
	}

	[Fact]
	public void The_app_data_of_a_package_family_fails_as_there_are_no_packages()
	{
		var error = Assert.Throws<COMException>(() => ApplicationData.GetForPackageFamily("Contoso.App_8wekyb3d8bbwe"));
		Assert.Equal(unchecked((int)0x80070032), error.HResult);
		Assert.Throws<ArgumentException>(() => ApplicationData.GetForPackageFamily(""));
	}
}

public sealed class PushDeferralTests
{
	sealed class Instance : IBackgroundTaskInstance
	{
		public Guid InstanceId => Guid.Empty;

		public uint Progress { get; set; }

		public uint SuspendedCount => 0;

		public BackgroundTaskRegistration Task => null!;

		public object TriggerDetails => null!;

		public event BackgroundTaskCanceledEventHandler? Canceled;

		public BackgroundTaskDeferral GetDeferral() => null!;

		public void Raise() => Canceled?.Invoke(this, BackgroundTaskCancellationReason.Abort);
	}

	[Fact]
	public void The_event_is_complete_only_when_every_deferral_taken_is_completed()
	{
		var args = new PushNotificationReceivedEventArgs(new byte[] { 1, 2 });
		Assert.True(args.IsCompleted);
		var first = args.GetDeferral();
		var second = args.GetDeferral();
		Assert.False(args.IsCompleted);
		first.Complete();
		first.Complete();
		Assert.False(args.IsCompleted);
		second.Complete();
		Assert.True(args.IsCompleted);
		Assert.Equal(new byte[] { 1, 2 }, args.Payload);
	}

	[Fact]
	public void Canceled_handlers_get_the_instance_and_the_reason_and_can_be_removed()
	{
		var args = new PushNotificationReceivedEventArgs(Array.Empty<byte>());
		var instance = new Instance();
		BackgroundTaskCancellationReason? reason = null;
		IBackgroundTaskInstance? sender = null;
		BackgroundTaskCanceledEventHandler handler = (s, r) =>
		{
			sender = s;
			reason = r;
		};
		args.Canceled += handler;
		args.Cancel(instance, BackgroundTaskCancellationReason.EnergySaver);
		Assert.Same(instance, sender);
		Assert.Equal(BackgroundTaskCancellationReason.EnergySaver, reason);
		reason = null;
		args.Canceled -= handler;
		args.Cancel(instance, BackgroundTaskCancellationReason.Abort);
		Assert.Null(reason);
	}
}

public sealed class BackgroundTaskBuilderTests
{
	sealed class Trigger : IBackgroundTrigger
	{
	}

	sealed class Condition : IBackgroundCondition
	{
	}

	[Fact]
	public void The_builder_keeps_its_settings_and_validates_them()
	{
		var builder = new BackgroundTaskBuilder { Name = "Sync" };
		var trigger = new Trigger();
		builder.SetTrigger(trigger);
		builder.SetTaskEntryPointClsid(Guid.Parse("11111111-2222-3333-4444-555555555555"));
		builder.AddCondition(new Condition());
		Assert.Equal("Sync", builder.Name);
		Assert.Same(trigger, builder.Trigger);
		Assert.Single(builder.Conditions);
		Assert.Throws<ArgumentNullException>(() => builder.SetTrigger(null!));
		Assert.Throws<ArgumentNullException>(() => builder.AddCondition(null!));
	}

	[Fact]
	public void Registering_fails_as_there_is_no_background_task_host()
	{
		var builder = new BackgroundTaskBuilder { Name = "Sync" };
		builder.SetTrigger(new Trigger());
		var error = Assert.Throws<COMException>(() => builder.Register());
		Assert.Equal(unchecked((int)0x80070032), error.HResult);
		Assert.Throws<COMException>(() => builder.Register("Other"));
		Assert.Throws<ArgumentNullException>(() => builder.Register(null!));
		Assert.Empty(BackgroundTaskRegistration.AllTasks);
		Assert.Empty(BackgroundTaskRegistration.AllTaskGroups);
	}

	[Fact]
	public void A_registration_group_has_its_id_and_name_and_no_tasks()
	{
		var group = new BackgroundTaskRegistrationGroup("g1", "Group");
		Assert.Equal("g1", group.Id);
		Assert.Equal("Group", group.Name);
		Assert.Empty(group.AllTasks);
		Assert.Equal("g2", new BackgroundTaskRegistrationGroup("g2").Name);
		Assert.Throws<ArgumentException>(() => new BackgroundTaskRegistrationGroup(""));
	}
}

public sealed class SmallPlatformTypeTests
{
	[Fact]
	public void PackageSetItem_keeps_its_processor_architecture_filter()
	{
		var item = new PackageSetItem();
		Assert.Equal(PackageDependencyProcessorArchitectures.None, item.ProcessorArchitectureFilter);
		item.ProcessorArchitectureFilter = PackageDependencyProcessorArchitectures.X64 | PackageDependencyProcessorArchitectures.Arm64;
		Assert.Equal(PackageDependencyProcessorArchitectures.X64 | PackageDependencyProcessorArchitectures.Arm64,
			item.ProcessorArchitectureFilter);
	}

	[Fact]
	public void CoreCursor_keeps_its_type_and_id()
	{
		var cursor = new CoreCursor(CoreCursorType.Custom, 101);
		Assert.Equal(CoreCursorType.Custom, cursor.Type);
		Assert.Equal(101u, cursor.Id);
	}
}
