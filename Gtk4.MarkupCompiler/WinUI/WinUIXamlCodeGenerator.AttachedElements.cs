using System;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		sealed partial class Session
		{
			// An attached property written as a property element, <FlyoutBase.AttachedFlyout>, <ToolTipService.ToolTip>:
			// its single child is the value, set through the owner's static Set method.
			bool TryEmitAttachedPropertyElement(XElement c, string v, string ownerFq, string prop)
			{
				Type pt = _r.GetAttachedSetterType(ownerFq, prop);
				if (pt == null) return false;
				XElement[] children = c.Elements().Where(x => !Ignored(x.Name)).ToArray();
				string expr;
				if (children.Length == 1) expr = EmitObject(children[0]);
				else if (children.Length == 0)
				{
					var text = new StringBuilder();
					foreach (XNode node in c.Nodes())
						if (node is XText xt) text.Append(xt.Value);
					string t = Normalize(text.ToString()).Trim();
					if (t.Length == 0) return true;
					expr = ValueExpr(t, pt, c);
				}
				else throw Err(c, "The attached property '" + c.Name.LocalName + "' takes a single value.");
				Emit(G(ownerFq) + ".Set" + prop + "(" + v + ", " + expr + ");");
				return true;
			}
		}
	}
}
