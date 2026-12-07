using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>Loads our assemblies and the real UWP projection as metadata, side by side.</summary>
sealed class Reference : IDisposable
{
	public MetadataLoadContext Our { get; }

	public MetadataLoadContext Real { get; }

	public IReadOnlyList<Assembly> RealAssemblies { get; }

	readonly Dictionary<string, Type?> _realTypes = new(StringComparer.Ordinal);

	public MetadataLoadContext RealWinUI2 { get; }

	IReadOnlyList<Assembly>? _winui2;

	public Reference()
	{
		string runtime = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
		var runtimeFiles = Directory.GetFiles(runtime, "*.dll");
		var ourFiles = Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Concat(runtimeFiles);
		Our = new MetadataLoadContext(new PathAssemblyResolver(Distinct(ourFiles)));

		string sdk = Metadata("RealSdkDir");
		if (!Directory.Exists(sdk))
			throw new DirectoryNotFoundException("The real UWP metadata is missing: " + sdk);
		var realFiles = Directory.GetFiles(sdk, "*.dll");
		Real = new MetadataLoadContext(new PathAssemblyResolver(Distinct(realFiles.Concat(runtimeFiles))));
		RealAssemblies = realFiles.Select(f => Real.LoadFromAssemblyPath(f)).ToList();

		string winui2 = Metadata("RealWinUI2Dir");
		if (!Directory.Exists(winui2))
			throw new DirectoryNotFoundException("The WinUI 2 projection is missing: " + winui2);
		var winui2Files = Directory.GetFiles(winui2, "Microsoft.UI.Xaml.Projection.dll");
		RealWinUI2 = new MetadataLoadContext(new PathAssemblyResolver(Distinct(winui2Files.Concat(realFiles).Concat(runtimeFiles))));
		_winui2 = winui2Files.Select(f => RealWinUI2.LoadFromAssemblyPath(f)).ToList();
	}

	public static string Metadata(string key) =>
		typeof(Reference).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
			.First(a => a.Key == key).Value!.Replace('/', Path.DirectorySeparatorChar);

	public static string RepoRoot => Path.GetFullPath(Metadata("RepoRoot"));

	static IEnumerable<string> Distinct(IEnumerable<string> files) =>
		files.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).Select(g => g.First());

	public Assembly LoadOur(string name) =>
		Our.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, name + ".dll"));

	/// <summary>Namespaces of Gtk4.WinUI.Foundation that the UWP surface shares (the app model types).</summary>
	static readonly string[] SharedNamespaces =
	{
		"Windows.ApplicationModel", "Windows.ApplicationModel.Activation", "Windows.UI.Core",
	};

	IReadOnlyList<Assembly>? _ourAssemblies;

	/// <summary>
	/// The surface of the UWP layer: every public type of Gtk4.Uwp.Xaml, plus the Gtk4.WinUI.Foundation types of the
	/// app model namespaces it re-exports (Windows.* names are one code base for both layers).
	/// </summary>
	public IEnumerable<Type> OurTypes()
	{
		_ourAssemblies ??= new[] { "Gtk4.Uwp.Xaml", "Gtk4.WinUI.Foundation" }.Select(LoadOur).ToList();
		var xaml = _ourAssemblies[0].GetExportedTypes();
		var shared = _ourAssemblies[1].GetExportedTypes()
			.Where(t => t.Namespace != null && SharedNamespaces.Contains(t.Namespace) && FindReal(t.FullName!) != null);
		return xaml.Concat(shared).OrderBy(t => t.FullName, StringComparer.Ordinal);
	}

	/// <summary>The public types of Gtk4.Uwp.WinUI2 (Microsoft.UI.Xaml.*).</summary>
	public IEnumerable<Type> WinUI2Types() =>
		LoadOur("Gtk4.Uwp.WinUI2").GetExportedTypes().OrderBy(t => t.FullName, StringComparer.Ordinal);

	/// <summary>The public types of the real WinUI 2 projection, nested ones included.</summary>
	public IEnumerable<Type> RealWinUI2Types() =>
		_winui2!.SelectMany(a => a.GetExportedTypes()).OrderBy(t => t.FullName, StringComparer.Ordinal);

	public Type? FindRealWinUI2(string fullName) =>
		_winui2!.Select(a => a.GetType(fullName, false)).FirstOrDefault(t => t != null);

	public Type? FindReal(string fullName)
	{
		if (_realTypes.TryGetValue(fullName, out var cached))
			return cached;
		Type? found = null;
		foreach (var assembly in RealAssemblies)
		{
			try
			{
				found = assembly.GetType(fullName, false);
			}
			catch (Exception)
			{
				// An assembly whose references are not all present is skipped.
			}
			if (found != null)
				break;
		}
		_realTypes[fullName] = found;
		return found;
	}

	/// <summary>Every public, non-nested type of the real UWP assemblies (excluding the ABI marshalling namespaces).</summary>
	public IEnumerable<Type> RealTypes() =>
		RealAssemblies.SelectMany(a => a.GetExportedTypes())
			.Where(t => !t.IsNested && t.Namespace != null && !t.Namespace.StartsWith("ABI.", StringComparison.Ordinal))
			.OrderBy(t => t.FullName, StringComparer.Ordinal);

	public void Dispose()
	{
		Our.Dispose();
		Real.Dispose();
		RealWinUI2.Dispose();
	}
}
