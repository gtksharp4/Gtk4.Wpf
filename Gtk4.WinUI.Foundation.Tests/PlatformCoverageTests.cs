using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.ApplicationModel.WindowsAppRuntime;
using Windows.ApplicationModel.Activation;
using Windows.Foundation.Collections;
using Windows.Foundation.Metadata;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class DeploymentManagerTests
{
	[Fact]
	public void GetStatus_and_Initialize_report_Ok_without_an_error()
	{
		foreach (var result in new[]
		{
			DeploymentManager.GetStatus(),
			DeploymentManager.Initialize(),
			DeploymentManager.Initialize(new DeploymentInitializeOptions { ForceDeployment = true, OnErrorShowUI = true }),
		})
		{
			Assert.Equal(DeploymentStatus.Ok, result.Status);
			Assert.Null(result.ExtendedError);
		}
	}

	[Fact]
	public void Initialize_rejects_null_options()
	{
		Assert.Throws<ArgumentNullException>(() => DeploymentManager.Initialize(null!));
	}

	[Fact]
	public void The_options_keep_their_values_and_default_to_false()
	{
		var options = new DeploymentInitializeOptions();
		Assert.False(options.ForceDeployment);
		Assert.False(options.OnErrorShowUI);
		options.ForceDeployment = true;
		Assert.True(options.ForceDeployment);
	}

	[Fact]
	public void A_result_carries_the_status_and_error_it_was_built_with()
	{
		var error = new InvalidOperationException("x");
		var result = new DeploymentResult(DeploymentStatus.PackageInstallFailed, error);
		Assert.Equal(DeploymentStatus.PackageInstallFailed, result.Status);
		Assert.Same(error, result.ExtendedError);
	}
}

public sealed class ApiInformationTests
{
	[Theory]
	[InlineData("Windows.Storage.StorageFile", true)]
	[InlineData("Microsoft.UI.Xaml.Controls.Button", true)]
	[InlineData("Windows.Devices.Geolocation.Geolocator", false)]
	[InlineData("", false)]
	public void IsTypePresent_follows_the_implemented_types(string name, bool expected)
	{
		Assert.Equal(expected, ApiInformation.IsTypePresent(name));
	}

	[Fact]
	public void IsMethodPresent_matches_the_name_and_the_parameter_count()
	{
		Assert.True(ApiInformation.IsMethodPresent("Windows.Storage.StorageFile", "GetFileFromPathAsync"));
		Assert.True(ApiInformation.IsMethodPresent("Windows.Storage.StorageFile", "GetFileFromPathAsync", 1));
		Assert.False(ApiInformation.IsMethodPresent("Windows.Storage.StorageFile", "GetFileFromPathAsync", 2));
		Assert.False(ApiInformation.IsMethodPresent("Windows.Storage.StorageFile", "NoSuchMethod"));
		Assert.False(ApiInformation.IsMethodPresent("No.Such.Type", "GetFileFromPathAsync"));
	}

	[Fact]
	public void Property_event_and_enum_checks_use_the_public_surface()
	{
		Assert.True(ApiInformation.IsPropertyPresent("Microsoft.UI.Xaml.Controls.Button", "Content"));
		Assert.True(ApiInformation.IsWriteablePropertyPresent("Microsoft.UI.Xaml.Controls.Button", "Content"));
		Assert.False(ApiInformation.IsReadOnlyPropertyPresent("Microsoft.UI.Xaml.Controls.Button", "Content"));
		Assert.True(ApiInformation.IsReadOnlyPropertyPresent("Windows.Storage.StorageFile", "Path"));
		Assert.False(ApiInformation.IsWriteablePropertyPresent("Windows.Storage.StorageFile", "Path"));
		Assert.True(ApiInformation.IsEventPresent("Microsoft.UI.Xaml.Controls.Button", "Click"));
		Assert.False(ApiInformation.IsEventPresent("Microsoft.UI.Xaml.Controls.Button", "Nothing"));
		Assert.True(ApiInformation.IsEnumNamedValuePresent("Windows.ApplicationModel.Activation.ActivationKind", "Protocol"));
		Assert.False(ApiInformation.IsEnumNamedValuePresent("Windows.ApplicationModel.Activation.ActivationKind", "Nope"));
		Assert.False(ApiInformation.IsEnumNamedValuePresent("Microsoft.UI.Xaml.Controls.Button", "Click"));
	}

