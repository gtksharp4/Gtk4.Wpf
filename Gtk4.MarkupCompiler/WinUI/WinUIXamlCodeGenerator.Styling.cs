using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	/// <summary>
	/// Styling: <c>Style</c> and <c>Setter</c> (property names resolved against the target type), control templates as
	/// factories (each application builds a fresh tree with its own name scope), <c>TemplateBinding</c>, visual state
	/// groups and storyboard paths.
	/// </summary>
	public sealed partial class WinUIXamlCodeGenerator
	{
		const string Runtime = "global::Microsoft.UI.Xaml.Markup.GtkTemplateRuntime";

		sealed partial class Session
		{
			// The TargetType of the Style being processed: its setters name properties of it.
			readonly Stack<string> _styleTargets = new Stack<string>();

			// One name scope per template being generated: names are unique inside it and create no fields.
			readonly Stack<HashSet<string>> _templateNames = new Stack<HashSet<string>>();

			// The element type of every x:Name of the template being generated (for typed visual state setters).
			readonly Stack<Dictionary<string, string>> _templateNameTypes = new Stack<Dictionary<string, string>>();

			bool InTemplate => _templateNames.Count > 0;

			// ---- type names ----

			string ResolveTypeName(string text, XElement ctx)
			{
				string t = text.Trim();
				int colon = t.IndexOf(':');
				XNamespace ns;
				string local;
				if (colon < 0)
				{
					ns = ctx.GetDefaultNamespace();
					local = t;
				}
				else
				{
					ns = ctx.GetNamespaceOfPrefix(t.Substring(0, colon));
					local = t.Substring(colon + 1);
					if (ns == null) throw Err(ctx, "The prefix of '" + text + "' is not declared.");
				}
				return ResolveType(ns + local, ctx);
			}

			string TypeofExpr(string text, XElement ctx) => "typeof(" + G(ResolveTypeName(text, ctx)) + ")";

			// ---- Style ----

			// The fully-qualified target type when <paramref name="fq"/> is a Style, else null.
			string StyleTarget(XElement e, string fq)
			{
				if (fq != Ui + ".Style") return null;
				string target = (string)e.Attribute("TargetType");
				return target == null ? null : ResolveTypeName(target, e);
			}

			// The key of a resource without x:Key: an implicit style is keyed by its target type.
			string ImplicitKey(XElement element)
			{
				if (element.Name.NamespaceName == XamlNs) return null;
				if (element.Attribute(XName.Get("Key", XamlNs)) != null || element.Attribute(XName.Get("Name", XamlNs)) != null)
					return null;
				string fq = ResolveType(element.Name, element);
				if (fq != Ui + ".Style") return null;
				string target = (string)element.Attribute("TargetType");
				return target == null ? null : TypeofExpr(target, element);
			}

			// ---- Setter ----

			bool IsSetter(string fq) => fq == Ui + ".Setter";

			static bool IsSetterAttribute(XAttribute a)
				=> a.Name.NamespaceName.Length == 0 && (a.Name.LocalName == "Property" || a.Name.LocalName == "Value"
					|| a.Name.LocalName == "Target");

			// Property, Value and Target of a Setter, emitted together because the value's type is the property's.
			void EmitSetterAttributes(XElement e, string v)
			{
				string prop = (string)e.Attribute("Property");
				string value = (string)e.Attribute("Value");
				string target = (string)e.Attribute("Target");
				Type valueType = null;
				if (prop != null)
				{
					if (_styleTargets.Count == 0)
						throw Err(e, "Setter.Property is only valid inside a Style; a visual state setter uses Target.");
					string dp = SetterProperty(e, prop.Trim(), _styleTargets.Peek(), out valueType);
					Emit(v + ".Property = " + dp + ";");
				}
				else if (target != null)
				{
					target = target.Trim();
					Emit(v + ".Target = new " + WinUIValues.Xaml + "TargetPropertyPath { Path = new " + WinUIValues.Xaml
						+ "PropertyPath(" + WinUIValues.Literal(target) + ") };");
					valueType = TargetPropertyType(target);
				}
				else if (value != null)
					throw Err(e, "A Setter with a Value needs a Property (in a Style) or a Target (in a visual state).");
				if (value != null)
					Emit(v + ".Value = " + SetterValue(value, valueType, e) + ";");
			}

			// "Name.Property" of a visual state setter: typed when the element is in the template and the property is plain.
			Type TargetPropertyType(string target)
			{
				if (_templateNameTypes.Count == 0 || !PropertyPathResolverSplit(target, out string name, out string path)) return null;
				if (path.IndexOfAny(new[] { '(', '.' }) >= 0) return null;
				return _templateNameTypes.Peek().TryGetValue(name, out string fq) ? _r.FindPropertyType(fq, path) : null;
			}

			static bool PropertyPathResolverSplit(string target, out string name, out string path)
			{
				int depth = 0;
				for (int i = 0; i < target.Length; i++)
				{
					char c = target[i];
					if (c == '(') depth++;
					else if (c == ')') depth--;
					else if (c == '.' && depth == 0)
					{
						name = target.Substring(0, i);
						path = target.Substring(i + 1);
						return name.Length > 0 && path.Length > 0;
					}
				}
				name = path = null;
				return false;
			}

			// The C# expression of the dependency property a Style setter names ("Background", "Grid.Row") and its value type.
			string SetterProperty(XElement e, string prop, string targetFq, out Type valueType)
			{
				string owner = targetFq;
				string name = prop;
				int dot = prop.LastIndexOf('.');
				if (dot > 0)
				{
					owner = ResolveTypeName(prop.Substring(0, dot), e);
					name = prop.Substring(dot + 1);
				}
				valueType = _r.FindPropertyType(owner, name) ?? _r.GetAttachedSetterType(owner, name);
				if (valueType == null && !IsOpaque(owner))
					throw Err(e, "'" + prop + "' is not a property of '" + owner + "'.");
				if (!IsOpaque(owner) && !_r.HasStaticMember(owner, name + "Property"))
					throw Err(e, "'" + prop + "' is not a dependency property, so a Style cannot set it.");
				return G(owner) + "." + name + "Property";
			}

			string SetterValue(string text, Type type, XElement e)
			{
				string trimmed = text.Trim();
				if (WinUIMarkupExtension.IsExtension(trimmed))
				{
					var me = WinUIMarkupExtension.Parse(trimmed);
					string name = LocalName(me.Name, e);
					if (name == "TemplateBinding" || name == "Binding")
						return BindingObject(e, me, name == "TemplateBinding");
					return ExtensionExpr(me, type ?? typeof(object), e);
				}
				return type == null ? WinUIValues.Literal(text.StartsWith("{}", StringComparison.Ordinal) ? text.Substring(2) : text)
					: ValueExpr(text, type, e);
			}

			// ---- TemplateBinding ----

			string BindingObject(XElement e, WinUIMarkupExtension me, bool templated)
			{
				var inits = new List<string>();
				string path = me.Positional.Count > 0 ? me.Positional[0] : null;
				foreach (KeyValuePair<string, string> n in me.Named)
				{
					if (n.Key == "Path") path = n.Value;
					else if (templated) throw Err(e, "{TemplateBinding} takes only a property name.");
					else
					{
						Type pt = _r.FindPropertyType(Ui + ".Data.Binding", n.Key);
						if (pt == null || !_r.IsWritable(Ui + ".Data.Binding", n.Key))
							throw Err(e, "The binding property '" + n.Key + "' is not supported.");
						inits.Add(n.Key + " = " + ValueExpr(n.Value, pt, e));
					}
				}
				if (templated && path == null) throw Err(e, "{TemplateBinding} needs a property name.");
				if (path != null)
					inits.Insert(0, "Path = new " + WinUIValues.Xaml + "PropertyPath(" + WinUIValues.Literal(path) + ")");
				if (templated)
				{
					inits.Add("Mode = " + WinUIValues.Xaml + "Data.BindingMode.OneWay");
					inits.Add("RelativeSource = new " + WinUIValues.Xaml + "Data.RelativeSource { Mode = " + WinUIValues.Xaml
						+ "Data.RelativeSourceMode.TemplatedParent }");
				}
				return "new " + WinUIValues.Xaml + "Data.Binding { " + string.Join(", ", inits) + " }";
			}

			bool IsTemplateBinding(string text, XElement ctx)
			{
				string trimmed = text.Trim();
				return WinUIMarkupExtension.IsExtension(trimmed)
					&& LocalName(WinUIMarkupExtension.Parse(trimmed).Name, ctx) == "TemplateBinding";
			}

			void EmitTemplateBinding(XElement e, string v, string fq, string prop, string text)
			{
				if (!IsOpaque(fq) && !_r.HasStaticMember(fq, prop + "Property"))
					throw Err(e, "'" + prop + "' on '" + fq + "' is not a dependency property and cannot be bound.");
				string binding = BindingObject(e, WinUIMarkupExtension.Parse(text.Trim()), true);
				Emit(WinUIValues.Xaml + "Data.BindingOperations.SetBinding(" + v + ", " + G(fq) + "." + prop + "Property, "
					+ binding + ");");
			}

			// Properties a template may bind that need types a later wave adds (DataTemplate): skipped with a note.
			bool IsDeferredTemplateProperty(string fq, string prop)
				=> (fq == Ui + ".Controls.ContentPresenter" || fq == Ui + ".Controls.ContentControl")
					&& (prop == "ContentTemplate" || prop == "ContentTemplateSelector" || prop == "ContentTransitions");

			void NoteDeferred(string fq, string prop)
				=> _g._messages.Add("'" + prop + "' on " + fq + " is skipped: DataTemplate is not available yet.");

			// ---- ControlTemplate ----

			bool IsControlTemplate(string fq) => fq == Ui + ".Controls.ControlTemplate";

			// A control template is a factory: each application of it runs the generated lambda, which builds a new tree.
			string EmitControlTemplate(XElement e, string fq)
			{
				var children = e.Elements().Where(c => !Ignored(c.Name)).ToList();
				if (children.Count != 1 || children[0].Name.LocalName.IndexOf('.') > 0)
					throw Err(e, "A ControlTemplate must contain exactly one root element.");
				foreach (XAttribute a in e.Attributes())
				{
					if (a.IsNamespaceDeclaration || Ignored(a.Name)) continue;
					if (a.Name.NamespaceName == XamlNs && (a.Name.LocalName == "Key" || a.Name.LocalName == "Name")) continue;
					if (a.Name.NamespaceName.Length == 0 && a.Name.LocalName == "TargetType") continue;
					throw Err(e, "The attribute '" + a.Name.LocalName + "' is not supported on a ControlTemplate.");
				}
				string target = (string)e.Attribute("TargetType");
				string targetExpr = target == null ? "typeof(" + G(Ui + ".Controls.Control") + ")" : TypeofExpr(target, e);
				string id = "__e" + (++_counter);
				string owner = "__owner" + _counter;

				var types = new Dictionary<string, string>(StringComparer.Ordinal);
				foreach (XElement d in children[0].DescendantsAndSelf())
				{
					string n = (string)d.Attribute(XName.Get("Name", XamlNs)) ?? (string)d.Attribute("Name");
					if (n == null || d.Name.LocalName.IndexOf('.') > 0 || d.Name.NamespaceName == XamlNs) continue;
					try { types[n.Trim()] = ResolveType(d.Name, d); }
					catch (XamlCodeGeneratorException) { }
				}
				var lines = new List<string>();
				_out.Push(lines);
				_templateNames.Push(new HashSet<string>(StringComparer.Ordinal));
				_templateNameTypes.Push(types);
				string root;
				try { root = EmitObject(children[0]); }
				finally
				{
					_templateNameTypes.Pop();
					_templateNames.Pop();
					_out.Pop();
				}
				Emit("var " + id + " = " + Runtime + ".CreateControlTemplate(" + targetExpr + ", " + owner + " =>");
				Emit("{");
				_out.Peek().AddRange(lines.Select(l => "\t" + l));
				Emit("\treturn " + root + ";");
				Emit("});");
				return id;
			}

			// ---- attached collection properties (VisualStateManager.VisualStateGroups) ----

			bool TryAttachedCollection(XElement c, string v, string fq, string ownerFq, string prop, List<Item> items)
			{
				Type getter = _r.GetAttachedGetterType(ownerFq, prop);
				if (getter == null) return false;
				foreach (Item i in items)
				{
					if (i.Element == null) throw Err(c, "'" + c.Name.LocalName + "' cannot contain text.");
					Emit(G(ownerFq) + ".Get" + prop + "(" + v + ").Add(" + EmitObject(i.Element) + ");");
				}
				return true;
			}

			// An object without a writable Name (a visual state or group) is named through the runtime hook.
			bool NamesThroughHook(string fq)
				=> !_r.IsWritable(fq, "Name") && _r.DerivesFrom(fq, Ui + ".DependencyObject")
					&& !_r.DerivesFrom(fq, Ui + ".FrameworkElement");
		}
	}
}
