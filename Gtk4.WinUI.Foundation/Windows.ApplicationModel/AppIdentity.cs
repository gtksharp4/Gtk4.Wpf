using System;
using RuntimeInformation = System.Runtime.InteropServices.RuntimeInformation;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Windows.ApplicationModel;

/// <summary>
/// The identity this layer gives an app that has no MSIX package: derived from the entry assembly, and stable
/// across runs, because the per-user data folders are keyed by it. Tests replace it with <see cref="Override"/>.
/// </summary>
sealed class AppIdentity
{
	const string Alphabet = "0123456789abcdefghjkmnpqrstvwxyz";

	static AppIdentity? _override;
	static AppIdentity? _default;

	public AppIdentity(string name, string publisher, Version version, string displayName, string publisherDisplayName)
	{
		Name = name;
		Publisher = publisher;
		Version = version;
		DisplayName = displayName;
		PublisherDisplayName = publisherDisplayName;
		PublisherId = ComputePublisherId(publisher);
		FamilyName = Name + "_" + PublisherId;
		FullName = $"{Name}_{version}_{Architecture}__{PublisherId}";
	}

	/// <summary>What the package manifest next to the app declared (null when there is none).</summary>
	public AppManifest? Manifest { get; internal set; }

	public static AppIdentity Current => _override ?? (_default ??= FromAssembly(Assembly.GetEntryAssembly()));

	public string Name { get; }

	public string Publisher { get; }

	public string PublisherId { get; }

	public string PublisherDisplayName { get; }

	public string DisplayName { get; }

	public Version Version { get; }

	public string FamilyName { get; }

	public string FullName { get; }

	public static string Architecture =>
		RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();

	internal static void Override(AppIdentity? identity) => _override = identity;

	/// <summary>The publisher hash Windows puts in package family names: base 32 of 8 bytes of SHA-256.</summary>
	internal static string ComputePublisherId(string publisher)
	{
		byte[] hash;
		using (var sha = SHA256.Create())
			hash = sha.ComputeHash(Encoding.Unicode.GetBytes(publisher));
		var bits = new StringBuilder();
		foreach (var b in hash.Take(8))
			bits.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
		bits.Append('0');
		var id = new StringBuilder();
		for (int i = 0; i < 65; i += 5)
			id.Append(Alphabet[Convert.ToInt32(bits.ToString(i, 5), 2)]);
		return id.ToString();
	}

	static AppIdentity FromAssembly(Assembly? assembly)
	{
		var manifest = AppManifest.Load(AppContext.BaseDirectory);
		var identity = FromAssemblyCore(assembly, manifest);
		identity.Manifest = manifest;
		return identity;
	}

	static AppIdentity FromAssemblyCore(Assembly? assembly, AppManifest? manifest)
	{
		var name = assembly?.GetName().Name ?? "Gtk4.WinUI.App";
		var invalid = Path.GetInvalidFileNameChars();
		name = new string(name.Select(c => invalid.Contains(c) || c == ' ' ? '_' : c).ToArray());
		var company = assembly?.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company;
		var title = assembly?.GetCustomAttribute<AssemblyProductAttribute>()?.Product
			?? assembly?.GetCustomAttribute<AssemblyTitleAttribute>()?.Title ?? name;
		var version = assembly?.GetName().Version ?? new Version(1, 0, 0, 0);
		var publisherName = string.IsNullOrEmpty(company) ? "Gtk4.WinUI" : company!;
		if (manifest != null)
		{
			return new AppIdentity(manifest.IdentityName ?? name, manifest.IdentityPublisher ?? "CN=" + publisherName,
				Normalize(manifest.IdentityVersion ?? version), manifest.DisplayName ?? title,
				manifest.PublisherDisplayName ?? publisherName);
		}
		return new AppIdentity(name, "CN=" + publisherName, Normalize(version), title, publisherName);
	}

	static Version Normalize(Version v) =>
		new Version(Math.Max(v.Major, 0), Math.Max(v.Minor, 0), Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
}