	[Theory]
	[InlineData("Windows.Foundation.UniversalApiContract", 1, 0, true)]
	[InlineData("Windows.Foundation.UniversalApiContract", 7, 0, true)]
	[InlineData("Windows.Foundation.UniversalApiContract", 7, 1, false)]
	[InlineData("Windows.Foundation.UniversalApiContract", 8, 0, false)]
	[InlineData("Windows.Foundation.FoundationContract", 3, 0, true)]
	[InlineData("Windows.Foundation.FoundationContract", 4, 0, false)]
	[InlineData("Windows.Phone.PhoneContract", 1, 0, false)]
	public void IsApiContractPresent_answers_up_to_the_Windows_App_SDK_baseline(string name, int major, int minor,
		bool expected)
	{
		Assert.Equal(expected, ApiInformation.IsApiContractPresent(name, (ushort)major, (ushort)minor));
		if (minor == 0)
			Assert.Equal(expected, ApiInformation.IsApiContractPresent(name, (ushort)major));
	}
}

public sealed class ValueSetTests
{
	[Fact]
	public void MapChanged_reports_each_kind_of_change_with_the_set_as_sender()
	{
		var set = new ValueSet();
		var seen = new System.Collections.Generic.List<(CollectionChange, string, object)>();
		set.MapChanged += (sender, e) =>
		{
			Assert.Same(set, sender);
			seen.Add((e.CollectionChange, e.Key, sender.ContainsKey(e.Key) ? sender[e.Key] : null!));
		};

		set["a"] = 1;
		set["a"] = 2;
		set.Remove("a");
		set.Add("b", "x");
		set.Clear();

		Assert.Equal(
			new (CollectionChange, string, object)[]
			{
				(CollectionChange.ItemInserted, "a", 1), (CollectionChange.ItemChanged, "a", 2),
				(CollectionChange.ItemRemoved, "a", null!), (CollectionChange.ItemInserted, "b", "x"),
				(CollectionChange.Reset, string.Empty, null!),
			},
			seen);
	}

	[Fact]
	public void A_ValueSet_rejects_values_that_are_not_WinRT_value_types_but_a_PropertySet_takes_them()
	{
		Assert.Throws<ArgumentException>(() => new ValueSet().Add("o", new object()));
		Assert.Throws<ArgumentException>(() => new ValueSet()["l"] = new System.Collections.Generic.List<int>());
		var ok = new ValueSet { };
		ok["i"] = 1;
		ok["s"] = "s";
		ok["g"] = Guid.NewGuid();
		ok["when"] = DateTimeOffset.Now;
		ok["bytes"] = new byte[] { 1 };
		ok["nested"] = new ValueSet();
		Assert.Equal(6, ok.Count);

		var any = new PropertySet();
		any["o"] = new object();
		Assert.Single(any);
	}

	[Fact]
	public void The_dictionary_members_behave()
	{
		var set = new PropertySet();
		set.Add("k", 1);
		Assert.Throws<ArgumentException>(() => set.Add("k", 2));
		Assert.Throws<ArgumentNullException>(() => set.Add(null!, 2));
		Assert.True(set.TryGetValue("k", out var value));
		Assert.Equal(1, value);
		Assert.False(set.TryGetValue("z", out _));
		Assert.Contains(new System.Collections.Generic.KeyValuePair<string, object>("k", 1), set);
		Assert.Equal(new[] { "k" }, set.Keys);
		Assert.False(set.Remove("z"));
	}
}

public sealed class ActivationArgsTests
{
	[Fact]
	public void LaunchActivatedEventArgs_is_an_ILaunchActivatedEventArgs()
	{
		ILaunchActivatedEventArgs args = new LaunchActivatedEventArgs("--x");
		Assert.Equal("--x", args.Arguments);
		Assert.Equal(ActivationKind.Launch, args.Kind);
		Assert.Equal(string.Empty, args.TileId);
	}

	[Fact]
	public void ProtocolActivatedEventArgs_carries_the_uri()
	{
		var uri = new Uri("myapp://open?id=3");
		IProtocolActivatedEventArgs args = new ProtocolActivatedEventArgs(uri);
		Assert.Equal(uri, args.Uri);
		Assert.Equal(ActivationKind.Protocol, args.Kind);
		Assert.Throws<ArgumentNullException>(() => new ProtocolActivatedEventArgs(null!));
	}

