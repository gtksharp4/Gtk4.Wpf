using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Gtk4.Wpf.Conformance.Tests;

/// <summary>Loads the WPF layer's two assemblies and the real WPF reference assemblies as metadata.</summary>
sealed class WpfSurface : IDisposable
{
	public static readonly string[] Ours = { "Gtk4.WindowsBase", "Gtk4.PresentationFramework" };

	readonly MetadataLoadContext _our;
	readonly MetadataLoadContext _real;
	readonly IReadOnlyList<Assembly> _ourAssemblies;
	readonly IReadOnlyList<Assembly> _realAssemblies;

	public WpfSurface()
	{
		string runtime = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
		var runtimeFiles = Directory.GetFiles(runtime, "*.dll");
		var ourFiles = Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Concat(runtimeFiles);
		_our = new MetadataLoadContext(new PathAssemblyResolver(Distinct(ourFiles)));
		_ourAssemblies = Ours.Select(n => _our.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, n + ".dll")))
			.ToList();

		string dir = Metadata("RealWpfRefDir");
		if (!Directory.Exists(dir))
			throw new DirectoryNotFoundException("The real WPF reference assemblies are missing: " + dir);
		var realFiles = Directory.GetFiles(dir, "*.dll");
		// The reference directory carries its own System.* reference assemblies; they stay ahead of the runtime's.
		_real = new MetadataLoadContext(new PathAssemblyResolver(Distinct(realFiles.Concat(runtimeFiles))),
			"System.Runtime");
		_realAssemblies = realFiles.Where(f => Path.GetFileName(f) is "WindowsBase.dll" or "PresentationCore.dll"
				or "PresentationFramework.dll" or "System.Xaml.dll")
			.Select(f => _real.LoadFromAssemblyPath(f)).ToList();
	}

	static IEnumerable<string> Distinct(IEnumerable<string> files) =>
		files.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).Select(g => g.First());

	static string Metadata(string key) =>
		typeof(WpfSurface).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
			.First(a => a.Key == key).Value!.Replace('/', Path.DirectorySeparatorChar);

	public IEnumerable<Type> OurTypes() =>
		_ourAssemblies.SelectMany(a => a.GetExportedTypes()).OrderBy(t => t.FullName, StringComparer.Ordinal);

	public IEnumerable<Type> RealTypes() =>
		_realAssemblies.SelectMany(a => a.GetExportedTypes()).OrderBy(t => t.FullName, StringComparer.Ordinal);

	public Type? FindReal(string fullName)
	{
		foreach (var assembly in _realAssemblies)
		{
			try
			{
				var type = assembly.GetType(fullName, false);
				if (type != null)
					return type;
			}
			catch (Exception)
			{
				// An assembly whose references are not all present is skipped.
			}
		}
		return null;
	}

	public void Dispose()
	{
		_our.Dispose();
		_real.Dispose();
	}
}
