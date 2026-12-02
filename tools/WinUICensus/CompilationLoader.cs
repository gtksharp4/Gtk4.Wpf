using Microsoft.Build.Logging.StructuredLogger;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace WinUICensus;

public sealed class LoadedCompilation
{
	public required CSharpCompilation Compilation { get; init; }

	public int SourceFiles { get; init; }

	public int ErrorCount { get; init; }

	public Dictionary<string, int> ErrorIds { get; init; } = new();

	public List<string> SampleErrors { get; init; } = new();
}

public static class CompilationLoader
{
	/// <summary>
	/// Rebuilds the C# compilation of <paramref name="projectPath"/> from the last Csc invocation recorded in a
	/// binary log: the same sources (including the XAML compiler's generated files) and references.
	/// </summary>
	public static LoadedCompilation? Load(string binlogPath, string projectPath)
	{
		var invocations = CompilerInvocationsReader.ReadInvocations(binlogPath)
			.Where(i => i.Language == CompilerInvocation.CSharp)
			.Where(i => string.Equals(Path.GetFullPath(i.ProjectFilePath ?? ""), projectPath,
				StringComparison.OrdinalIgnoreCase))
			.ToList();
		var invocation = invocations.LastOrDefault();
		return invocation == null ? null : FromArguments(invocation.CommandLineArguments, invocation.ProjectDirectory);
	}

	public static LoadedCompilation FromArguments(string commandLine, string baseDirectory)
	{
		var args = CommandLineParser.SplitCommandLineIntoArguments(commandLine, removeHashComments: false);
		var parsed = CSharpCommandLineParser.Default.Parse(args, baseDirectory, sdkDirectory: null);
		var trees = new List<SyntaxTree>();
		foreach (var source in parsed.SourceFiles)
		{
			if (!File.Exists(source.Path))
			{
				continue;
			}

			var text = Microsoft.CodeAnalysis.Text.SourceText.From(File.ReadAllText(source.Path));
			trees.Add(CSharpSyntaxTree.ParseText(text, parsed.ParseOptions, source.Path));
		}

		var references = parsed.MetadataReferences
			.Where(r => File.Exists(r.Reference))
			.Select(r => (MetadataReference)MetadataReference.CreateFromFile(r.Reference))
			.ToList();
		var compilation = CSharpCompilation.Create(
			parsed.CompilationName ?? "census",
			trees,
			references,
			parsed.CompilationOptions.WithOutputKind(OutputKind.DynamicallyLinkedLibrary).WithMainTypeName(null));
		var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
		return new LoadedCompilation
		{
			Compilation = compilation,
			SourceFiles = trees.Count,
			ErrorCount = errors.Count,
			SampleErrors = errors.GroupBy(d => d.Id).Select(g => g.First().ToString()).Take(6).ToList(),
			ErrorIds = errors.GroupBy(d => d.Id).OrderByDescending(g => g.Count()).Take(8)
				.ToDictionary(g => g.Key, g => g.Count()),
		};
	}
}
