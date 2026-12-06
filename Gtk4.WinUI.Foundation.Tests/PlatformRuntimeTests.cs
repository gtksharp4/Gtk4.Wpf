using System;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.Windows.ApplicationModel.DynamicDependency;
using Microsoft.Windows.ApplicationModel.WindowsAppRuntime;
using Microsoft.Windows.Management.Deployment;
using Microsoft.Windows.Media.Capture;
using Microsoft.Windows.PushNotifications;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>The Windows App Runtime, dynamic dependency, deployment, push and camera types on a platform without them.</summary>
public sealed class PlatformRuntimeTests
{
	const int NotSupported = unchecked((int)0x80070032);

	static T Wait<T>(IAsyncOperationWithProgress<T, PackageDeploymentProgress> operation)
	{
		var done = new TaskCompletionSource<bool>();
		operation.Completed = (_, _) => done.TrySetResult(true);
		Assert.True(done.Task.Wait(TimeSpan.FromSeconds(30)));
		return operation.GetResults();
	}

	[Fact]
	public void The_runtime_reports_the_release_the_layer_implements()
	{
		Assert.Equal(2, ReleaseInfo.Major);
		Assert.Equal(7, ReleaseInfo.Minor);
		Assert.Equal(0, ReleaseInfo.Patch);
		Assert.Equal(string.Empty, ReleaseInfo.VersionTag);
		Assert.Equal("2.7.0", ReleaseInfo.AsString);
		Assert.Equal("2.7.0.0", RuntimeInfo.AsString);
		var version = RuntimeInfo.Version;
		Assert.Equal((2, 7, 0, 0), (version.Major, version.Minor, version.Build, version.Revision));
		Assert.Equal(0x00020007u, ReleaseInfo.MajorMinor);
	}

	[Fact]
	public void The_bootstrapper_succeeds_without_loading_anything()
	{
		Bootstrap.Initialize(ReleaseInfo.MajorMinor);
		Bootstrap.Initialize(ReleaseInfo.MajorMinor, string.Empty, new Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion(2, 7),
			Bootstrap.InitializeOptions.OnNoMatch_ShowUI | Bootstrap.InitializeOptions.OnPackageIdentity_NOOP);
		Assert.True(Bootstrap.TryInitialize(ReleaseInfo.MajorMinor, out int hresult));
		Assert.Equal(0, hresult);
		hresult = -1;
		Assert.True(Bootstrap.TryInitialize(ReleaseInfo.MajorMinor, string.Empty,
			new Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion(2, 7, 0, 0),
			Bootstrap.InitializeOptions.None, out hresult));
		Assert.Equal(0, hresult);
		Bootstrap.Shutdown();
	}

	[Fact]
	public void The_dynamic_dependency_version_packs_into_64_bits()
	{
		var version = new Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion(2, 7, 1, 9);
		Assert.Equal(0x0002000700010009ul, version.ToVersion());
		Assert.Equal("2.7.1.9", version.ToString());
		var back = new Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion(version.ToVersion());
		Assert.Equal((2, 7, 1, 9), (back.Major, back.Minor, back.Build, back.Revision));
		Assert.Equal(0x0003000000000000ul,
			new Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion(3).ToVersion());
	}

	[Fact]
	public void A_package_dependency_cannot_be_created_without_a_package_manager()
	{
		var minimum = new global::Windows.ApplicationModel.PackageVersion(1, 0, 0, 0);
		var error = Assert.Throws<COMException>(() => PackageDependency.Create("Family_8wekyb3d8bbwe", minimum));
		Assert.Equal(NotSupported, error.HResult);
		Assert.Throws<COMException>(() =>
			PackageDependency.Create("Family_8wekyb3d8bbwe", minimum, new CreatePackageDependencyOptions()));
		Assert.Throws<COMException>(() =>
			PackageDependency.CreateForSystem("Family_8wekyb3d8bbwe", minimum, new CreatePackageDependencyOptions()));
		Assert.Throws<COMException>(() => PackageDependency.GetFromId("id"));
		Assert.Equal(0u, PackageDependency.GenerationId);
		Assert.Equal(0u, PackageDependency.PackageGraphRevisionId);
		Assert.Equal(0, PackageDependencyRank.Default);
		Assert.Equal(PackageDependencyRank.Default, new AddPackageDependencyOptions().Rank);
		Assert.Equal(PackageDependencyLifetimeArtifactKind.Process, new CreatePackageDependencyOptions().LifetimeArtifactKind);
	}

	[Fact]
	public void Compatibility_options_are_recorded_by_apply()
	{
		var options = new RuntimeCompatibilityOptions();
		options.DisabledChanges.Add(RuntimeCompatibilityChange.Xaml_FasterResourceDictionary);
		options.PatchLevel1 = new WindowsAppRuntimeVersion(2, 7, 0);
		options.Apply();
		var current = RuntimeCompatibilityOptions.Current!;
		Assert.Equal(new[] { RuntimeCompatibilityChange.Xaml_FasterResourceDictionary }, current.DisabledChanges.ToArray());
		Assert.Equal(7u, current.PatchLevel1.Minor);
		options.DisabledChanges.Clear();
		Assert.Single(current.DisabledChanges);
		Assert.Equal(62440888, (int)RuntimeCompatibilityChange.WindowsML_ComRundownFix);
	}

