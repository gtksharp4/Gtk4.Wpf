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
		const int UniversalContractVersion = 19;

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

		static bool ContractPresent(string[] args, string declaration)
		{
			if (args.Length < 2 || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int major))
				throw new XamlCodeGeneratorException("Conditional XAML (" + declaration + ") is not supported.");
			return args[0] == "Windows.Foundation.UniversalApiContract" && major <= UniversalContractVersion;
		}
	}
}
