using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>Loads our two assemblies and the real WinUI 3 projection as metadata, side by side.</summary>
sealed class SurfaceContext : IDisposable
{
	public static readonly string[] Ours = { "Gtk4.WinUI.Foundation", "Gtk4.WinUI.Xaml" };

	public MetadataLoadContext Our { get; }

	public MetadataLoadContext Real { get; }

	public IReadOnlyList<Assembly> OurAssemblies { get; }

	public IReadOnlyList<Assembly> RealAssemblies { get; }

	public SurfaceContext()
	{
		string runtime = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
		var runtimeFiles = Directory.GetFiles(runtime, "*.dll");

		var ourFiles = Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Concat(runtimeFiles);
		Our = new MetadataLoadContext(new PathAssemblyResolver(Distinct(ourFiles)));
		OurAssemblies = Ours.Select(n => Our.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, n + ".dll")))
			.ToList();

		var realDirs = new[] { "RealWinUIDir", "RealInteractiveDir", "RealSdkDir", "RealFoundationDir", "RealWebView2Dir" }.Select(Metadata).ToArray();
		foreach (var dir in realDirs)
			if (!Directory.Exists(dir))
				throw new DirectoryNotFoundException("The real WinUI metadata is missing: " + dir);
		var realFiles = realDirs.SelectMany(d => Directory.GetFiles(d, "*.dll")).ToList();
		Real = new MetadataLoadContext(new PathAssemblyResolver(Distinct(realFiles.Concat(runtimeFiles))));
		RealAssemblies = realFiles.Select(f =>
		{
			try { return Real.LoadFromAssemblyPath(f); }
			catch (Exception) { return null!; }
		}).Where(a => a != null).ToList();
	}

	static IEnumerable<string> Distinct(IEnumerable<string> files) =>
		files.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).Select(g => g.First());

	static string Metadata(string key) =>
		typeof(SurfaceContext).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
			.First(a => a.Key == key).Value!.Replace('/', Path.DirectorySeparatorChar);

	public Type? FindReal(string fullName)
	{
		foreach (var assembly in RealAssemblies)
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

	/// <summary>The public types of our two assemblies.</summary>
	public IEnumerable<Type> OurTypes() =>
		OurAssemblies.SelectMany(a => a.GetExportedTypes()).OrderBy(t => t.FullName, StringComparer.Ordinal);

	public void Dispose()
	{
		Our.Dispose();
		Real.Dispose();
	}
}
