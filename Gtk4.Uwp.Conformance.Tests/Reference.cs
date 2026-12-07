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
	}

	public static string Metadata(string key) =>
		typeof(Reference).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
			.First(a => a.Key == key).Value!.Replace('/', Path.DirectorySeparatorChar);

	public static string RepoRoot => Path.GetFullPath(Metadata("RepoRoot"));

	static IEnumerable<string> Distinct(IEnumerable<string> files) =>
		files.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).Select(g => g.First());

	public Assembly LoadOur(string name) =>
		Our.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, name + ".dll"));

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
	}
}
