using System;
using System.Collections.Generic;
using System.IO;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.Core;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>Protocol and file activation decided by the manifest, and <c>CoreApplication.Run</c>.</summary>
public sealed class ManifestActivationTests : GtkTestBase
{
	const string Manifest = """
		<?xml version="1.0" encoding="utf-8"?>
		<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
		         xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10" IgnorableNamespaces="uap">
		  <Identity Name="Contoso.Demo" Publisher="CN=Contoso" Version="1.0.0.0" />
		  <Applications>
		    <Application Id="App" Executable="x.exe" EntryPoint="Demo.App">
		      <Extensions>
		        <uap:Extension Category="windows.protocol"><uap:Protocol Name="Contoso-Demo" /></uap:Extension>
		        <uap:Extension Category="windows.fileTypeAssociation">
		          <uap:FileTypeAssociation Name="docs">
		            <uap:SupportedFileTypes><uap:FileType>.Demo</uap:FileType><uap:FileType>.txt</uap:FileType></uap:SupportedFileTypes>
		          </uap:FileTypeAssociation>
		        </uap:Extension>
		      </Extensions>
		    </Application>
		  </Applications>
		</Package>
		""";

	static string WriteManifest(string xml)
	{
		string dir = Path.Combine(Path.GetTempPath(), "gtk4-uwp-manifest-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		File.WriteAllText(Path.Combine(dir, "Package.appxmanifest"), xml);
		return dir;
	}

	static ActivationApp Start(string[] command, string manifestDirectory)
	{
		Application.CommandLineOverride = command;
		Application.ManifestDirectoryOverride = manifestDirectory;
		try
		{
			ActivationApp? app = null;
			Application.Start(p => app = new ActivationApp { Activated = a => ActivationApp.CloseWindow() });
			return app!;
		}
		finally
		{
			Application.CommandLineOverride = null;
			Application.ManifestDirectoryOverride = null;
		}
	}

	[Fact]
	public void Only_a_declared_scheme_is_a_protocol_activation()
	{
		string dir = WriteManifest(Manifest);
		try
		{
			var manifest = Windows.ApplicationModel.AppManifest.Load(dir);
			Assert.NotNull(manifest);
			Assert.Equal(ActivationKind.Protocol,
				ActivationArguments.Classify(new[] { "contoso-demo://open?id=1" }, manifest, out var uri, out _));
			Assert.Equal("contoso-demo", uri!.Scheme);
			Assert.Equal(ActivationKind.Launch,
				ActivationArguments.Classify(new[] { "other://open" }, manifest, out _, out _));
			// Without a manifest every scheme counts, as before.
			Assert.Equal(ActivationKind.Protocol,
				ActivationArguments.Classify(new[] { "other://open" }, null, out _, out _));
		}
		finally
		{
			Directory.Delete(dir, true);
		}
	}

	[Fact]
	public void Only_declared_file_types_are_a_file_activation()
	{
		string dir = WriteManifest(Manifest);
		string good = Path.Combine(dir, "a.DEMO"), other = Path.Combine(dir, "b.bin");
		File.WriteAllText(good, "x");
		File.WriteAllText(other, "x");
		try
		{
			var manifest = Windows.ApplicationModel.AppManifest.Load(dir);
			Assert.Equal(ActivationKind.File, ActivationArguments.Classify(new[] { good }, manifest, out _, out var files));
			Assert.Single(files!);
			Assert.Equal(ActivationKind.Launch, ActivationArguments.Classify(new[] { other }, manifest, out _, out _));
			// One undeclared file in the set keeps the whole command line a launch.
			Assert.Equal(ActivationKind.Launch, ActivationArguments.Classify(new[] { good, other }, manifest, out _, out _));
			Assert.Equal(ActivationKind.File, ActivationArguments.Classify(new[] { other }, null, out _, out _));
		}
		finally
		{
			Directory.Delete(dir, true);
		}
	}

	[Fact]
	public void An_undeclared_protocol_reaches_OnLaunched_with_the_manifest_and_OnActivated_without()
	{
		string dir = WriteManifest(Manifest);
		string empty = WriteManifest("<Package xmlns=\"http://schemas.microsoft.com/appx/manifest/foundation/windows10\" />");
		try
		{
			Run(() =>
			{
				Assert.Equal(new[] { "activated Protocol" }, Start(new[] { "contoso-demo:x" }, dir).Log);
				Assert.Equal(new[] { "launched" }, Start(new[] { "other:x" }, dir).Log);
				// A manifest that declares no extension routes nothing to the activation handlers.
				Assert.Equal(new[] { "launched" }, Start(new[] { "contoso-demo:x" }, empty).Log);
			});
		}
		finally
		{
			Directory.Delete(dir, true);
			Directory.Delete(empty, true);
		}
	}

	sealed class View : IFrameworkView
	{
		public List<string> Log { get; } = new List<string>();

		CoreWindow? _window;

		public void Initialize(CoreApplicationView applicationView)
		{
			Log.Add("Initialize " + applicationView.IsMain);
			// As the CoreApp templates do: the window is activated from the view's Activated event.
			applicationView.Activated += (s, e) =>
			{
				Log.Add("Activated");
				_window!.Activate();
			};
		}

		public void SetWindow(CoreWindow window)
		{
			Log.Add("SetWindow");
			_ = window.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => Window.Current.Close());
			Window.Current.NoActivate = true;
			_window = window;
		}

		public void Load(string entryPoint) => Log.Add("Load " + entryPoint.Length);

		public void Run()
		{
			Log.Add("Run");
			CoreWindow.GetForCurrentThread()!.Dispatcher.ProcessEvents(CoreProcessEventsOption.ProcessUntilQuit);
			Log.Add("Run ended");
		}

		public void Uninitialize() => Log.Add("Uninitialize");
	}

	sealed class Source : IFrameworkViewSource
	{
		public View Created { get; } = new View();

		public IFrameworkView CreateView() => Created;
	}

	[Fact]
	public void CoreApplication_Run_drives_the_view_provider_until_its_window_closes()
	{
		Run(() =>
		{
			var source = new Source();
			CoreApplication.Run(source);
			Assert.Equal(new[] { "Initialize True", "SetWindow", "Load 0", "Activated", "Run", "Run ended", "Uninitialize" },
				source.Created.Log);
		});
	}

	[Fact]
	public void CoreApplication_Run_rejects_a_null_source()
	{
		Assert.Throws<ArgumentNullException>(() => CoreApplication.Run(null!));
	}
}