	[Fact]
	public void FileActivatedEventArgs_carries_the_files_and_verb()
	{
		var args = new FileActivatedEventArgs(Array.Empty<Windows.Storage.IStorageItem>(), "open");
		Assert.Empty(args.Files);
		Assert.Equal("open", args.Verb);
		Assert.Equal(ActivationKind.File, args.Kind);
	}
}

public sealed class AppInstanceTests : IDisposable
{
	readonly string _key = "test-" + Guid.NewGuid().ToString("N");

	public void Dispose()
	{
		var current = AppInstance.GetCurrent();
		current.UnregisterKey();
	}

	[Fact]
	public void GetCurrent_is_one_instance_for_this_process()
	{
		var current = AppInstance.GetCurrent();
		Assert.Same(current, AppInstance.GetCurrent());
		Assert.True(current.IsCurrent);
		Assert.Equal((uint)System.Diagnostics.Process.GetCurrentProcess().Id, current.ProcessId);
		Assert.Contains(current, AppInstance.GetInstances());
	}

	[Fact]
	public void GetActivatedEventArgs_is_a_launch_with_the_command_line()
	{
		var args = AppInstance.GetCurrent().GetActivatedEventArgs();
		Assert.Equal(ExtendedActivationKind.Launch, args.Kind);
		var launch = Assert.IsAssignableFrom<ILaunchActivatedEventArgs>(args.Data);
		Assert.Equal(ActivationKind.Launch, launch.Kind);
		Assert.NotNull(launch.Arguments);
	}

