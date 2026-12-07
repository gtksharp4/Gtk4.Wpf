using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	/// <summary>
	/// Custom markup extensions: a type derived from <c>Microsoft.UI.Xaml.Markup.MarkupExtension</c>, written as
	/// <c>{local:MyExt Arg=1}</c> on a property or as an element. The generated code constructs it, sets its
	/// properties and assigns what <c>ProvideValue</c> returns, through <c>GtkMarkupExtensionRuntime</c>.
	/// </summary>
	public sealed partial class WinUIXamlCodeGenerator
	{
		string MarkupExtensionBase => Ui + ".Markup.MarkupExtension";
		string ExtensionRuntime => Xaml + "Markup.GtkMarkupExtensionRuntime";

		/// <summary>
		/// The C# sources of the project. Types the project itself declares are unknown to the generator (it reflects
		/// only over references), so these tell which of them are markup extensions and whether the XAML name needs the
		/// <c>Extension</c> suffix. Without them a project type is taken as written, and an element is an extension
		/// only when its name ends with <c>Extension</c>.
		/// </summary>
		public IReadOnlyList<string> ProjectSources { get; set; }

		sealed partial class Session
		{
			sealed class ExtensionTarget
			{
				internal string Object;
				internal string DeclaringFq;
				internal string Property;
				internal Type PropertyType;
			}

			// The property the value being generated is assigned to, for ProvideValueTarget; null elsewhere.
			ExtensionTarget _extensionTarget;

			bool IsCustomNamespace(string ns) => ns != XamlNs && ns != PresentationNs && MapNamespace(ns) != null;

			// Whether the project declares a class of this name, and whether it derives from MarkupExtension, through
			// base classes the project declares or the references contain. A chain that cannot be followed (an alias, a
			// type from nowhere) is Unknown; ProjectDeclares counts it as not derived, an attribute usage as derived.
			enum Derivation { No, Yes, Unknown }

			bool ProjectDeclares(string name, out bool derives)
			{
				bool declared = ProjectDerivation(name, 0, out Derivation d);
				derives = d == Derivation.Yes;
				return declared;
			}

			bool ProjectDerivation(string name, int depth, out Derivation derivation)
			{
				derivation = Derivation.No;
				var sources = _g.ProjectSources;
				if (sources == null) return false;
				var header = new Regex(@"\bclass\s+" + Regex.Escape(name) + @"\b(?<rest>[^{;]*)\{");
				foreach (string source in sources)
				{
					Match m = header.Match(source);
					if (!m.Success) continue;
					string rest = m.Groups["rest"].Value;
					int colon = rest.IndexOf(':');
					if (colon < 0) return true;
					int where = rest.IndexOf(" where ", StringComparison.Ordinal);
					string baseList = rest.Substring(colon + 1, (where < 0 ? rest.Length : where) - colon - 1);
					Match first = Regex.Match(baseList, @"^\s*(?<name>[\w.:]+)");
					if (!first.Success) return true;
					string baseName = first.Groups["name"].Value;
					if (baseName.StartsWith("global::", StringComparison.Ordinal)) baseName = baseName.Substring(8);
					if (baseName == "MarkupExtension" || baseName == MarkupExtensionBase)
					{
						derivation = Derivation.Yes;
						return true;
					}
					string simple = baseName.Substring(baseName.LastIndexOf('.') + 1);
					if (depth < 16 && ProjectDerivation(simple, depth + 1, out Derivation viaProject))
					{
						derivation = viaProject;
						return true;
					}
					derivation = ReferencedDerivation(baseName, source);
					return true;
				}
				return false;
			}

			// A base class the project does not declare: looked up as written, then under the namespaces of the
			// source's using directives and its own namespace.
			Derivation ReferencedDerivation(string baseName, string source)
			{
				var candidates = new List<string> { baseName };
				foreach (Match u in Regex.Matches(source, @"\busing\s+(?<ns>[\w.]+)\s*;"))
					candidates.Add(u.Groups["ns"].Value + "." + baseName);
				foreach (Match n in Regex.Matches(source, @"\bnamespace\s+(?<ns>[\w.]+)"))
					candidates.Add(n.Groups["ns"].Value + "." + baseName);
				foreach (string fq in candidates)
					if (_r.TypeExists(fq))
						return _r.DerivesFrom(fq, MarkupExtensionBase) ? Derivation.Yes : Derivation.No;
				return Derivation.Unknown;
			}

			// The type an element names when it is a markup extension, else null.
			string ExtensionElementType(XElement e)
			{
				if (!IsCustomNamespace(e.Name.NamespaceName)) return null;
				IReadOnlyList<string> nss = MapNamespace(e.Name.NamespaceName);
				string fq = nss[0] + "." + e.Name.LocalName;
				if (_r.TypeExists(fq)) return _r.DerivesFrom(fq, MarkupExtensionBase) ? fq : null;
				if (nss.Any(IsFrameworkNamespace)) return null;
				bool declared = ProjectDeclares(e.Name.LocalName, out bool derives);
				if (declared ? derives : e.Name.LocalName.EndsWith("Extension", StringComparison.Ordinal)) return fq;
				return null;
			}

			// The type {prefix:Name ...} names: Name, then NameExtension, among the reference types and the project's.
			string ExtensionAttributeType(WinUIMarkupExtension me, XElement ctx, out bool reflectable)
			{
				reflectable = true;
				int colon = me.Name.IndexOf(':');
				string prefix = colon < 0 ? "" : me.Name.Substring(0, colon);
				string local = colon < 0 ? me.Name : me.Name.Substring(colon + 1);
				XNamespace ns = colon < 0 ? ctx.GetDefaultNamespace() : ctx.GetNamespaceOfPrefix(prefix);
				if (ns == null) throw Err(ctx, "The XML prefix '" + prefix + "' is not declared.");
				IReadOnlyList<string> nss = IsCustomNamespace(ns.NamespaceName) ? MapNamespace(ns.NamespaceName) : null;
				if (nss == null) throw Err(ctx, "The markup extension '" + me.Name + "' is not supported.");
				foreach (string candidate in new[] { local, local + "Extension" })
					foreach (string n in nss)
					{
						string fq = n + "." + candidate;
						if (!_r.TypeExists(fq)) continue;
						if (!_r.DerivesFrom(fq, MarkupExtensionBase))
							throw Err(ctx, "The type '" + fq + "' is not a markup extension: it does not derive from "
								+ MarkupExtensionBase + ".");
						return fq;
					}
				reflectable = false;
				if (nss.Any(IsFrameworkNamespace))
					throw Err(ctx, "The markup extension '" + me.Name + "' was not found.");
				foreach (string candidate in new[] { local, local + "Extension" })
					if (ProjectDerivation(candidate, 0, out Derivation derivation))
					{
						if (derivation == Derivation.No)
							throw Err(ctx, "The type '" + candidate + "' is not a markup extension: it does not derive "
								+ "from " + MarkupExtensionBase + ".");
						return nss[0] + "." + candidate;
					}
				return nss[0] + "." + local;
			}

			string EmitValueElement(XElement e, Type expected)
			{
				// <StaticResource ResourceKey="..."/> as a typed property value: converted to the property type.
				if (expected != null && (e.Name.LocalName == "StaticResource" || e.Name.LocalName == "ThemeResource")
					&& !IsCustomNamespace(e.Name.NamespaceName) && (string)e.Attribute("ResourceKey") is string resourceKey)
					return ValueExpr("{" + e.Name.LocalName + " " + resourceKey + "}", expected, e);
				string fq = ExtensionElementType(e);
				return fq != null ? EmitExtensionElement(e, fq, expected) : EmitObject(e);
			}

			bool TryEmitCustomExtension(WinUIMarkupExtension me, Type type, XElement ctx, out string expression)
			{
				expression = null;
				if (me.Name.IndexOf(':') < 0) return false;
				string fq = ExtensionAttributeType(me, ctx, out bool reflectable);
				expression = EmitExtension(ctx, fq, !reflectable, me.Positional, me.Named, type);
				return true;
			}

			// <local:MyExt Arg="1"/> as a value: attributes are the extension's properties.
			string EmitExtensionElement(XElement e, string fq, Type expected)
			{
				foreach (XNode node in e.Nodes())
					if ((node is XElement child && !Ignored(child.Name)) || (node is XText t && t.Value.Trim().Length > 0))
						throw Err(e, "The markup extension '" + e.Name.LocalName + "' takes its arguments as attributes.");
				var named = new List<KeyValuePair<string, string>>();
				foreach (XAttribute a in e.Attributes())
				{
					if (a.IsNamespaceDeclaration || Ignored(a.Name)) continue;
					if (a.Name.NamespaceName == XamlNs)
					{
						if (a.Name.LocalName == "Key" || a.Name.LocalName == "Name") continue;
						throw Err(e, "The directive 'x:" + a.Name.LocalName + "' is not supported on a markup extension.");
					}
					if (a.Name.NamespaceName.Length > 0)
						throw Err(e, "The attribute '" + a.Name + "' is not supported on a markup extension.");
					named.Add(new KeyValuePair<string, string>(a.Name.LocalName, a.Value));
				}
				return EmitExtension(e, fq, !_r.TypeExists(fq), new List<string>(), named, expected);
			}

			string EmitExtension(XElement ctx, string fq, bool opaque, List<string> positional,
				List<KeyValuePair<string, string>> named, Type expected)
			{
				var target = _extensionTarget;
				_extensionTarget = null;
				try
				{
					string id = "__ext" + (++_counter);
					Emit("var " + id + " = new " + G(fq) + "(" + string.Join(", ", positional.Select(WinUIValues.Literal)) + ");");
					foreach (KeyValuePair<string, string> n in named)
					{
						if (opaque)
						{
							_usesSet = true;
							string probe = id + "." + n.Key;
							Emit("__GFSet(() => " + probe + ", __x => " + probe + " = __x, " + ValueExpr(n.Value, null, ctx) + ");");
							continue;
						}
						Type pt = _r.FindPropertyType(fq, n.Key);
						if (pt == null || !_r.IsWritable(fq, n.Key))
							throw Err(ctx, "The property '" + n.Key + "' was not found on the markup extension '" + fq + "'.");
						Emit(id + "." + n.Key + " = " + ValueExpr(n.Value, pt, ctx) + ";");
					}
					Type valueType = expected ?? target?.PropertyType;
					string call = ExtensionRuntime + ".ProvideValue(" + id + ", "
						+ (target?.Object ?? "null") + ", "
						+ (target == null ? "null" : "typeof(" + G(target.DeclaringFq) + ")") + ", "
						+ (target == null ? "null" : WinUIValues.Literal(target.Property)) + ", "
						+ (valueType == null ? "typeof(object)" : "typeof(" + WinUIValues.Global(valueType) + ")") + ", "
						+ _pageExpr + ")";
					Type unwrapped = WinUIValues.Unwrap(valueType);
					if (unwrapped == null || unwrapped.FullName == "System.Object") return call;
					string cast = WinUIValues.Global(valueType);
					return unwrapped.IsValueType && unwrapped == valueType
						? "(" + cast + ")(" + call + " ?? (object)default(" + cast + "))"
						: "(" + cast + ")" + call;
				}
				finally
				{
					_extensionTarget = target;
				}
			}
		}
	}
}
