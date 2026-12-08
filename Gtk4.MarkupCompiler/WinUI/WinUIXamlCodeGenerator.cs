using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	/// <summary>
	/// The WinUI front end of the markup compiler: parses WinUI XAML (the shared presentation xmlns, resolved against a
	/// fixed ordered list of <c>Microsoft.UI.Xaml.*</c> namespaces) and emits the <c>InitializeComponent</c> partial
	/// class, plus the <c>Program.Main</c> for an <c>ApplicationDefinition</c>. No System.Xaml dependency.
	/// </summary>
	public sealed partial class WinUIXamlCodeGenerator : IDisposable
	{
		const string PresentationNs = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
		const string XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";
		const string McNs = "http://schemas.openxmlformats.org/markup-compatibility/2006";
		const string BlendNs = "http://schemas.microsoft.com/expression/blend/2008";
		const string XmlNs = "http://www.w3.org/XML/1998/namespace";
		const string WinUIRoot = "Microsoft.UI.Xaml";
		const string UwpRoot = "Windows.UI.Xaml";

		/// <summary>
		/// The XAML framework the generator targets: <c>false</c> = WinUI 3 (<c>Microsoft.UI.Xaml</c>), <c>true</c> = UWP
		/// (<c>Windows.UI.Xaml</c>; WinUI 2 types stay in <c>Microsoft.UI.Xaml.Controls</c> and resolve by namespace).
		/// </summary>
		public bool Uwp { get; set; }

		string Ui => Uwp ? UwpRoot : WinUIRoot;

		string Xaml => "global::" + Ui + ".";

		string[] PresentationNamespaces => new[]
		{
			Ui, Ui + ".Controls", Ui + ".Controls.Primitives", Ui + ".Media", Ui + ".Media.Imaging",
			Ui + ".Media.Animation", Ui + ".Media.Media3D", Ui + ".Shapes", Ui + ".Documents", Ui + ".Data", Ui + ".Input",
			Ui + ".Navigation", Ui + ".Automation",
			// The XAML type system also maps Windows.UI.Color into the default namespace (<Color x:Key=...>).
			"Windows.UI",
		};

		DpSymbolResolver _resolver = new DpSymbolResolver(null);
		readonly List<string> _messages = new List<string>();

		/// <summary>The MSBuild item type of the XAML file (<c>ApplicationDefinition</c> or <c>Page</c>).</summary>
		public string ItemType { get; set; }

		/// <summary>Notes produced by the last <see cref="Generate"/> call.</summary>
		public IReadOnlyList<string> Messages => _messages;

		/// <summary>Supplies the reference assemblies the generator reflects over.</summary>
		public void SetReferencePaths(IReadOnlyList<string> paths, IReadOnlyList<string> resolveOnlyPaths = null)
		{
			_resolver?.Dispose();
			_resolver = new DpSymbolResolver(paths, resolveOnlyPaths);
		}

		/// <inheritdoc />
		public void Dispose() => _resolver?.Dispose();

		/// <summary>
		/// Generates the <c>.g.cs</c> text for <paramref name="xaml"/>; null when the root has no <c>x:Class</c>.
		/// </summary>
		public string Generate(string xaml, out string className, string xamlPath, string rootNamespace)
		{
			if (xaml == null) throw new ArgumentNullException(nameof(xaml));
			className = null;
			_messages.Clear();
			XDocument doc;
			try
			{
				doc = XDocument.Parse(xaml, LoadOptions.SetLineInfo);
			}
			catch (XmlException ex)
			{
				throw new XamlCodeGeneratorException("XAML parse error: " + ex.Message, ex);
			}
			XElement root = doc.Root;
			string cls = (string)root.Attribute(XName.Get("Class", XamlNs));
			_resolver.Ui = Ui;
			_currentXamlPath = xamlPath;
			ApplyConditionalXaml(root);
			EscapeLeadingSpaceBraces(root);
			// A dictionary some Source refers to is merged through its generated class even when it carries an x:Class
			// (the SDK samples' Styles.xaml does): the class is the one named by the Source key.
			if (!string.IsNullOrWhiteSpace(cls) && ReferencedDictionaries != null && _resolver.HasReferences
				&& ReferencedDictionaries.Contains(KeyOf(xamlPath))
				&& _resolver.DerivesFrom(ResolveDictionaryRoot(root), Ui + ".ResourceDictionary"))
				cls = null;
			if (string.IsNullOrWhiteSpace(cls)) return GenerateDictionary(root, xamlPath, out className);
			className = cls.Trim();
			if (!_resolver.HasReferences)
				throw new XamlCodeGeneratorException("The WinUI markup compiler needs the reference assemblies to resolve "
					+ "types; none were supplied.");
			return new Session(this, root, className).Run();
		}

		IReadOnlyList<string> MapNamespace(string uri)
		{
			if (uri == PresentationNs) return PresentationNamespaces;
			if (uri.StartsWith("using:", StringComparison.Ordinal)) return new[] { uri.Substring(6).Trim() };
			if (uri.StartsWith("clr-namespace:", StringComparison.Ordinal))
			{
				string ns = uri.Substring(14);
				int semi = ns.IndexOf(';');
				return new[] { (semi < 0 ? ns : ns.Substring(0, semi)).Trim() };
			}
			return null;
		}

		sealed partial class Session
		{
			readonly WinUIXamlCodeGenerator _g;
			readonly DpSymbolResolver _r;
			readonly XElement _root;
			readonly string _class;
			readonly HashSet<string> _ignored = new HashSet<string>(StringComparer.Ordinal) { BlendNs, XmlNs, McNs };
			readonly Stack<List<string>> _out = new Stack<List<string>>();
			readonly List<string> _scopes = new List<string>();
			readonly List<string[]> _fields = new List<string[]>();
			readonly HashSet<string> _names = new HashSet<string>(StringComparer.Ordinal);
			int _counter;
			bool _usesStaticResource;
			bool _themeNoted;

			string Ui => _g.Ui;

			string Xaml => _g.Xaml;

			string MarkupExtensionBase => _g.MarkupExtensionBase;

			string ExtensionRuntime => _g.ExtensionRuntime;

			string Runtime => _g.Runtime;

			IReadOnlyList<string> MapNamespace(string uri) => _g.MapNamespace(uri);

			internal Session(WinUIXamlCodeGenerator g, XElement root, string cls)
			{
				_g = g;
				_r = g._resolver;
				_root = root;
				_class = cls;
			}

			Exception Err(XElement at, string message)
			{
				var li = (IXmlLineInfo)at;
				string where = li != null && li.HasLineInfo() ? " (line " + li.LineNumber + ")" : "";
				return new XamlCodeGeneratorException(message + where);
			}

			Func<string, Exception> ErrFor(XElement at) => m => Err(at, m);

			internal string Run()
			{
				foreach (XElement e in _root.DescendantsAndSelf())
				{
					foreach (XAttribute a in e.Attributes())
					{
						if (a.IsNamespaceDeclaration && a.Value.IndexOf('?') >= 0)
							throw Err(e, "Conditional XAML (" + a.Value + ") is not supported yet.");
						if (a.Name.NamespaceName == McNs && a.Name.LocalName == "Ignorable")
							foreach (string prefix in a.Value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
							{
								XNamespace ns = e.GetNamespaceOfPrefix(prefix);
								if (ns != null) _ignored.Add(ns.NamespaceName);
							}
					}
				}

				string rootFq = ResolveType(_root.Name, _root);
				int dot = _class.LastIndexOf('.');
				string ns0 = dot < 0 ? null : _class.Substring(0, dot);
				string cn = dot < 0 ? _class : _class.Substring(dot + 1);

				var body = new List<string>();
				_out.Push(body);
				if (HasResources(rootFq)) _scopes.Add("this");
				_rootFq = rootFq;
				ProcessElement(_root, "this", rootFq, true);
				_out.Pop();

				FinishXBind(body);
				bool isApp = _g.ItemType == "ApplicationDefinition" && _r.DerivesFrom(rootFq, Ui + ".Application");
				var sb = new StringBuilder();
				sb.Append("// <auto-generated />\n");
				sb.Append("#nullable disable\n");
				AppendDictionaryHeader(sb);
				string ind = ns0 == null ? "" : "\t";
				if (ns0 != null) sb.Append("namespace ").Append(ns0).Append("\n{\n");
				if (isApp) AppendMain(sb, ind, cn);
				sb.Append(ind).Append(ClassModifiers).Append("partial class ").Append(cn).Append(" : ").Append(G(rootFq)).Append('\n');
				sb.Append(ind).Append("{\n");
				if (_fields.Count > 0)
				{
					sb.Append("#pragma warning disable 0169, 0414, 0649\n");
					foreach (string[] f in _fields)
						sb.Append(ind).Append('\t').Append(f[0]).Append(f[1]).Append(' ').Append(f[2]).Append(";\n");
					sb.Append("#pragma warning restore 0169, 0414, 0649\n");
				}
				AppendDictionaryConstructor(sb, ind, cn);
				sb.Append(ind).Append("\tbool _contentLoaded;\n");
				sb.Append(ind).Append("\tpublic void InitializeComponent()\n");
				sb.Append(ind).Append("\t{\n");
				sb.Append(ind).Append("\t\tif (_contentLoaded) return;\n");
				sb.Append(ind).Append("\t\t_contentLoaded = true;\n");
				foreach (string line in body)
					sb.Append(ind).Append("\t\t").Append(line).Append('\n');
				sb.Append(ind).Append("\t}\n");
				if (_usesXBind) sb.Append("#pragma warning disable 0169, 0414, 0649\n");
				AppendXBindMembers(sb, ind);
				if (_usesXBind) sb.Append("#pragma warning restore 0169, 0414, 0649\n");
				if (_usesStaticResource) AppendResourceHelper(sb, ind);
				if (_usesCustomResource) AppendCustomResourceHelper(sb, ind);
				AppendTemplateMembers(sb, ind);
				sb.Append(ind).Append("}\n");
				if (ns0 != null) sb.Append("}\n");
				return sb.ToString();
			}

			void AppendMain(StringBuilder sb, string ind, string appClass)
			{
				sb.Append("#if !DISABLE_XAML_GENERATED_MAIN\n");
				sb.Append(ind).Append("public static class Program\n");
				sb.Append(ind).Append("{\n");
				sb.Append(ind).Append("\t[global::System.STAThread]\n");
				sb.Append(ind).Append("\tstatic void Main(string[] args)\n");
				sb.Append(ind).Append("\t{\n");
				sb.Append(ind).Append("\t\tglobal::" + Ui + ".Application.Start((p) =>\n");
				sb.Append(ind).Append("\t\t{\n");
				// UWP: the framework installs the dispatcher's synchronization context itself, as the real runtime does.
				if (!_g.Uwp)
				{
					sb.Append(ind).Append("\t\t\tvar context = new global::Microsoft.UI.Dispatching."
						+ "DispatcherQueueSynchronizationContext(\n");
					sb.Append(ind).Append("\t\t\t\tglobal::Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());\n");
					sb.Append(ind).Append("\t\t\tglobal::System.Threading.SynchronizationContext.SetSynchronizationContext(context);\n");
				}
				sb.Append(ind).Append("\t\t\tnew ").Append(appClass).Append("();\n");
				sb.Append(ind).Append("\t\t});\n");
				sb.Append(ind).Append("\t}\n");
				sb.Append(ind).Append("}\n");
				sb.Append("#endif\n");
			}

			void AppendResourceHelper(StringBuilder sb, string ind)
			{
				string[] lines =
				{
					"static object __GFStaticResource(string key, params object[] scopes)",
					"{",
					"\tforeach (object scope in scopes)",
					"\t{",
					"\t\tglobal::" + Ui + ".ResourceDictionary rd = scope as global::" + Ui + ".ResourceDictionary;",
					"\t\tif (rd == null && scope is global::" + Ui + ".FrameworkElement fe) rd = fe.Resources;",
					"\t\tif (rd == null && scope is global::" + Ui + ".Application a) rd = a.Resources;",
					"\t\tif (rd != null && rd.TryGetValue(key, out object found)) return found;",
					"\t}",
					"\tglobal::" + Ui + ".ResourceDictionary appResources = global::" + Ui + ".Application.Current?.Resources;",
					"\tif (appResources != null && appResources.TryGetValue(key, out object fromApp)) return fromApp;",
					"\tthrow new global::" + Ui + ".Markup.XamlParseException(\"Cannot find a Resource with the Name/Key \" + key);",
					"}",
					"static object __GFBrush(object value)",
					"{",
					"\treturn value is global::Windows.UI.Color color ? new global::" + Ui + ".Media.SolidColorBrush(color) : value;",
					"}",
				};
				foreach (string l in lines) sb.Append(ind).Append('\t').Append(l).Append('\n');
			}

			static string G(string fq) => "global::" + fq;

			bool HasResources(string fq)
				=> _r.FindPropertyType(fq, "Resources") != null || _r.DerivesFrom(fq, Ui + ".ResourceDictionary");

			bool Ignored(XName n) => _ignored.Contains(n.NamespaceName);

			string ResolveType(XName name, XElement at)
			{
				IReadOnlyList<string> nss = MapNamespace(name.NamespaceName);
				if (nss == null)
					throw Err(at, "The XML namespace '" + name.NamespaceName + "' is not supported by the WinUI markup compiler.");
				foreach (string ns in nss)
				{
					string fq = ns + "." + name.LocalName;
					if (_r.TypeExists(fq)) return fq;
				}
				if (TryProjectType(name, nss, out string projectFq)) return projectFq;
				throw Err(at, "The type '" + name.LocalName + "' was not found in " + string.Join(", ", nss)
					+ ". Check the xmlns declaration and the type name.");
			}

			void Emit(string line) => _out.Peek().Add(line);

			string EmitObject(XElement e)
			{
				if (e.Name.NamespaceName == XamlNs) return EmitXamlLiteral(e);
				string extensionType = ExtensionElementType(e);
				if (extensionType != null) return EmitExtensionElement(e, extensionType, null);
				// <StaticResource ResourceKey="..."/> as an element: the same as the {StaticResource} attribute form.
				if ((e.Name.LocalName == "StaticResource" || e.Name.LocalName == "ThemeResource")
					&& !IsCustomNamespace(e.Name.NamespaceName) && (string)e.Attribute("ResourceKey") is string resourceKey)
					return ValueExpr("{" + e.Name.LocalName + " " + resourceKey + "}", typeof(object), e);
				string fq = ResolveType(e.Name, e);
				if (TryEmitEnumElement(e, fq, out string enumExpression)) return enumExpression;
				if (TryEmitValueTextElement(e, fq, out string valueExpression)) return valueExpression;
				if (IsControlTemplate(fq)) return EmitControlTemplate(e, fq);
				if (IsTemplateType(fq)) return EmitTemplate(e, fq);
				if (!IsOpaque(fq) && !_r.IsInstantiable(fq))
					throw Err(e, "The type '" + fq + "' cannot be created in XAML: it has no public parameterless constructor.");
				if (TryEmitDeferred(e, fq, out string deferred)) return deferred;
				string id = "__e" + (++_counter);
				bool scope = HasResources(fq);
				if (scope) _scopes.Add(id);
				var lines = new List<string>();
				_out.Push(lines);
				string styleTarget = StyleTarget(e, fq);
				if (styleTarget != null) _styleTargets.Push(styleTarget);
				ProcessElement(e, id, fq, false);
				if (styleTarget != null) _styleTargets.Pop();
				_out.Pop();
				if (scope) _scopes.RemoveAt(_scopes.Count - 1);
				if (lines.Count == 0) return "new " + G(fq) + "()";
				Emit("var " + id + " = new " + G(fq) + "();");
				_out.Peek().AddRange(lines);
				return id;
			}

			string EmitXamlLiteral(XElement e)
			{
				string text = e.Value.Trim();
				switch (e.Name.LocalName)
				{
					case "String": return WinUIValues.Literal(e.Value);
					case "Double": return "(double)" + WinUIValues.Convert(text, typeof(double), _r, ErrFor(e));
					case "Int32": return WinUIValues.Convert(text, typeof(int), _r, ErrFor(e));
					case "Boolean": return WinUIValues.Convert(text, typeof(bool), _r, ErrFor(e));
					case "Null": return "null";
				}
				throw Err(e, "The XAML directive element 'x:" + e.Name.LocalName + "' is not supported.");
			}

			void ProcessElement(XElement e, string v, string fq, bool isRoot)
			{
				string fieldModifier = (string)e.Attribute(XName.Get("FieldModifier", XamlNs));
				PushDefaultBindMode(e);
				bool isSetter = IsSetter(fq);
				if (isSetter) EmitSetterAttributes(e, v);
				// RequestedTheme goes last so the {ThemeResource} handlers are registered before the theme flips.
				foreach (XAttribute a in e.Attributes().OrderBy(IsRequestedTheme).Where(a => !isSetter || !IsSetterAttribute(a)))
					ProcessAttribute(e, a, v, fq, isRoot, fieldModifier);
				ProcessContent(e, v, fq);
				EmitUid(e, v, fq);
				PopDefaultBindMode();
			}

			void ProcessAttribute(XElement e, XAttribute a, string v, string fq, bool isRoot, string fieldModifier)
			{
				if (a.IsNamespaceDeclaration || Ignored(a.Name)) return;
				string ns = a.Name.NamespaceName;
				string local = a.Name.LocalName;
				string value = a.Value;
				if (ns == XamlNs)
				{
					switch (local)
					{
						case "Name": DeclareName(e, value, v, fq, isRoot, fieldModifier); return;
						case "Class": case "ClassModifier": case "Key": case "FieldModifier": case "Subclass": return;
						case "Uid": return;
						case "Phase": case "DefaultBindMode": case "DataType": return;
						case "Load": case "DeferLoadStrategy":
							return; // validated and emitted by TryEmitDeferred
						case "Bind":
							throw Err(e, "x:" + local + " is not supported yet; use {x:Bind} as a markup extension on a "
								+ "property or event attribute, and avoid x:Load / x:DeferLoadStrategy.");
					}
					throw Err(e, "The XAML directive 'x:" + local + "' is not supported.");
				}
				if (ns.Length > 0 && local.IndexOf('.') < 0)
					throw Err(e, "The attribute '" + a.Name + "' is not supported.");
				if (ns.Length == 0 && local == "Name")
				{
					DeclareName(e, value, v, fq, isRoot, fieldModifier);
					return;
				}

				int dot = local.IndexOf('.');
				if (dot > 0)
				{
					XName ownerName = XName.Get(local.Substring(0, dot), ns.Length == 0 ? e.GetDefaultNamespace().NamespaceName : ns);
					string owner = ResolveType(ownerName, e);
					string prop = local.Substring(dot + 1);
					Type pt = _r.GetAttachedSetterType(owner, prop);
					if (pt == null)
						throw Err(e, "'" + local + "' is not an attached property: " + owner + ".Set" + prop + " was not found.");
					if (IsXBind(value, e))
					{
						EmitXBindProperty(e, v, owner, prop, value, owner);
						return;
					}
					Emit(G(owner) + ".Set" + prop + "(" + v + ", " + ValueExpr(value, pt, e) + ");");
					return;
				}

				if (_r.IsEvent(fq, local))
				{
					if (IsXBind(value, e))
					{
						EmitXBindEvent(e, v, fq, local, value);
						return;
					}
					Emit(v + "." + local + " += " + _pageExpr + "." + value.Trim() + ";");
					return;
				}
				SetProperty(e, v, fq, local, value);
			}

			// x:FieldModifier is case-insensitive in the XAML compiler; NotPublic is the same as internal.
			static string FieldAccess(string modifier)
			{
				if (string.IsNullOrWhiteSpace(modifier)) return "";
				string text = modifier.Trim().ToLowerInvariant();
				return (text == "notpublic" ? "internal" : text) + " ";
			}

			void DeclareName(XElement e, string name, string v, string fq, bool isRoot, string modifier)
			{
				name = name.Trim();
				if (!(InTemplate ? _templateNames.Peek() : _names).Add(name)) throw Err(e, "The name '" + name + "' is already used in this XAML file.");
				if (_r.FindPropertyType(fq, "Name") != null && _r.IsWritable(fq, "Name"))
					Emit(v + ".Name = " + WinUIValues.Literal(name) + ";");
				else if (IsOpaque(fq))
				{
					_usesNameSetter = true;
					Emit("__GFSetName(" + v + ", " + WinUIValues.Literal(name) + ");");
				}
				else if (NamesThroughHook(fq))
					Emit(Runtime + ".SetName(" + v + ", " + WinUIValues.Literal(name) + ");");
				if (isRoot || InTemplate) return;
				foreach (List<string> open in _deferNames) open.Add(name);
				string mod = FieldAccess(modifier);
				_fields.Add(new[] { mod, G(fq), name });
				Emit("this." + name + " = " + v + ";");
			}

			void SetProperty(XElement e, string v, string fq, string prop, string text)
			{
				if (IsDeferredTemplateProperty(fq, prop) && _r.FindPropertyType(fq, prop) == null)
				{
					NoteDeferred(fq, prop);
					return;
				}
				if (InTemplate && IsXBind(text, e))
					throw Err(e, "{x:Bind} inside a ControlTemplate is not supported yet; use {TemplateBinding} or {Binding}.");
				if (IsTemplateBinding(text, e))
				{
					EmitTemplateBinding(e, v, fq, prop, text);
					return;
				}
				if (IsXBind(text, e))
				{
					EmitXBindProperty(e, v, fq, prop, text);
					return;
				}
				if (IsOpaque(fq))
				{
					EmitOpaqueProperty(e, v, fq, prop, text);
					return;
				}
				if (TryEmitDictionarySource(e, v, fq, prop, text)) return;
				Type pt = _r.FindPropertyType(fq, prop);
				if (pt == null) throw Err(e, "The property '" + prop + "' was not found on '" + fq + "'.");
				if (WinUIMarkupExtension.IsExtension(text.Trim()))
				{
					var me = WinUIMarkupExtension.Parse(text.Trim());
					if (LocalName(me.Name, e) == "Binding")
					{
						EmitBinding(e, v, fq, prop, me);
						return;
					}
				}
				if (TryEmitGridDefinitions(e, v, fq, prop, text)) return;
				if (!_r.IsWritable(fq, prop)) throw Err(e, "The property '" + prop + "' of '" + fq + "' is read-only.");
				_extensionTarget = new ExtensionTarget { Object = v, DeclaringFq = fq, Property = prop, PropertyType = pt };
				try { EmitPropertyAssignment(e, v, fq, prop, pt, text); }
				finally { _extensionTarget = null; }
			}

			// The markup-extension name without its prefix, after checking an x: prefix really is the XAML namespace.
			string LocalName(string name, XElement ctx)
			{
				int colon = name.IndexOf(':');
				if (colon < 0) return name;
				XNamespace ns = ctx.GetNamespaceOfPrefix(name.Substring(0, colon));
				// A prefix of a project or library namespace names a custom markup extension.
				if (ns != null && IsCustomNamespace(ns.NamespaceName)) return name;
				if (ns == null || ns.NamespaceName != XamlNs)
					throw Err(ctx, "The markup extension '" + name + "' is not supported.");
				return "x:" + name.Substring(colon + 1);
			}

			string ValueExpr(string text, Type type, XElement ctx)
			{
				string trimmed = text.Trim();
				if (type != null && type.FullName == "System.Type" && !WinUIMarkupExtension.IsExtension(trimmed))
					return TypeofExpr(text, ctx);
				if (WinUIMarkupExtension.IsExtension(trimmed))
					return ExtensionExpr(WinUIMarkupExtension.Parse(trimmed), type, ctx);
				if (text.StartsWith("{}", StringComparison.Ordinal)) text = text.Substring(2);
				return WinUIValues.Convert(text, type, _r, ErrFor(ctx));
			}

			string ExtensionExpr(WinUIMarkupExtension me, Type type, XElement ctx)
			{
				string name = LocalName(me.Name, ctx);
				switch (name)
				{
					case "StaticResource":
					case "ThemeResource":
						string key = me.Positional.Count > 0 ? me.Positional[0]
							: me.Named.Where(n => n.Key == "ResourceKey").Select(n => n.Value).FirstOrDefault();
						if (key == null) throw Err(ctx, "{" + name + "} needs a resource key.");
						if (name == "ThemeResource" && !_themeNoted)
						{
							_themeNoted = true;
							_g._messages.Add("{ThemeResource} on a property of an element follows theme changes; elsewhere (dictionaries, setters) "
								+ "it is resolved once, like {StaticResource}.");
						}
						_usesStaticResource = true;
						var args = new List<string> { WinUIValues.Literal(key) };
						for (int i = _scopes.Count - 1; i >= 0; i--) args.Add(_scopes[i]);
						string call = "__GFStaticResource(" + string.Join(", ", args) + ")";
						Type unwrapped = WinUIValues.Unwrap(type);
						// A Color resource is accepted where a Brush is expected, as the XAML parser does.
						if (unwrapped != null && unwrapped.FullName == Ui + ".Media.Brush")
							call = "__GFBrush(" + call + ")";
						return unwrapped == null || unwrapped.FullName == "System.Object" ? call : "(" + WinUIValues.Global(type) + ")" + call;
					case "CustomResource":
						return CustomResourceExpr(me, type, ctx);
					case "RelativeSource":
						string mode = me.Positional.Count > 0 ? me.Positional[0]
							: me.Named.Where(n => n.Key == "Mode").Select(n => n.Value).FirstOrDefault();
						if (mode != "Self" && mode != "TemplatedParent")
							throw Err(ctx, "{RelativeSource " + mode + "} is not supported: WinUI only has Self and TemplatedParent.");
						return "new " + Xaml + "Data.RelativeSource { Mode = " + Xaml
							+ "Data.RelativeSourceMode." + mode + " }";
					case "TemplateBinding":
						return BindingObject(ctx, me, true);
					case "x:Null":
						return "null";
					case "x:Bind":
						// {x:Bind Name} on a value that is not a binding target (AutomationProperties.LabeledBy, say) is the named
						// element of the page, once its x:Name was declared.
						string named = me.Positional.Count == 1 && me.Named.Count == 0 ? me.Positional[0].Trim() : null;
						if (named != null && !InTemplate && _names.Contains(named)) return "this." + named;
						throw Err(ctx, "{x:Bind} is only supported directly on a property or event attribute.");
					case "Binding":
						throw Err(ctx, "{Binding} can only be set directly on a property of a framework element.");
				}
				if (TryEmitCustomExtension(me, type, ctx, out string custom)) return custom;
				throw Err(ctx, "The markup extension '" + me.Name + "' is not supported.");
			}

			void EmitBinding(XElement e, string v, string fq, string prop, WinUIMarkupExtension me)
			{
				if (!IsOpaque(fq) && !_r.HasStaticMember(fq, prop + "Property"))
					throw Err(e, "'" + prop + "' on '" + fq + "' is not a dependency property and cannot be bound.");
				string bindingFq = Ui + ".Data.Binding";
				var inits = new List<string>();
				void Add(string key, string value)
				{
					if (key == "Path")
					{
						inits.Add("Path = new " + Xaml + "PropertyPath(" + WinUIValues.Literal(value) + ")");
						return;
					}
					Type pt = _r.FindPropertyType(bindingFq, key);
					if (pt == null || !_r.IsWritable(bindingFq, key))
						throw Err(e, "The binding property '" + key + "' is not supported.");
					string expr = ValueExpr(value, pt, e);
					inits.Add(key + " = " + expr);
				}
				if (me.Positional.Count > 0) Add("Path", me.Positional[0]);
				foreach (KeyValuePair<string, string> n in me.Named) Add(n.Key, n.Value);
				string init = inits.Count == 0 ? "()" : " { " + string.Join(", ", inits) + " }";
				Emit(Xaml + "Data.BindingOperations.SetBinding(" + v + ", " + G(fq) + "." + prop
					+ "Property, new " + Xaml + "Data.Binding" + init + ");");
			}

			// ---- content ----

			static string Normalize(string s) => Regex.Replace(s, @"\s+", " ");

			sealed class Item
			{
				internal XElement Element;
				internal string Text;
			}

			void ProcessContent(XElement e, string v, string fq)
			{
				var items = new List<Item>();
				var text = new StringBuilder();
				void Flush()
				{
					string t = Normalize(text.ToString());
					text.Clear();
					if (t.Trim().Length > 0) items.Add(new Item { Text = t });
				}
				foreach (XNode node in e.Nodes())
				{
					if (node is XText xt) { text.Append(xt.Value); continue; }
					if (!(node is XElement c)) continue;
					if (Ignored(c.Name)) continue;
					Flush();
					if (c.Name.LocalName.IndexOf('.') > 0 && c.Name.NamespaceName != XamlNs)
						ProcessPropertyElement(c, v, fq);
					else items.Add(new Item { Element = c });
				}
				Flush();
				if (items.Count == 0) return;
				bool onlyText = items.All(i => i.Text != null);
				if (onlyText && items.Count == 1) items[0].Text = items[0].Text.Trim();

				if (_r.DerivesFrom(fq, Ui + ".ResourceDictionary"))
				{
					foreach (Item i in items) AddKeyed(e, v, i);
					return;
				}
				if (!_r.TryGetContentProperty(fq, out string prop, out bool isCollection))
				{
					Type listItem = _r.ImplicitListItemType(fq);
					if (listItem == null)
						throw Err(e, "The type '" + fq + "' has no content property, so it cannot contain child content.");
					foreach (Item i in items) Emit(v + ".Add(" + CollectionItem(e, i, listItem) + ");");
					return;
				}
				AddContent(e, v, fq, prop, isCollection, items);
			}

			void AddKeyed(XElement owner, string target, Item item)
			{
				if (item.Element == null) throw Err(owner, "A resource dictionary cannot contain text.");
				string key = (string)item.Element.Attribute(XName.Get("Key", XamlNs));
				if (key == null) key = (string)item.Element.Attribute(XName.Get("Name", XamlNs));
				string keyExpr = key != null ? WinUIValues.Literal(key) : ImplicitKey(item.Element);
				if (keyExpr == null) throw Err(item.Element, "Every resource needs an x:Key.");
				Emit(target + "[" + keyExpr + "] = " + EmitObject(item.Element) + ";");
			}

			void AddContent(XElement owner, string v, string fq, string prop, bool isCollection, List<Item> items)
			{
				Type pt = _r.FindPropertyType(fq, prop);
				if (!isCollection || (items.Count == 1 && items[0].Element != null && CanAssign(items[0].Element, pt)
					&& _r.IsWritable(fq, prop)))
				{
					if (items.Count != 1)
						throw Err(owner, "The property '" + prop + "' of '" + fq + "' takes a single value.");
					if (!_r.IsWritable(fq, prop)) throw Err(owner, "The property '" + prop + "' of '" + fq + "' is read-only.");
					Item only = items[0];
					string expr = only.Element != null ? EmitValueElement(only.Element, pt) : ValueExpr(only.Text, pt, owner);
					Emit(v + "." + prop + " = " + expr + ";");
					return;
				}
				Type itemType = _r.CollectionItemType(fq, prop);
				foreach (Item i in items)
					Emit(v + "." + prop + ".Add(" + CollectionItem(owner, i, itemType) + ");");
			}

			bool IsResourceDictionary(Type t)
			{
				for (; t != null; t = t.BaseType)
					if (t.FullName == Ui + ".ResourceDictionary") return true;
				return false;
			}

			bool CanAssign(XElement child, Type target)
			{
				if (child.Name.NamespaceName == XamlNs) return false;
				string cfq;
				try { cfq = ResolveType(child.Name, child); }
				catch (XamlCodeGeneratorException) { return false; }
				return _r.IsAssignable(cfq, target);
			}

			string CollectionItem(XElement owner, Item i, Type itemType)
			{
				if (i.Element != null) return EmitValueElement(i.Element, itemType);
				string itemFull = itemType?.FullName;
				if (itemFull == Ui + ".Documents.Inline")
					return "new " + Xaml + "Documents.Run { Text = " + WinUIValues.Literal(i.Text) + " }";
				if (itemFull == "System.Object" || itemFull == "System.String") return WinUIValues.Literal(i.Text);
				throw Err(owner, "Text cannot be added to a collection of '" + itemFull + "'.");
			}

			void ProcessPropertyElement(XElement c, string v, string fq)
			{
				string local = c.Name.LocalName;
				int dot = local.IndexOf('.');
				string ownerFq = ResolveType(XName.Get(local.Substring(0, dot), c.Name.NamespaceName), c);
				string prop = local.Substring(dot + 1);
				// A property element of a base type on a project-declared type (whose bases the generator cannot see) is
				// taken as inherited when the named base type has such a property; the C# compiler checks the rest.
				Type inherited = ownerFq != fq && IsOpaque(fq) ? _r.FindPropertyType(ownerFq, prop) : null;
				bool attached = ownerFq != fq && !_r.DerivesFrom(fq, ownerFq) && inherited == null;
				Type pt = attached ? null : _r.FindPropertyType(fq, prop) ?? inherited;
				bool opaque = !attached && pt == null && IsOpaque(fq);
				if (pt == null && !attached && !opaque)
					throw Err(c, "The property '" + prop + "' was not found on '" + fq + "'.");

				var items = new List<Item>();
				var text = new StringBuilder();
				foreach (XNode node in c.Nodes())
				{
					if (node is XText xt) text.Append(xt.Value);
					else if (node is XElement child && !Ignored(child.Name))
					{
						string t = Normalize(text.ToString());
						text.Clear();
						if (t.Trim().Length > 0) items.Add(new Item { Text = t });
						items.Add(new Item { Element = child });
					}
				}
				string last = Normalize(text.ToString());
				if (last.Trim().Length > 0) items.Add(new Item { Text = last });
				if (items.Count == 0) return;
				if (items.Count == 1 && items[0].Text != null) items[0].Text = items[0].Text.Trim();
				// Element text is literal: a brace there (JSON, say) does not start a markup extension.
				foreach (Item i in items)
					if (i.Text != null && i.Text.TrimStart().StartsWith("{", StringComparison.Ordinal)
						&& !i.Text.TrimStart().StartsWith("{}", StringComparison.Ordinal))
						i.Text = "{}" + i.Text.TrimStart();
				if (opaque)
				{
					EmitOpaquePropertyElement(c, v, fq, prop, items);
					return;
				}
				if (attached)
				{
					// A settable attached property takes its single child as the value; a get-only one is a collection.
					if (TryEmitAttachedPropertyElement(c, v, ownerFq, prop)) return;
					if (TryAttachedCollection(c, v, fq, ownerFq, prop, items)) return;
					throw Err(c, "'" + local + "' is not a property of '" + fq + "'.");
				}

				bool singleDictionary = items.Count == 1 && items[0].Element != null && CanAssign(items[0].Element, pt);
				if (!singleDictionary && IsResourceDictionary(pt))
				{
					foreach (Item i in items) AddKeyed(c, v + "." + prop, i);
					return;
				}
				if (pt.FullName != null && pt.FullName.StartsWith("System.Collections.Generic.IDictionary`2", StringComparison.Ordinal))
				{
					foreach (Item i in items) AddKeyed(c, v + "." + prop, i);
					return;
				}
				string member = inherited != null && _r.FindPropertyType(fq, prop) == null ? ownerFq : fq;
				bool isCollection = _r.CollectionItemType(member, prop) != null;
				AddContent(c, v, member, prop, isCollection, items);
			}
		}
	}
}
