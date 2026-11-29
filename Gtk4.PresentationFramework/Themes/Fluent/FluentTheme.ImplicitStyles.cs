using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using System.Windows.Controls;

namespace System.Windows.Themes;

static partial class FluentTheme
{
	// A key-less Style is an implicit style, applied to every element of its type: its templates are built here,
	// once, so one the layer cannot build is dropped (and recorded) instead of throwing on first use.
	// Returns true when an entry was dropped and the dictionary has to be rebuilt.
	static bool DropUnbuildableImplicitStyles(XElement root, ResourceDictionary dictionary, List<string> skipped)
	{
		XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
		bool dropped = false;
		foreach (var key in dictionary.Keys.OfType<Type>().ToList())
		{
			if (dictionary.TryGetValue(key, out var value) != true || value is not Style style) continue;
			string? reason = TemplateFailure(style);
			if (reason == null) continue;
			XElement? entry = root.Elements().FirstOrDefault(e => e.Name.LocalName == "Style"
				&& e.Attribute(x + "Key") == null && TargetName(e) == key.Name);
			if (entry == null) continue;
			skipped.Add(key.Name + " => " + reason);
			entry.Remove();
			dropped = true;
		}
		return dropped;
	}

	static string? TargetName(XElement style)
	{
		string? target = (string?)style.Attribute("TargetType");
		if (target == null) return null;
		target = target.Trim().TrimStart('{').TrimEnd('}');
		if (target.StartsWith("x:Type", StringComparison.Ordinal)) target = target.Substring(6).Trim();
		int colon = target.IndexOf(':');
		return colon >= 0 ? target.Substring(colon + 1) : target;
	}

	// The first message of a template (or deferred template setter) of the style that fails to build. Templates a
	// trigger sets count too: the Fluent ScrollBar style sets its Template only from its Orientation triggers.
	static string? TemplateFailure(Style style)
	{
		if (StoresTemplateOnly.Any(t => style.TargetType != null && t.IsAssignableFrom(style.TargetType)))
			return null;
		for (Style? s = style; s != null; s = s.BasedOn)
		{
			foreach (var setter in s.Setters.Concat(s.Triggers.SelectMany(TriggerSetters)).OfType<Setter>())
				if (setter.Value is FrameworkTemplate template && template.HasContent)
				{
					try { template.CreateVisualTree(); }
					catch (Exception ex) when (ex is not OutOfMemoryException)
					{
						return (ex.InnerException ?? ex).Message;
					}
				}
		}
		return null;
	}

	// Types that keep a style-set Template as the value without building it (MenuItem.Role.cs OnTemplateChanged), so
	// a template the layer cannot build does no harm and the style's setters still apply.
	static readonly Type[] StoresTemplateOnly = { typeof(MenuItem) };

	static IEnumerable<SetterBase> TriggerSetters(TriggerBase trigger) => trigger switch
	{
		Trigger t => t.Setters,
		MultiTrigger m => m.Setters,
		DataTrigger d => d.Setters,
		MultiDataTrigger md => md.Setters,
		_ => Enumerable.Empty<SetterBase>(),
	};
}