	[Fact]
	public void The_app_language_override_is_shared_with_the_Windows_class()
	{
		string before = global::Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride;
		try
		{
			Microsoft.Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = "fr-CA";
			Assert.Equal("fr-CA", global::Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride);
			Assert.Equal("fr-CA", Microsoft.Windows.Globalization.ApplicationLanguages.Languages[0]);
			global::Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = "de-DE";
			Assert.Equal("de-DE", Microsoft.Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride);
			Assert.NotEmpty(Microsoft.Windows.Globalization.ApplicationLanguages.ManifestLanguages);
		}
		finally
		{
			global::Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = before;
		}
	}

	[Fact]
	public void The_deployment_manager_reports_no_feature_and_no_package()
	{
		var manager = PackageDeploymentManager.GetDefault();
		Assert.Same(manager, PackageDeploymentManager.GetDefault());
		foreach (var feature in Enum.GetValues(typeof(PackageDeploymentFeature)).Cast<PackageDeploymentFeature>())
			Assert.False(PackageDeploymentManager.IsPackageDeploymentFeatureSupported(feature));
		Assert.False(manager.IsPackageReady("Family_8wekyb3d8bbwe"));
		Assert.False(manager.IsPackageReadyByUri(new Uri("https://example.test/a.msix")));
		Assert.False(manager.IsPackageProvisioned("Family_8wekyb3d8bbwe"));
		Assert.False(manager.IsPackageRegistrationPending("Family_8wekyb3d8bbwe"));
		Assert.Equal(PackageReadyOrNewerAvailableStatus.NotReady, manager.IsPackageReadyOrNewerAvailable("Family_8wekyb3d8bbwe"));
		Assert.Throws<ArgumentNullException>(() => manager.IsPackageReady(null!));
		var set = new PackageSet { Id = "set" };
		set.Items.Add(new PackageSetItem { Id = "one", PackageFamilyName = "Family_8wekyb3d8bbwe" });
		Assert.False(manager.IsPackageSetReady(set));
		Assert.True(manager.IsPackageSetReady(new PackageSet()));
	}

	[Fact]
	public void A_deployment_operation_completes_with_the_not_supported_failure()
	{
		var manager = PackageDeploymentManager.GetDefault();
		var progress = new System.Collections.Generic.List<PackageDeploymentProgress>();
		var operation = manager.AddPackageAsync("Family_8wekyb3d8bbwe", new AddPackageOptions());
		operation.Progress = (_, p) => progress.Add(p);
		var result = Wait(operation);
		Assert.Equal(PackageDeploymentStatus.CompletedFailure, result.Status);
		Assert.Equal(NotSupported, result.ExtendedError.HResult);
		Assert.Equal(NotSupported, result.Error.HResult);
		Assert.Contains("package manager", result.ErrorText);
		Assert.NotEqual(Guid.Empty, result.ActivityId);

		foreach (var run in new Func<IAsyncOperationWithProgress<PackageDeploymentResult, PackageDeploymentProgress>>[]
		{
			() => manager.StagePackageAsync("p", new StagePackageOptions()),
			() => manager.RegisterPackageByUriAsync(new Uri("https://example.test/a.msix"), new RegisterPackageOptions()),
			() => manager.RemovePackageByFamilyNameAsync("p", new RemovePackageOptions()),
			() => manager.ResetPackageAsync("p"),
			() => manager.RepairPackageAsync("p"),
			() => manager.ProvisionPackageAsync("p", new ProvisionPackageOptions()),
			() => manager.DeprovisionPackageAsync("p"),
			() => manager.EnsurePackageReadyAsync("p", new EnsureReadyOptions()),
		})
			Assert.Equal(PackageDeploymentStatus.CompletedFailure, Wait(run()).Status);
	}

	[Fact]
	public void An_empty_package_set_has_nothing_to_deploy_and_a_full_one_fails()
	{
		var manager = PackageDeploymentManager.GetDefault();
		Assert.Equal(PackageDeploymentStatus.CompletedSuccess,
			Wait(manager.AddPackageSetAsync(new PackageSet(), new AddPackageOptions())).Status);
		var set = new PackageSet();
		set.Items.Add(new PackageSetItem { Id = "one" });
		Assert.Equal(PackageDeploymentStatus.CompletedFailure, Wait(manager.AddPackageSetAsync(set, new AddPackageOptions())).Status);
		Assert.Throws<ArgumentNullException>(() => manager.AddPackageSetAsync(null!, new AddPackageOptions()));
	}

