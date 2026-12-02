namespace WinUICensus.Tests;

public sealed class CompilationLoaderTests : IDisposable
{
	readonly string _dir = Path.Combine(Path.GetTempPath(), "winui-census-load-" + Guid.NewGuid().ToString("N"));

	public CompilationLoaderTests()
	{
		Directory.CreateDirectory(_dir);
	}

	public void Dispose() => Directory.Delete(_dir, recursive: true);

	[Fact]
	public void Rebuilds_a_compilation_from_csc_arguments_with_relative_sources_and_quoted_paths()
	{
		File.WriteAllText(Path.Combine(_dir, "A.cs"), "class A { int X; }");
		var core = typeof(object).Assembly.Location;
		var commandLine = $"/noconfig /nowarn:1701 /define:TRACE;FOO /target:winexe /out:obj\\x.dll /reference:\"{core}\" A.cs missing.cs";

		var loaded = CompilationLoader.FromArguments(commandLine, _dir);

		Assert.Equal(1, loaded.SourceFiles);
		Assert.NotNull(loaded.Compilation.GetTypeByMetadataName("A"));
	}

	[Fact]
	public void Error_ids_are_summarised()
	{
		File.WriteAllText(Path.Combine(_dir, "B.cs"), "class B : Missing { Other o; }");
		var core = typeof(object).Assembly.Location;

		var loaded = CompilationLoader.FromArguments($"/reference:\"{core}\" B.cs", _dir);

		Assert.True(loaded.ErrorCount >= 2);
		Assert.Contains("CS0246", loaded.ErrorIds.Keys);
	}
}
