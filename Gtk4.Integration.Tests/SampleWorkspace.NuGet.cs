using System;
using System.IO;

namespace Gtk4.Integration.Tests;

sealed partial class SampleWorkspace
{
	/// <summary>A private global-packages folder: the build never touches (or is broken by) the developer's shared one.</summary>
	public string PackagesRoot => Path.Combine(Root, ".nuget-packages");

	/// <summary>
	/// A nuget.config resolving the layer's packages from the repo feed, the vendored GtkSharp 4 binding (not on
	/// nuget.org) and, as a read-only source, the host's global packages (third-party packages, offline-friendly).
	/// </summary>
	void WriteNuGetConfig(string packagesDir)
	{
		string? repo = Path.GetDirectoryName(packagesDir);
		string vendoredDir = repo == null ? "" : Path.Combine(repo, "build", "gtksharp4-packages");
		string? vendored = Directory.Exists(vendoredDir) ? vendoredDir : null;
		string hostPackages = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
			?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
		bool hostFeed = Directory.Exists(hostPackages);
		File.WriteAllText(Path.Combine(Root, "nuget.config"),
			"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
			"<configuration>\n" +
			"  <packageSources>\n" +
			"    <clear />\n" +
			$"    <add key=\"LocalGtkForms\" value=\"{packagesDir}\" />\n" +
			(vendored == null ? "" : $"    <add key=\"GtkSharp4Vendored\" value=\"{vendored}\" />\n") +
			(hostFeed ? $"    <add key=\"HostPackages\" value=\"{hostPackages}\" />\n" : "") +
			"    <add key=\"nuget.org\" value=\"https://api.nuget.org/v3/index.json\" protocolVersion=\"3\" />\n" +
			"  </packageSources>\n" +
			"  <packageSourceMapping>\n" +
			"    <packageSource key=\"LocalGtkForms\"><package pattern=\"Gtk4.*\" /></packageSource>\n" +
			(vendored == null ? "" : "    <packageSource key=\"GtkSharp4Vendored\"><package pattern=\"*Sharp4\" /></packageSource>\n") +
			(hostFeed ? "    <packageSource key=\"HostPackages\"><package pattern=\"*\" /></packageSource>\n" : "") +
			"    <packageSource key=\"nuget.org\"><package pattern=\"*\" /></packageSource>\n" +
			"  </packageSourceMapping>\n" +
			"</configuration>\n");
	}
}
