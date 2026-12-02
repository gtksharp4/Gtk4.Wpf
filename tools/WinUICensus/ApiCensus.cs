using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace WinUICensus;

/// <summary>Counts uses of WinUI / Windows App SDK / WinRT projection symbols in compiled C# code.</summary>
public sealed class ApiCensus
{
	static readonly HashSet<string> _frameworkAssemblies = new(StringComparer.Ordinal)
	{
		"Microsoft.WinUI",
		"Microsoft.InteractiveExperiences.Projection",
		"Microsoft.Windows.SDK.NET",
		"WinRT.Runtime",
	};

	/// <summary>Windows.* namespaces the phase-1 contract implements; everything else under Windows.* is out of scope.</summary>
	public static readonly IReadOnlySet<string> Phase1WindowsNamespaces = new HashSet<string>(StringComparer.Ordinal)
	{
		"Windows.Foundation",
		"Windows.Foundation.Collections",
		"Windows.ApplicationModel",
		"Windows.ApplicationModel.Activation",
		"Windows.UI",
		"Windows.UI.Text",
		"Windows.Graphics",
	};

	readonly UsageTable _types = new();
	readonly UsageTable _members = new();

	public UsageTable Types => _types;

	public UsageTable Members => _members;

	public static bool IsFrameworkAssembly(string? name) =>
		name != null && (_frameworkAssemblies.Contains(name)
			|| (name.StartsWith("Microsoft.Windows.", StringComparison.Ordinal)
				&& name.EndsWith(".Projection", StringComparison.Ordinal)));

	public static bool IsGeneratedPath(string path)
	{
		var p = path.Replace('/', '\\');
		return p.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)
			|| p.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
			|| p.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase);
	}

	public void AddCompilation(string project, Compilation compilation)
	{
		foreach (var tree in compilation.SyntaxTrees)
		{
			var generated = IsGeneratedPath(tree.FilePath);
			var model = compilation.GetSemanticModel(tree);
			foreach (var node in tree.GetRoot().DescendantNodes())
			{
				ISymbol? symbol = node switch
				{
					SimpleNameSyntax { IsVar: true } => null,
					SimpleNameSyntax name => Pick(model.GetSymbolInfo(name)),
					ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax =>
						model.GetSymbolInfo(node).Symbol,
					_ => null,
				};

				if (symbol != null)
				{
					Record(project, symbol, generated);
				}
			}
		}
	}

	static ISymbol? Pick(SymbolInfo info) =>
		info.Symbol ?? (info.CandidateSymbols.Length > 0 ? info.CandidateSymbols[0] : null);

	void Record(string project, ISymbol symbol, bool generated)
	{
		symbol = symbol.OriginalDefinition;
		switch (symbol)
		{
			case INamedTypeSymbol type when type.TypeKind != TypeKind.Error:
				RecordType(project, type, generated);
				break;
			case IMethodSymbol { MethodKind: MethodKind.LocalFunction or MethodKind.AnonymousFunction }:
				break;
			case IMethodSymbol or IPropertySymbol or IFieldSymbol or IEventSymbol:
				RecordMember(project, symbol, generated);
				break;
		}
	}

	void RecordType(string project, INamedTypeSymbol type, bool generated)
	{
		if (!IsFrameworkAssembly(type.ContainingAssembly?.Name))
		{
			return;
		}

		var kind = type.TypeKind.ToString().ToLowerInvariant();
		_types.Add(TypeName(type), project, kind, type.ContainingNamespace?.ToDisplayString() ?? "",
			type.ContainingAssembly!.Name, generated);
	}

	void RecordMember(string project, ISymbol member, bool generated)
	{
		var type = member.ContainingType;
		if (type == null || !IsFrameworkAssembly(type.ContainingAssembly?.Name))
		{
			return;
		}

		var isCtor = member is IMethodSymbol { MethodKind: MethodKind.Constructor };
		var name = isCtor ? ".ctor" : member.Name;
		var kind = isCtor ? "constructor" : member.Kind.ToString().ToLowerInvariant();
		_members.Add(TypeName(type) + "." + name, project, kind, type.ContainingNamespace?.ToDisplayString() ?? "",
			type.ContainingAssembly!.Name, generated);
	}

	static string TypeName(INamedTypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);

	/// <summary>Windows.* namespaces outside the phase-1 contract, with their type and member use counts.</summary>
	public List<Usage> OutOfScopeWindowsNamespaces()
	{
		var table = new UsageTable();
		foreach (var u in _types.All.Concat(_members.All))
		{
			if (!u.Namespace.StartsWith("Windows.", StringComparison.Ordinal)
				|| Phase1WindowsNamespaces.Contains(u.Namespace))
			{
				continue;
			}

			foreach (var (project, count) in u.PerProject)
			{
				for (var i = 0; i < count; i++)
				{
					table.Add(u.Namespace, project, "namespace", u.Namespace, u.Assembly);
				}
			}
		}

		return table.Ranked();
	}
}
