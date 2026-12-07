using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Gtk4.MarkupCompiler.Tests;

/// <summary>
/// A reference whose base type lives in a runtime-only assembly (the engine behind a package's types) must resolve
/// when that assembly is passed as a resolve-only path, without being a reference.
/// </summary>
public class ResolveOnlyPathsTests
{
	static string Emit(string dir, string name, string code, params string[] references)
	{
		var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => Path.GetFileName(p) is "System.Runtime.dll" or "System.Private.CoreLib.dll")
			.Concat(references).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
		string path = Path.Combine(dir, name + ".dll");
		var result = CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(code) }, refs,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).Emit(path);
		Assert.True(result.Success, string.Join("; ", result.Diagnostics));
		return path;
	}

	[Fact]
	public void A_resolve_only_assembly_serves_the_base_type_of_a_reference()
	{
		string dir = Path.Combine(Path.GetTempPath(), "gf-resolveonly-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		try
		{
			string dep = Emit(dir, "ResolveOnlyDep", "namespace Dep { public class Base { } }");
			string lib = Emit(dir, "ResolveOnlyLib", "namespace Lib { public class Derived : Dep.Base { } }", dep);
			File.Delete(dep);
			string depCopy = Path.Combine(dir, "copy", "ResolveOnlyDep.dll");
			Directory.CreateDirectory(Path.GetDirectoryName(depCopy)!);
			Emit(Path.GetDirectoryName(depCopy)!, "ResolveOnlyDep", "namespace Dep { public class Base { } }");

			// A type that resolves and does not derive from DependencyObject; an unresolvable base makes the walk throw (true).
			using (var withoutIt = new DpSymbolResolver(new[] { lib }))
			{
				Assert.True(withoutIt.IsDependencyObject("Lib.Derived"));
			}
			using (var withIt = new DpSymbolResolver(new[] { lib }, new[] { depCopy }))
			{
				Assert.False(withIt.IsDependencyObject("Lib.Derived"));
			}
		}
		finally
		{
			try { Directory.Delete(dir, true); } catch (IOException) { }
		}
	}
}
