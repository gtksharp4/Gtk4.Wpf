using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		static readonly Regex _conditional = new Regex(
			@"^(?<ns>[^?]+)\?(?<name>Is[A-Za-z]+)\((?<args>[^)]*)\)\s*$", RegexOptions.Compiled);

		/// <summary>
		/// The newest Windows.Foundation.UniversalApiContract version the layer reports as present: the contract of
		/// current Windows 11 builds (the apps' <c>IsApiContractPresent(..., 6)</c> checks guard older Windows 10 only).
		/// </summary>
		internal const int UniversalContractVersion = 19;

		/// <summary>
		/// Conditional XAML: a prefix declared as <c>presentation?IsApiContractPresent(Windows.Foundation.UniversalApiContract,6)</c>
		/// marks elements and attributes that exist only when the predicate holds. They are kept (moved to the base
		/// namespace) or removed here, before generation, so the generator never sees the prefix.
		/// </summary>
		void ApplyConditionalXaml(XElement root)
		{
			var conditionals = new Dictionary<string, KeyValuePair<bool, string>>(StringComparer.Ordinal);
			foreach (XElement e in root.DescendantsAndSelf())
				foreach (XAttribute a in e.Attributes().Where(a => a.IsNamespaceDeclaration && a.Value.IndexOf('?') >= 0))
				{
					Match m = _conditional.Match(a.Value);
					if (!m.Success)
						throw new XamlCodeGeneratorException("Conditional XAML (" + a.Value + ") is not supported.");
					conditionals[a.Value] = new KeyValuePair<bool, string>(
						Evaluate(m.Groups["name"].Value, m.Groups["args"].Value, a.Value), m.Groups["ns"].Value);
				}
			if (conditionals.Count == 0) return;
			foreach (XElement e in root.DescendantsAndSelf().ToList())
				if (e.Parent != null && conditionals.TryGetValue(e.Name.NamespaceName, out var cond) && !cond.Key)
					e.Remove();
			foreach (XElement e in root.DescendantsAndSelf().Where(x => x.Document != null).ToList())
			{
				foreach (XAttribute a in e.Attributes().ToList())
				{
					if (a.IsNamespaceDeclaration)
					{
						if (a.Value.IndexOf('?') >= 0) a.Remove();
						continue;
					}
					if (!conditionals.TryGetValue(a.Name.NamespaceName, out var cond)) continue;
					a.Remove();
					if (cond.Key) e.SetAttributeValue(XName.Get(a.Name.LocalName), a.Value);
				}
				if (conditionals.TryGetValue(e.Name.NamespaceName, out var own))
					e.Name = XName.Get(e.Name.LocalName, own.Value);
			}
		}
		bool Evaluate(string predicate, string args, string declaration)
		{
			string[] a = args.Split(',').Select(s => s.Trim()).ToArray();
			switch (predicate)
			{
				case "IsApiContractPresent": return ContractPresent(a, declaration);
				case "IsApiContractNotPresent": return !ContractPresent(a, declaration);
				case "IsTypePresent": return _resolver.TypeExists(a[0]);
				case "IsTypeNotPresent": return !_resolver.TypeExists(a[0]);
				case "IsPropertyPresent": return a.Length == 2 && _resolver.FindPropertyType(a[0], a[1]) != null;
				case "IsPropertyNotPresent": return a.Length == 2 && _resolver.FindPropertyType(a[0], a[1]) == null;
			}
			throw new XamlCodeGeneratorException("Conditional XAML (" + declaration + ") is not supported.");
		}

		/// <summary>
		/// The API contracts the emulated SDK reports as present, as (name, highest major, highest minor). The UWP table
		/// is the SDK 10.0.26100 projection: <c>Windows.Foundation.UniversalApiContract</c> 19.0 and
		/// <c>Windows.Foundation.FoundationContract</c> 4.0 (both read from the ContractVersion attributes of
		/// Microsoft.Windows.SDK.NET.dll; a test keeps them equal to the metadata). Every other contract (phone, WWAN,
		/// Xbox, ...) is absent: a desktop that GTK can host has none of those devices. The WinUI table is the single
		/// Universal contract it always had, matched on the major version only.
		/// </summary>
		internal static readonly IReadOnlyDictionary<string, Version> UwpContracts
			= new Dictionary<string, Version>(StringComparer.Ordinal)
			{
				["Windows.Foundation.UniversalApiContract"] = new Version(UniversalContractVersion, 0),
				["Windows.Foundation.FoundationContract"] = new Version(4, 0),
			};

		bool ContractPresent(string[] args, string declaration)
		{
			if (args.Length < 2 || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int major))
				throw new XamlCodeGeneratorException("Conditional XAML (" + declaration + ") is not supported.");
			if (!Uwp) return args[0] == "Windows.Foundation.UniversalApiContract" && major <= UniversalContractVersion;
			int minor = 0;
			if (args.Length > 2 && !int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out minor))
				throw new XamlCodeGeneratorException("Conditional XAML (" + declaration + ") is not supported.");
			return UwpContracts.TryGetValue(args[0], out Version newest) && new Version(major, minor) <= newest;
		}
	}
}
