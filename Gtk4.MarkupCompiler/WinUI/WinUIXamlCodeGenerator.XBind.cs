using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		static readonly Dictionary<string, string> _xamlPrimitives = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			["String"] = "string", ["Int32"] = "int", ["Int64"] = "long", ["Int16"] = "short", ["Byte"] = "byte",
			["Double"] = "double", ["Single"] = "float", ["Boolean"] = "bool", ["Object"] = "object", ["Char"] = "char",
			["UInt32"] = "uint", ["UInt64"] = "ulong", ["UInt16"] = "ushort",
		};

		// Compiled bindings, project-declared types and the generated binding engine.
		sealed partial class Session
		{
			readonly HashSet<string> _opaque = new HashSet<string>(StringComparer.Ordinal);
			readonly List<string> _bindModes = new List<string>();
			readonly Dictionary<string, int> _handlers = new Dictionary<string, int>(StringComparer.Ordinal);
			readonly List<string[]> _handlerDefs = new List<string[]>();
			string _rootFq;
			bool _usesXBind;
			bool _usesSet;
			bool _usesNameSetter;

			// ---- project-declared types ----

			static bool IsFrameworkNamespace(string ns)
				=> ns.StartsWith("Microsoft.UI.", StringComparison.Ordinal) || ns == "Microsoft.UI"
					|| ns.StartsWith("Windows.", StringComparison.Ordinal) || ns == "System" || ns.StartsWith("System.", StringComparison.Ordinal);

			// A type of a using:/clr-namespace: namespace that no reference declares belongs to the project itself. Its
			// members are unknown to the generator, so it is created with its default constructor and its attributes
			// go through typed C# lambdas; the C# compiler checks them.
			bool TryProjectType(XName name, IReadOnlyList<string> nss, out string fq)
			{
				fq = null;
				if (nss == null || name.NamespaceName == PresentationNs) return false;
				if (nss.Any(IsFrameworkNamespace)) return false;
				fq = nss[0] + "." + name.LocalName;
				_opaque.Add(fq);
				return true;
			}

			bool IsOpaque(string fq) => fq != null && _opaque.Contains(fq);

			void EmitOpaqueProperty(XElement e, string v, string fq, string prop, string text)
			{
				string trimmed = text.Trim();
				string probe = v + "." + prop;
				string value;
				if (WinUIMarkupExtension.IsExtension(trimmed))
				{
					var me = WinUIMarkupExtension.Parse(trimmed);
					if (LocalName(me.Name, e) == "Binding")
					{
						EmitBinding(e, v, fq, prop, me);
						return;
					}
					_extensionTarget = new ExtensionTarget { Object = v, DeclaringFq = fq, Property = prop, PropertyType = null };
					try { value = ExtensionExpr(me, typeof(object), e); }
					finally { _extensionTarget = null; }
				}
				else
				{
					value = WinUIValues.Literal(text.StartsWith("{}", StringComparison.Ordinal) ? text.Substring(2) : text);
				}
				_usesSet = true;
				Emit("__GFSet(() => " + probe + ", __x => " + probe + " = __x, " + value + ");");
			}

			// A property element of a project type, <local:Control.Prop>...</local:Control.Prop>: one unkeyed child is
			// assigned, keyed children are indexed in and other children added; the C# compiler checks which applies.
			void EmitOpaquePropertyElement(XElement c, string v, string fq, string prop, List<Item> items)
			{
				string target = v + "." + prop;
				if (items.Count == 1 && items[0].Text != null)
				{
					EmitOpaqueProperty(c, v, fq, prop, items[0].Text);
					return;
				}
				bool single = items.Count == 1 && items[0].Element.Attribute(XName.Get("Key", XamlNs)) == null;
				foreach (Item i in items)
				{
					if (i.Element == null) throw Err(c, "The property '" + prop + "' of '" + fq + "' cannot mix text and elements.");
					if (single) Emit(target + " = " + EmitObject(i.Element) + ";");
					else if (i.Element.Attribute(XName.Get("Key", XamlNs)) != null) AddKeyed(c, target, i);
					else Emit(target + ".Add(" + EmitObject(i.Element) + ");");
				}
			}

			// ---- x:DefaultBindMode ----

			void PushDefaultBindMode(XElement e)
			{
				string mode = (string)e.Attribute(XName.Get("DefaultBindMode", XamlNs));
				_bindModes.Add(mode);
			}

			void PopDefaultBindMode() => _bindModes.RemoveAt(_bindModes.Count - 1);

			string CurrentDefaultBindMode()
			{
				for (int i = _bindModes.Count - 1; i >= 0; i--)
					if (_bindModes[i] != null) return _bindModes[i].Trim();
				return "OneTime";
			}

			// ---- {x:Bind} ----

			bool IsXBind(string text, XElement ctx)
				=> WinUIMarkupExtension.IsExtension(text.Trim())
					&& LocalName(WinUIMarkupExtension.Parse(text.Trim()).Name, ctx) == "x:Bind";

			string TypeOf(string token, XElement ctx)
			{
				token = token.Trim();
				int colon = token.IndexOf(':');
				if (colon < 0)
				{
					if (token.IndexOf('.') >= 0) return "global::" + token;
					return G(ResolveType(XName.Get(token, ctx.GetDefaultNamespace().NamespaceName), ctx));
				}
				string prefix = token.Substring(0, colon);
				string name = token.Substring(colon + 1);
				XNamespace ns = ctx.GetNamespaceOfPrefix(prefix);
				if (ns == null) throw Err(ctx, "The XML prefix '" + prefix + "' is not declared.");
				if (ns.NamespaceName == XamlNs)
				{
					if (_xamlPrimitives.TryGetValue(name, out string primitive)) return primitive;
					throw Err(ctx, "The type 'x:" + name + "' is not supported in a binding path.");
				}
				return G(ResolveType(XName.Get(name, ns.NamespaceName), ctx));
			}

			XBindExtension ParseXBind(XElement e, string text)
			{
				try { return XBindExtension.Parse(text.Trim()); }
				catch (XamlCodeGeneratorException ex) { throw Err(e, ex.Message); }
			}

			void EmitXBindProperty(XElement e, string v, string fq, string prop, string text, string attached = null)
			{
				XBindExtension x = ParseXBind(e, text);
				bool opaque = attached == null && IsOpaque(fq);
				Type pt = attached != null ? _r.GetAttachedSetterType(attached, prop) : opaque ? null : _r.FindPropertyType(fq, prop);
				if (!opaque && pt == null) throw Err(e, "The property '" + prop + "' was not found on '" + fq + "'.");
				if (attached == null && !opaque && !_r.IsWritable(fq, prop))
					throw Err(e, "The property '" + prop + "' of '" + fq + "' is read-only and cannot be bound.");

				string mode = CurrentDefaultBindMode();
				string converter = null, parameter = "null", language = null, fallback = null, targetNull = null;
				string bindBack = null;
				bool explicitTrigger = false;
				foreach (KeyValuePair<string, string> n in x.Named)
				{
					switch (n.Key)
					{
						case "Mode": mode = n.Value.Trim(); break;
						case "Converter": converter = ValueExpr(n.Value, typeof(object), e); break;
						case "ConverterParameter": parameter = ValueExpr(n.Value, typeof(object), e); break;
						case "ConverterLanguage": language = WinUIValues.Literal(n.Value); break;
						case "FallbackValue": fallback = OptionValue(n.Value, pt, e); break;
						case "TargetNullValue": targetNull = OptionValue(n.Value, pt, e); break;
						case "BindBack": bindBack = n.Value.Trim(); break;
						case "UpdateSourceTrigger":
							string trigger = n.Value.Trim();
							if (trigger == "Explicit") explicitTrigger = true;
							else if (trigger != "Default" && trigger != "PropertyChanged" && trigger != "LostFocus")
								throw Err(e, "The UpdateSourceTrigger '" + trigger + "' is not supported.");
							break;
						default:
							throw Err(e, "The {x:Bind} option '" + n.Key + "' is not supported.");
					}
				}
				int modeValue = mode == "OneTime" || mode == "Default" ? 0 : mode == "OneWay" ? 1 : mode == "TwoWay" ? 2 : -1;
				if (modeValue < 0) throw Err(e, "The binding mode '" + mode + "' is not valid.");

				var translator = new XBindPathTranslator(t => TypeOf(t, e), ErrFor(e)) { Root = _xbindRoot };
				string path = translator.Translate(x.Path ?? "");
				string id = "__b" + (++_counter);
				string dpRef = G(attached ?? fq) + "." + prop + "Property";
				bool hasDp = !opaque && _r.HasStaticMember(attached ?? fq, prop + "Property");
				bool twoWayTarget = modeValue == 2 && (hasDp || opaque);

				var init = new List<string> { "Mode = " + modeValue, "Get = () => (object)" + path };
				if (explicitTrigger) init.Add("Explicit = true");
				if (modeValue != 0 && translator.Steps.Count > 0)
					init.Add("Steps = new[] { " + string.Join(", ", translator.Steps.Select(s =>
						"new __GFBindings.Step { Owner = () => (object)" + s.Key + ", Name = " + WinUIValues.Literal(s.Value)
						+ " }")) + " }");
				if (twoWayTarget) init.Add("Target = " + v + ", Property = " + dpRef);
				if (hasDp) init.Add("Reset = () => " + v + ".ClearValue(" + dpRef + ")");
				if (fallback != null) init.Add("Fallback = () => (object)(" + fallback + ")");
				if (targetNull != null) init.Add("TargetNull = () => (object)(" + targetNull + ")");
				if (converter != null)
				{
					string call = "((" + Xaml + "Data.IValueConverter)(" + converter + "))";
					string lang = (language ?? "null") + " ?? global::System.Globalization.CultureInfo.CurrentUICulture.Name";
					init.Add("Convert = (__v, __t) => " + call + ".Convert(__v, __t, " + parameter + ", " + lang + ")");
					init.Add("ConvertBack = (__v, __t) => " + call + ".ConvertBack(__v, __t, " + parameter + ", " + lang + ")");
				}
				_usesXBind = true;
				Emit("var " + id + " = new __GFBindings.Entry { " + string.Join(", ", init) + " };");
				string read = v + "." + prop;
				string writeTo = read + " = __x";
				if (attached != null)
				{
					read = G(attached) + ".Get" + prop + "(" + v + ")";
					writeTo = G(attached) + ".Set" + prop + "(" + v + ", __x)";
				}
				Emit(id + ".Write = (__v, __s) => " + id + ".Assign(() => " + read + ", __x => " + writeTo + ", __v, __s);");
				if (modeValue == 2)
				{
					if (!twoWayTarget)
						throw Err(e, "A TwoWay {x:Bind} needs '" + prop + "' on '" + fq + "' to be a dependency property.");
					if (bindBack != null)
					{
						string back = translator.Translate(bindBack);
						int dot = back.LastIndexOf('.');
						string owner = dot < 0 ? _xbindRoot : back.Substring(0, dot);
						string method = dot < 0 ? back : back.Substring(dot + 1);
						bool isThis = owner.StartsWith(_xbindRoot, StringComparison.Ordinal);
						Emit(id + ".Back = () => " + id + ".CallBack(" + (isThis ? "(object)" + owner : "null") + ", "
							+ (isThis ? "null" : "typeof(" + owner + ")") + ", " + WinUIValues.Literal(method) + ");");
					}
					else
					{
						if (path == _xbindRoot || path.EndsWith(")", StringComparison.Ordinal))
							throw Err(e, "A TwoWay {x:Bind} needs a writable property path or a BindBack method.");
						Emit(id + ".Back = () => " + id + ".AssignBack(() => " + path + ", __x => " + path + " = __x);");
					}
				}
				else if (bindBack != null)
					throw Err(e, "BindBack is only used by a TwoWay binding.");
				Emit("this.Bindings.Add(" + id + ");");
			}

			string OptionValue(string text, Type pt, XElement e)
				=> pt != null ? ValueExpr(text, pt, e) : ValueExpr(text, typeof(object), e);

			void EmitXBindEvent(XElement e, string v, string fq, string ev, string text)
			{
				XBindExtension x = ParseXBind(e, text);
				if (x.Named.Count > 0)
					throw Err(e, "An event binding takes only a method path, not '" + x.Named[0].Key + "'.");
				Type handler = _r.FindEventHandlerType(fq, ev);
				if (handler == null)
					throw Err(e, "The event '" + ev + "' on '" + fq + "' must be a known event to bind a method to it.");
				var parameters = handler.GetMethod("Invoke").GetParameters();
				var translator = new XBindPathTranslator(t => TypeOf(t, e), ErrFor(e)) { Root = _xbindRoot };
				string expr = translator.Translate(x.Path ?? "");
				int dot = expr.LastIndexOf('.');
				if (dot < 0 || !(char.IsLetter(expr[expr.Length - 1]) || expr[expr.Length - 1] == '_'))
					throw Err(e, "An event binding needs a method path such as ViewModel.OnClick.");
				string owner = expr.Substring(0, dot);
				string handlerFq = WinUIValues.Global(handler);
				if (!_handlers.TryGetValue(handlerFq, out int index))
				{
					index = _handlers.Count + 1;
					_handlers[handlerFq] = index;
					string args = string.Join(", ", parameters.Select((p, i) => "__p" + i));
					_handlerDefs.Add(new[] { handlerFq, index.ToString(), args });
				}
				string names = string.Join(", ", parameters.Select((p, i) => "__p" + i));
				string guard = owner.StartsWith(_xbindRoot, StringComparison.Ordinal)
					? "object __o; try { __o = " + owner + "; } catch (global::System.NullReferenceException __n) when (__n.TargetSite == null || __n.TargetSite.Name.Contains(\"b__\")) { return; } "
						+ "if (__o == null) return; "
					: "";
				Emit(v + "." + ev + " += (" + names + ") => { " + guard + "__GFHandler" + index + "(" + expr + ")(" + names
					+ "); };");
			}

			static string ScopeMarker(string marker, string line, string replacement) =>
				System.Text.RegularExpressions.Regex.Replace(line,
					System.Text.RegularExpressions.Regex.Escape(marker) + @":(__s\d+)\*/", replacement);

			void FinishXBind(List<string> body)
			{
				if (!_usesXBind) return;
				for (int i = 0; i < body.Count; i++)
				{
					string line = body[i];
					if (line.IndexOf("/*__GF", StringComparison.Ordinal) < 0) continue;
					line = ScopeMarker(ScopeNewMarker, line, "var $1 = this.Bindings.NewScope();");
					line = ScopeMarker(ScopeEnterMarker, line, "using (this.Bindings.Enter($1))");
					line = ScopeMarker(ScopeReleaseMarker, line, "this.Bindings.Release($1);");
					body[i] = ScopeMarker(DeferredRealizedMarker, line, "this.Bindings.Realize($1);");
				}
				body.Insert(0, "this.Bindings = new __GFBindings();");
				if (_r.IsEvent(_rootFq, "Loaded"))
					body.Add("this.Loaded += (__s, __a) => this.Bindings.Update();");
				body.Add("this.Bindings.Initialize();");
				_fields.Add(new[] { "", "__GFBindings", "Bindings" });
			}

			void AppendXBindMembers(StringBuilder sb, string ind)
			{
				void Lines(string text)
				{
					foreach (string line in text.Replace("\r\n", "\n").Trim('\n').Split('\n'))
						sb.Append(ind).Append('\t').Append(line).Append('\n');
				}
				if (_usesXBind) Lines(XBindEngine.Source.Replace("global::Microsoft.UI.Xaml.", Xaml));
				if (_usesSet || _usesNameSetter) Lines(SetHelpers());
				if (_usesUid) Lines(UidHelper());
				foreach (string[] h in _handlerDefs)
				{
					Lines("static " + h[0] + " __GFHandler" + h[1] + "(" + h[0] + " h) { return h; }");
					Lines("static " + h[0] + " __GFHandler" + h[1] + "(global::System.Action a) { return (" + h[2]
						+ ") => a(); }");
				}
			}

			// A relative Uri written in the XAML is relative to the XAML file, inside the package.
			string BaseUriDirectory()
			{
				string key = (_dictionaryKey ?? _g.KeyOf(_xamlPath) ?? "").Replace('\\', '/');
				int slash = key.LastIndexOf('/');
				return slash < 0 ? "" : key.Substring(0, slash + 1);
			}

			string SetHelpers()
				=> "static void __GFSet<T>(global::System.Func<T> probe, global::System.Action<T> set, object value)\n"
					+ "{\n"
					+ "\tif (value == null) { set(default(T)); return; }\n"
					+ "\tif (value is T) { set((T)value); return; }\n"
					+ "\tif (typeof(T) == typeof(global::System.Uri) && value is string text)\n"
					+ "\t{\n"
					+ "\t\tvar uri = new global::System.Uri(text, global::System.UriKind.RelativeOrAbsolute);\n"
					+ "\t\tif (!uri.IsAbsoluteUri)\n"
					+ "\t\t\turi = new global::System.Uri(\"ms-appx:///\" + (text.StartsWith(\"/\") ? text.TrimStart('/') : "
					+ WinUIValues.Literal(BaseUriDirectory()) + " + text));\n"
					+ "\t\tset((T)(object)uri);\n"
					+ "\t\treturn;\n"
					+ "\t}\n"
					+ "\tset((T)" + Xaml + "Markup.XamlBindingHelper.ConvertValue(typeof(T), value));\n"
					+ "}\n"
					+ "static void __GFSetName(object element, string name)\n"
					+ "{\n"
					+ "\t" + Xaml + "FrameworkElement fe = element as " + Xaml + "FrameworkElement;\n"
					+ "\tif (fe != null) fe.Name = name;\n"
					+ "}";
		}
	}
}
