using System;
using System.IO;
using Windows.ApplicationModel;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class AppManifestTests : IDisposable
{
	const string Manifest = @"<?xml version=""1.0"" encoding=""utf-8""?>
<Package xmlns=""http://schemas.microsoft.com/appx/manifest/foundation/windows10""
         xmlns:uap=""http://schemas.microsoft.com/appx/manifest/uap/windows10"">
  <Identity Name=""Contoso.Notes"" Publisher=""CN=Contoso"" Version=""2.3.4.5"" />
  <Properties>
    <DisplayName>Contoso Notes</DisplayName>
    <PublisherDisplayName>Contoso Ltd</PublisherDisplayName>
    <Logo>Assets\StoreLogo.png</Logo>
  </Properties>
  <Applications>
    <Application Id=""App"" Executable=""$targetnametoken$.exe"" EntryPoint=""Notes.App"">
      <uap:VisualElements DisplayName=""ms-resource:AppName"" Description=""Takes notes""
                          Square44x44Logo=""Assets\Square44x44Logo.png"" />
    </Application>
  </Applications>
</Package>";

	readonly string _root = Path.Combine(Path.GetTempPath(), "gtk4uwp-manifest-" + Guid.NewGuid().ToString("N"));

	public AppManifestTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "Assets"));
		File.WriteAllText(Path.Combine(_root, "Package.appxmanifest"), Manifest);
	}

	public void Dispose()
	{
		AppIdentity.Override(null);
		Directory.Delete(_root, true);
	}

	[Fact]
	public void Load_reads_identity_names_and_logos_and_skips_resource_references()
	{
		var manifest = AppManifest.Load(_root)!;
		Assert.Equal("Contoso.Notes", manifest.IdentityName);
		Assert.Equal("CN=Contoso", manifest.IdentityPublisher);
		Assert.Equal(new Version(2, 3, 4, 5), manifest.IdentityVersion);
		Assert.Equal("Contoso Notes", manifest.DisplayName);
		Assert.Equal("Contoso Ltd", manifest.PublisherDisplayName);
		Assert.Equal("Takes notes", manifest.Description);
		Assert.Equal(@"Assets\StoreLogo.png", manifest.Logo);
	}

	[Fact]
	public void Load_reads_protocol_schemes_and_file_types_as_lower_case()
	{
		File.WriteAllText(Path.Combine(_root, "Package.appxmanifest"), """
			<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
			         xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10">
			  <Applications><Application Id="App"><Extensions>
			    <uap:Extension Category="windows.protocol"><uap:Protocol Name="Contoso-Notes" /></uap:Extension>
			    <uap:Extension Category="windows.fileTypeAssociation"><uap:FileTypeAssociation Name="n">
			      <uap:SupportedFileTypes><uap:FileType>.Note</uap:FileType><uap:FileType>md</uap:FileType></uap:SupportedFileTypes>
			    </uap:FileTypeAssociation></uap:Extension>
			  </Extensions></Application></Applications>
			</Package>
			""");
		var manifest = AppManifest.Load(_root)!;
		Assert.Equal(new[] { "contoso-notes" }, manifest.ProtocolSchemes);
		Assert.Equal(new[] { ".note", ".md" }, manifest.FileTypes);
		Assert.Empty(AppManifest.Load(Path.Combine(_root, "Assets")) is { } m ? m.ProtocolSchemes : Array.Empty<string>());
	}

	[Fact]
	public void Load_is_null_without_a_manifest_or_with_a_malformed_one()
	{
		Assert.Null(AppManifest.Load(Path.Combine(_root, "Assets")));
		File.WriteAllText(Path.Combine(_root, "Package.appxmanifest"), "<Package><Identity");
		Assert.Null(AppManifest.Load(_root));
	}

	[Fact]
	public void ResolveAsset_finds_the_file_or_its_scaled_variant()
	{
		File.WriteAllText(Path.Combine(_root, "Assets", "StoreLogo.png"), "x");
		File.WriteAllText(Path.Combine(_root, "Assets", "Square44x44Logo.scale-100.png"), "x");
		File.WriteAllText(Path.Combine(_root, "Assets", "Square44x44Logo.scale-200.png"), "x");
		File.WriteAllText(Path.Combine(_root, "Assets", "Square44x44Logo.targetsize-24_altform-unplated.png"), "x");
		var manifest = AppManifest.Load(_root)!;
		Assert.Equal(Path.Combine(_root, "Assets", "StoreLogo.png"), manifest.ResolveAsset(manifest.Logo));
		Assert.Equal(Path.Combine(_root, "Assets", "Square44x44Logo.scale-200.png"),
			manifest.ResolveAsset(manifest.Square44x44Logo));
		Assert.Null(manifest.ResolveAsset(@"Assets\Missing.png"));
		Assert.Null(manifest.ResolveAsset(null));
	}

	[Fact]
	public void Package_exposes_the_manifest_description_and_logo()
	{
		File.WriteAllText(Path.Combine(_root, "Assets", "StoreLogo.png"), "x");
		var identity = new AppIdentity("Contoso.Notes", "CN=Contoso", new Version(2, 3, 4, 5), "Contoso Notes",
			"Contoso Ltd");
		identity.Manifest = AppManifest.Load(_root);
		AppIdentity.Override(identity);
		var package = Package.Current;
		Assert.Equal("Takes notes", package.Description);
		Assert.Equal("Contoso Notes", package.DisplayName);
		Assert.Equal(new Uri(Path.Combine(_root, "Assets", "StoreLogo.png")), package.Logo);
		Assert.StartsWith("Contoso.Notes_", package.Id.FamilyName);
	}

	[Fact]
	public void Package_Logo_without_a_manifest_is_about_blank()
	{
		AppIdentity.Override(new AppIdentity("A", "CN=A", new Version(1, 0, 0, 0), "A", "A"));
		Assert.Equal("about:blank", Package.Current.Logo.OriginalString);
	}
}
