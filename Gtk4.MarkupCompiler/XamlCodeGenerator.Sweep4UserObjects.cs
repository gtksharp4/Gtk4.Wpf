using System.Linq;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler
{
	public partial class XamlCodeGenerator
	{
		// <Window.DataContext><local:ViewModel/></Window.DataContext>: one project-type object assigned to a
		// writable System.Object property.
		bool TryEmitUserObjectProperty(
			IndentedWriter w, XElement pe, XNamespace xNs, string parentVar, string prop, ref int counter)
		{
			string fq = ResolveType(pe.Parent);
			var kids = pe.Elements().ToList();
			if (fq == null || kids.Count != 1 || kids[0].Name.LocalName.IndexOf('.') >= 0
				|| pe.Nodes().OfType<XText>().Any(t => !string.IsNullOrWhiteSpace(t.Value))
				|| !_resolver.IsWritable(fq, prop) || _resolver.GetPropertyType(fq, prop) != typeof(object)) return false;
			string kidFq = UserElementFqType(kids[0]);
			if (kidFq == null || ResolveType(kids[0]) != null) return false;
			string v = $"__e{counter++}";
			EmitElement(w, kids[0], xNs, v, kidFq, ref counter);
			w.Line(IsKnownDp(fq, prop) ? $"{parentVar}.SetValue({fq}.{prop}Property, {v});"
				: $"{parentVar}.{prop} = {v};");
			return true;
		}

		// <cc:TableControlDv.IgnorableColumns><DataGridTextColumn Header="id"/>...: a collection property that the
		// project's own source declares on its own type (which the resolver cannot inspect while the project
		// compiles). Each child the generator builds (an element, a media object, a DataGrid column) is added to
		// the collection the property returns, as XAML does for a collection-typed property.
		bool TryEmitUserCollectionProperty(
			IndentedWriter w, XElement pe, XNamespace xNs, string parentVar, string prop, ref int counter)
		{
			string user = UserElementType(pe.Parent);
			if (user == null || !IsHookedUserType("global::" + user) || !(UserClassSource(user) is string source)
				|| !DeclaresCollectionProperty(source, prop)) return false;
			var children = pe.Elements().ToList();
			if (children.Count == 0 || pe.Nodes().OfType<XText>().Any(t => !string.IsNullOrWhiteSpace(t.Value)))
				return false;
			foreach (XElement c in children)
			{
				string cfq = ResolveType(c);
				if (cfq == null || IsDeferredPropertyChild(c.Name.LocalName) || !_resolver.IsInstantiable(cfq)
					|| !(IsElementObject(cfq) || _resolver.DerivesFromByName(cfq, DataGridColumnType))) return false;
			}
			foreach (XElement c in children)
			{
				string v = $"__e{counter++}";
				EmitElement(w, c, xNs, v, ResolveType(c), ref counter);
				w.Line($"{parentVar}.{prop}.Add({v});");
			}
			return true;
		}
	}
}
