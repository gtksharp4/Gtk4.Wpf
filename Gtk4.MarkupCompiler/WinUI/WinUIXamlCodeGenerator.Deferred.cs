using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		sealed partial class Session
		{
			const string DeferredRealizedMarker = "/*__GFDEFER";
			readonly HashSet<XElement> _deferring = new HashSet<XElement>();
			const string ScopeNewMarker = "/*__GFSCOPENEW";
			const string ScopeEnterMarker = "/*__GFSCOPEENTER";
			const string ScopeReleaseMarker = "/*__GFSCOPEREL";
			// The names declared inside each deferred element being generated (nested ones add to every open list).
			readonly List<List<string>> _deferNames = new List<List<string>>();

			string DeferredRuntime => Xaml + "Markup.GtkDeferredRuntime";

			/// <summary>
			/// <c>x:Load="False"</c>, <c>x:Load="{x:Bind ...}"</c> and <c>x:DeferLoadStrategy="Lazy"</c> (the same thing): the
			/// element is not created at load. A collapsed placeholder with its name keeps the slot; <c>FindName</c>, a
			/// bound <c>x:Load</c> or the realized-state switch builds the element from a factory (which also assigns the
			/// x:Name field) and puts it in the slot, <c>UnloadObject</c> puts the placeholder back and clears the field.
			/// The root, an element inside an inline template and a non-element are created eagerly, with a build note.
			/// </summary>
			bool TryEmitDeferred(XElement e, string fq, out string expression)
			{
				expression = null;
				string load = (string)e.Attribute(XName.Get("Load", XamlNs));
				string strategy = (string)e.Attribute(XName.Get("DeferLoadStrategy", XamlNs));
				if (load == null && strategy == null) return false;

				bool defer = false;
				bool bound = false;
				string what = null;
				if (strategy != null)
				{
					if (!strategy.Trim().Equals("Lazy", StringComparison.OrdinalIgnoreCase))
						throw Err(e, "x:DeferLoadStrategy accepts only \"Lazy\", not \"" + strategy + "\".");
					defer = true;
					what = "x:DeferLoadStrategy=\"Lazy\"";
				}
				if (load != null)
				{
					string text = load.Trim();
					if (IsXBind(text, e)) { defer = true; bound = true; what = "x:Load=\"{x:Bind}\""; }
					else if (text.Equals("True", StringComparison.OrdinalIgnoreCase)) { }
					else if (text.Equals("False", StringComparison.OrdinalIgnoreCase)) { defer = true; what = "x:Load=\"False\""; }
					else throw Err(e, "x:Load accepts True, False or {x:Bind}, not \"" + load + "\".");
				}
				if (!defer) return false;

				if (_deferring.Contains(e)) return false;
				if (InTemplate || ReferenceEquals(e, _root) || !_r.DerivesFrom(fq, Ui + ".FrameworkElement"))
				{
					if (bound) throw Err(e, "x:Load can be bound only on a named element that is not the root or in a template.");
					NoteDeferred(e, what);
					return false;
				}

				string name = ((string)e.Attribute(XName.Get("Name", XamlNs)) ?? (string)e.Attribute("Name"))?.Trim();
				if (string.IsNullOrEmpty(name))
					throw Err(e, what + " needs an x:Name: the name is how FindName and the field reach the element.");

				string handle = null;
				if (bound)
				{
					XBindExtension x = ParseXBind(e, load);
					foreach (KeyValuePair<string, string> n in x.Named)
						if (n.Key == "Mode" && n.Value.Trim() == "TwoWay")
							throw Err(e, "x:Load is one-way: a TwoWay binding is not valid.");
				}

				_deferring.Add(e);
				var names = new List<string>();
				_deferNames.Add(names);
				var lines = new List<string>();
				_out.Push(lines);
				string built;
				try { built = EmitObject(e); }
				finally
				{
					_out.Pop();
					_deferring.Remove(e);
					_deferNames.Remove(names);
				}

				string id = "__d" + (++_counter);
				string scope = "__s" + _counter;
				var body = new List<string>(lines) { "return " + built + ";" };
				// The scope owns the x:Bind entries created while the element is built: they are released with it.
				Emit(ScopeNewMarker + ":" + scope + "*/");
				Emit("var " + id + " = " + DeferredRuntime + ".CreatePlaceholder(" + WinUIValues.Literal(name)
					+ ", () => {");
				Emit("\t" + ScopeEnterMarker + ":" + scope + "*/ {");
				foreach (string line in body) Emit("\t\t" + line);
				Emit("\t}");
				var clear = new System.Text.StringBuilder(ScopeReleaseMarker + ":" + scope + "*/ ");
				foreach (string n in new SortedSet<string>(names, StringComparer.Ordinal) { name })
					clear.Append("this.").Append(n).Append(" = null; ");
				Emit("}, () => { " + clear + "}, () => { " + DeferredRealizedMarker + ":" + scope + "*/ });");

				if (bound)
				{
					handle = "__h" + (++_counter);
					Emit("var " + handle + " = " + DeferredRuntime + ".HandleOf(" + id + ");");
					_opaque.Add(Xaml + "Markup.GtkDeferredHandle");
					EmitXBindProperty(e, handle, Xaml + "Markup.GtkDeferredHandle", "IsLoaded", load);
				}
				expression = id;
				return true;
			}

			void NoteDeferred(XElement e, string what)
			{
				var li = (System.Xml.IXmlLineInfo)e;
				string where = li != null && li.HasLineInfo() ? " (line " + li.LineNumber + ")" : "";
				_g._messages.Add(what + " on <" + e.Name.LocalName + ">" + where + " is created eagerly: the root, an element in "
					+ "a template and a non-element cannot be deferred.");
			}
		}
	}
}
