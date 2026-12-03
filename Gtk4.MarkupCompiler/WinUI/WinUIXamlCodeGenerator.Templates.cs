using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		// DataTemplate and ItemsPanelTemplate. Each template becomes a nested class that builds a fresh element tree
		// per call (its own x:Name fields, its own compiled-binding engine), handed to the template through
		// Microsoft.UI.Xaml.Internal.TemplateFactories.Set (internal API reached by reflection, because generated
		// code lives in the user's assembly and the real public surface has no way to attach a factory).
		sealed partial class Session
		{
			const string DataTemplateFq = Ui + ".DataTemplate";
			const string ItemsPanelTemplateFq = Ui + ".Controls.ItemsPanelTemplate";

			// The C# expression of the page instance (the object whose handlers and resources a template reaches).
			string _pageExpr = "this";

			// The root of {x:Bind} paths: the page, or the data item inside a data template.
			string _xbindRoot = "this";

			// The page type, for the owner field of a template class.
			string _ownerType;

			// Shared by a session and the template sessions it spawns, so nested classes get unique names.
			int[] _templateIds = new int[1];

			bool _usesTemplate;
			readonly List<List<string>> _nestedTemplates = new List<List<string>>();

			static bool IsTemplateType(string fq) => fq == DataTemplateFq || fq == ItemsPanelTemplateFq;

			string EmitTemplate(XElement e, string fq)
			{
				foreach (XAttribute a in e.Attributes())
				{
					if (a.IsNamespaceDeclaration || Ignored(a.Name)) continue;
					bool xaml = a.Name.NamespaceName == XamlNs;
					if (xaml && (a.Name.LocalName == "Key" || a.Name.LocalName == "DataType" || a.Name.LocalName == "Uid")) continue;
					throw Err(e, "The attribute '" + a.Name.LocalName + "' is not supported on a template.");
				}
				var content = e.Elements().Where(c => !Ignored(c.Name)).ToList();
				if (content.Count != 1)
					throw Err(e, "A template needs exactly one root element, not " + content.Count + ".");
				string dataTypeToken = (string)e.Attribute(XName.Get("DataType", XamlNs));
				string dataType = dataTypeToken == null ? null : TypeOf(dataTypeToken, e);
				if (fq == ItemsPanelTemplateFq) dataType = null;

				int id = ++_templateIds[0];
				string cls = "__GFTpl" + id;
				var sub = new Session(_g, content[0], cls)
				{
					_pageExpr = "__owner",
					_xbindRoot = "__item",
					_ownerType = _ownerType ?? G(_class),
					_templateIds = _templateIds,
				};
				sub._ignored.UnionWith(_ignored);
				_nestedTemplates.Add(sub.RunTemplate(dataType, fq == DataTemplateFq, _scopes.Count));
				_usesTemplate = true;
				string scopes = _scopes.Count == 0 ? "null" : "new object[] { " + string.Join(", ", _scopes) + " }";
				return "__GFTemplate(new " + G(fq) + "(), () => new " + cls + "(" + _pageExpr + ", " + scopes + ").Build())";
			}

			// The nested class that builds the content tree of one template.
			List<string> RunTemplate(string dataType, bool isDataTemplate, int outerScopes)
			{
				string rootFq = ResolveType(_root.Name, _root);
				var body = new List<string>();
				_out.Push(body);
				for (int i = 0; i < outerScopes; i++) _scopes.Add("__outerScopes[" + i + "]");
				_rootFq = rootFq;
				string expr = EmitObject(_root);
				_out.Pop();
				if (!_r.DerivesFrom(rootFq, Ui + ".FrameworkElement") && isDataTemplate)
					throw Err(_root, "The root of a data template must be a FrameworkElement, not '" + rootFq + "'.");
				if (_usesXBind && dataType == null)
					throw Err(_root, "{x:Bind} inside a template needs x:DataType on the template.");

				if (_usesXBind)
					_fields.Add(new[] { "", "__GFBindings", "Bindings" });
				var lines = new List<string>();
				lines.Add("sealed class " + _class);
				lines.Add("{");
				lines.Add("\treadonly " + _ownerType + " __owner;");
				lines.Add("\tglobal::Microsoft.UI.Xaml.FrameworkElement __rootElement;");
				if (dataType != null)
				{
					lines.Add("\t" + dataType + " __item { get { return __rootElement != null && __rootElement.DataContext is "
						+ dataType + " ? (" + dataType + ")__rootElement.DataContext : default(" + dataType + "); } }");
				}
				if (_fields.Count > 0)
				{
					lines.Add("#pragma warning disable 0169, 0414, 0649");
					foreach (string[] f in _fields)
						lines.Add("\t" + f[0] + f[1] + " " + f[2] + ";");
					lines.Add("#pragma warning restore 0169, 0414, 0649");
				}
				lines.Add("\treadonly object[] __outerScopes;");
				lines.Add("\tpublic " + _class + "(" + _ownerType + " owner, object[] scopes) { __owner = owner; __outerScopes = scopes; }");
				lines.Add("\tpublic global::Microsoft.UI.Xaml.DependencyObject Build()");
				lines.Add("\t{");
				if (_usesXBind)
					lines.Add("\t\tthis.Bindings = new __GFBindings();");
				foreach (string line in body)
					lines.Add("\t\t" + line);
				lines.Add("\t\tvar __built = " + expr + ";");
				if (isDataTemplate)
				{
					lines.Add("\t\t__rootElement = __built;");
					if (_usesXBind)
					{
						lines.Add("\t\t__built.DataContextChanged += (__s, __a) => this.Bindings.Update();");
						lines.Add("\t\t__built.Unloaded += (__s, __a) => this.Bindings.StopTracking();");
						lines.Add("\t\t__built.Loaded += (__s, __a) => this.Bindings.Initialize();");
						lines.Add("\t\tthis.Bindings.Initialize();");
					}
				}
				lines.Add("\t\treturn __built;");
				lines.Add("\t}");
				var sb = new StringBuilder();
				AppendXBindMembers(sb, "");
				if (_usesStaticResource) AppendResourceHelper(sb, "");
				AppendTemplateMembers(sb, "");
				foreach (string l in sb.ToString().Replace("\r\n", "\n").TrimEnd('\n').Split('\n'))
					if (l.Length > 0) lines.Add(l);
				lines.Add("}");
				return lines;
			}

			// The nested template classes and the helper that attaches their factories.
			void AppendTemplateMembers(StringBuilder sb, string ind)
			{
				if (!_usesTemplate) return;
				string[] helper =
				{
					"static T __GFTemplate<T>(T template, global::System.Func<global::Microsoft.UI.Xaml.DependencyObject> factory)",
					"\twhere T : global::Microsoft.UI.Xaml.FrameworkTemplate",
					"{",
					"\tglobal::System.Type factories = typeof(global::Microsoft.UI.Xaml.FrameworkTemplate).Assembly",
					"\t\t.GetType(\"Microsoft.UI.Xaml.Internal.TemplateFactories\", true);",
					"\tfactories.GetMethod(\"Set\").Invoke(null, new object[] { template, factory });",
					"\treturn template;",
					"}",
				};
				foreach (string l in helper) sb.Append(ind).Append('\t').Append(l).Append('\n');
				foreach (List<string> nested in _nestedTemplates)
					foreach (string l in nested) sb.Append(ind).Append('\t').Append(l).Append('\n');
			}
		}
	}
}