	[Fact]
	public void The_runtime_manager_adds_an_empty_set_and_fails_for_packages()
	{
		var manager = PackageRuntimeManager.GetDefault();
		var empty = new PackageSet { Id = "empty" };
		var disposition = manager.AddPackageSet(empty);
		Assert.Equal("empty", disposition.PackageSetId);
		Assert.Empty(disposition.PackageSetItemRuntimeDispositions);
		manager.RemovePackageSet(disposition);
		var set = new PackageSet { Id = "full" };
		set.Items.Add(new PackageSetItem { Id = "one", PackageFamilyName = "Family_8wekyb3d8bbwe" });
		Assert.Equal(NotSupported, Assert.Throws<COMException>(() => manager.AddPackageSet(set)).HResult);
	}

	[Fact]
	public void Package_volumes_are_absent_and_validators_reject_what_they_cannot_read()
	{
		Assert.Empty(PackageVolume.FindPackageVolumes());
		Assert.Null(PackageVolume.FindPackageVolumeByName("C:"));
		Assert.False(PackageVolume.IsFeatureSupported(PackageVolumeFeature.GetDefault));
		Assert.Throws<COMException>(() => PackageVolume.GetDefault());
		var add = PackageVolume.AddAsync("C:\\WindowsApps");
		Assert.True(SpinWait.SpinUntil(() => add.Status != AsyncStatus.Started, TimeSpan.FromSeconds(30)));
		Assert.Equal(AsyncStatus.Error, add.Status);

		var family = new PackageFamilyNameValidator("Family_8wekyb3d8bbwe");
		Assert.False(family.IsPackageValid(new object()));
		Assert.False(new PackageMinimumVersionValidator(new global::Windows.ApplicationModel.PackageVersion(1, 0, 0, 0))
			.IsPackageValid(new object()));
		Assert.False(new PackageCertificateEkuValidator("1.2.3").IsPackageValid(new object()));
		Assert.Throws<ArgumentNullException>(() => family.IsPackageValid(null!));
		Assert.Throws<ArgumentException>(() => new PackageFamilyNameValidator(string.Empty));
	}

	[Fact]
	public void A_validation_handler_cancels_the_packages_its_validator_rejects()
	{
		var options = new AddPackageOptions();
		var uri = new Uri("https://example.test/a.msix");
		var source = options.GetValidationEventSourceForUri(uri);
		Assert.Same(source, options.GetValidationEventSourceForUri(uri));
		Assert.Same(source, options.PackageValidators[uri]);
		source.ValidationRequested += new PackageValidationHandler(new PackageFamilyNameValidator("f")).Handler;
		var args = new PackageValidationEventArgs(uri, new object());
		source.Raise(args);
		Assert.True(args.Cancel);
		Assert.Equal(uri, args.PackageUri);
		var deferral = args.GetDeferral();
		Assert.Equal(1, args.PendingDeferrals);
		deferral.Complete();
		Assert.Equal(0, args.PendingDeferrals);
		Assert.False(options.IsPackageValidationSupported);
	}

	[Fact]
	public async Task Push_notifications_are_not_supported()
	{
		Assert.False(PushNotificationManager.IsSupported());
		var manager = PushNotificationManager.Default;
		Assert.Same(manager, PushNotificationManager.Default);
		Assert.Equal(NotSupported, Assert.Throws<COMException>(() => manager.Register()).HResult);
		manager.Unregister();
		manager.UnregisterAll();
		int received = 0;
		manager.PushReceived += (_, _) => received++;
		var operation = manager.CreateChannelAsync(Guid.NewGuid());
		var done = new TaskCompletionSource<bool>();
		operation.Completed = (_, _) => done.TrySetResult(true);
		await done.Task.WaitAsync(TimeSpan.FromSeconds(30));
		var result = operation.GetResults();
		Assert.Equal(PushNotificationChannelStatus.CompletedFailure, result.Status);
		Assert.Null(result.Channel);
		Assert.Equal(NotSupported, result.ExtendedError.HResult);
		Assert.Equal(0, received);
	}

	[Fact]
	public async Task The_camera_capture_dialog_answers_like_a_cancelled_capture()
	{
		var camera = new CameraCaptureUI(new WindowId(1));
		Assert.True(camera.PhotoSettings.AllowCropping);
		Assert.Equal(CameraCaptureUIPhotoFormat.Jpeg, camera.PhotoSettings.Format);
		Assert.Equal(CameraCaptureUIVideoFormat.Mp4, camera.VideoSettings.Format);
		Assert.Equal(CameraCaptureUIMaxVideoResolution.HighestAvailable, camera.VideoSettings.MaxResolution);
		camera.VideoSettings.MaxDurationInSeconds = 5;
		Assert.Null(await camera.CaptureFileAsync(CameraCaptureUIMode.Photo).AsTask());
		Assert.Null(await camera.CaptureFileAsync(CameraCaptureUIMode.PhotoOrVideo).AsTask());
	}
}