	[Fact]
	public void The_first_registration_owns_the_key_and_a_second_process_sees_another_instance()
	{
		var owner = AppInstance.FindOrRegisterForKey(_key);
		Assert.True(owner.IsCurrent);
		Assert.Equal(_key, owner.Key);
		Assert.Same(owner, AppInstance.FindOrRegisterForKey(_key));

		// A second process cannot open the lock the owner holds.
		var stem = Path.Combine(AppInstance.RegistryDirectory(), AppInstance.FileStem(_key));
		Assert.ThrowsAny<IOException>(() =>
			new FileStream(stem + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose());
		Assert.Equal(owner.ProcessId.ToString(), File.ReadAllText(stem + ".pid").Trim());
	}

	[Fact]
	public void A_key_held_by_a_lock_gives_a_non_current_instance_with_the_holders_process_id()
	{
		Directory.CreateDirectory(AppInstance.RegistryDirectory());
		var stem = Path.Combine(AppInstance.RegistryDirectory(), AppInstance.FileStem(_key));
		using (new FileStream(stem + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
		{
			File.WriteAllText(stem + ".pid", "4242");
			var other = AppInstance.FindOrRegisterForKey(_key);
			Assert.False(other.IsCurrent);
			Assert.Equal(_key, other.Key);
			Assert.Equal(4242u, other.ProcessId);
		}
		File.Delete(stem + ".pid");
		File.Delete(stem + ".lock");
	}

	[Fact]
	public void UnregisterKey_lets_the_key_be_taken_again()
	{
		var owner = AppInstance.FindOrRegisterForKey(_key);
		owner.UnregisterKey();
		var stem = Path.Combine(AppInstance.RegistryDirectory(), AppInstance.FileStem(_key));
		new FileStream(stem + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None).Dispose();
		Assert.False(File.Exists(stem + ".pid"));
	}

	[Fact]
	public async Task Redirected_launch_and_protocol_activations_raise_Activated_in_the_owner()
	{
		var owner = AppInstance.FindOrRegisterForKey(_key);
		var received = new System.Collections.Concurrent.BlockingCollection<AppActivationArguments>();
		owner.Activated += (_, args) => received.Add(args);
		var second = new AppInstance(_key, 1, false);

		var launch = new AppActivationArguments(ExtendedActivationKind.Launch, new LaunchActivatedEventArgs("--open a.txt"));
		await second.RedirectActivationToAsync(launch).AsTask();
		var protocol = new AppActivationArguments(ExtendedActivationKind.Protocol,
			new ProtocolActivatedEventArgs(new Uri("myapp://go/1")));
		await second.RedirectActivationToAsync(protocol).AsTask();

		Assert.True(received.TryTake(out var first, 10000));
		Assert.Equal(ExtendedActivationKind.Launch, first.Kind);
		Assert.Equal("--open a.txt", ((ILaunchActivatedEventArgs)first.Data).Arguments);
		Assert.True(received.TryTake(out var next, 10000));
		Assert.Equal(ExtendedActivationKind.Protocol, next.Kind);
		Assert.Equal(new Uri("myapp://go/1"), ((IProtocolActivatedEventArgs)next.Data).Uri);
	}

	[Fact]
	public async Task Redirecting_an_unsupported_kind_fails()
	{
		var second = new AppInstance(_key, 1, false);
		var args = new AppActivationArguments(ExtendedActivationKind.File, new object());
		await Assert.ThrowsAsync<NotSupportedException>(() => second.RedirectActivationToAsync(args).AsTask());
	}

	[Fact]
	public void Restart_reports_Other_and_Registering_an_empty_key_is_rejected()
	{
		Assert.Equal(Windows.ApplicationModel.Core.AppRestartFailureReason.Other, AppInstance.Restart("x"));
		Assert.Throws<ArgumentException>(() => AppInstance.FindOrRegisterForKey(""));
	}
}

public sealed class GlobalizationAndDeferralTests : IDisposable
{
	public void Dispose()
	{
		Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = string.Empty;
	}

	[Fact]
	public void A_deferral_completes_once()
	{
		int calls = 0;
		var deferral = new Windows.Foundation.Deferral(() => calls++);
		deferral.Complete();
		deferral.Complete();
		deferral.Dispose();
		Assert.Equal(1, calls);
		Assert.Throws<ArgumentNullException>(() => new Windows.Foundation.Deferral(null!));
	}

	[Fact]
	public void The_calendar_and_clock_identifiers_have_the_WinRT_names()
	{
		Assert.Equal("GregorianCalendar", Windows.Globalization.CalendarIdentifiers.Gregorian);
		Assert.Equal("UmAlQuraCalendar", Windows.Globalization.CalendarIdentifiers.UmAlQura);
		Assert.Equal("24HourClock", Windows.Globalization.ClockIdentifiers.TwentyFourHour);
		Assert.Equal("12HourClock", Windows.Globalization.ClockIdentifiers.TwelveHour);
	}

	[Theory]
	[InlineData("en-US", true)]
	[InlineData("zh-Hant-TW", true)]
	[InlineData("de-DE-u-co-phonebk", true)]
	[InlineData("", false)]
	[InlineData("english", false)]
	[InlineData("e", false)]
	public void IsWellFormed_checks_the_tag_syntax(string tag, bool expected)
	{
		Assert.Equal(expected, Windows.Globalization.Language.IsWellFormed(tag));
	}

	[Fact]
	public void A_language_describes_itself()
	{
		var german = new Windows.Globalization.Language("de-DE");
		Assert.Equal("de-DE", german.LanguageTag);
		Assert.Equal("Latn", german.Script);
		Assert.Equal(Windows.Globalization.LanguageLayoutDirection.Ltr, german.LayoutDirection);
		Assert.Equal("Deutsch (Deutschland)", german.NativeName);
		Assert.Equal("DEU", german.AbbreviatedName);
		Assert.Equal(Windows.Globalization.LanguageLayoutDirection.Rtl,
			new Windows.Globalization.Language("ar-SA").LayoutDirection);
		Assert.Equal("Hant", new Windows.Globalization.Language("zh-TW").Script);
		Assert.Equal("Hans", new Windows.Globalization.Language("zh-CN").Script);
		Assert.Equal("Hant", new Windows.Globalization.Language("zh-Hant-HK").Script);
		Assert.Throws<ArgumentException>(() => new Windows.Globalization.Language("not a tag"));
	}

	[Fact]
	public void Extension_subtags_follow_their_singleton()
	{
		var language = new Windows.Globalization.Language("de-DE-u-co-phonebk-x-private");
		Assert.Equal(new[] { "co", "phonebk" }, language.GetExtensionSubtags("u"));
		Assert.Empty(language.GetExtensionSubtags("t"));
		Assert.False(Windows.Globalization.Language.TrySetInputMethodLanguageTag("de-DE"));
	}

	[Fact]
	public void The_primary_language_override_comes_first()
	{
		Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = "fr-CA";
		Assert.Equal("fr-CA", Windows.Globalization.ApplicationLanguages.Languages[0]);
		Assert.Equal(Windows.Globalization.ApplicationLanguages.Languages,
			Windows.Globalization.ApplicationLanguages.ManifestLanguages);
		Assert.Throws<ArgumentException>(() => Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = "??");
		Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = string.Empty;
		Assert.NotEmpty(Windows.Globalization.ApplicationLanguages.Languages);
	}
}
