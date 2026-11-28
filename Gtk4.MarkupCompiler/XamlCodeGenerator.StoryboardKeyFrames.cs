using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler
{
	public partial class XamlCodeGenerator
	{
		// A markup extension on an animation attribute: {Binding} binds the dependency property, {StaticResource}
		// resolves once, {DynamicResource} has no target (an animation has no SetResourceReference) and is skipped.
		bool TryEmitAnimationMarkupAttribute(
			IndentedWriter w, XElement el, string animVar, string animFqType, XAttribute attr)
		{
			string name = attr.Name.LocalName;
			string val = attr.Value;
			if (!val.TrimStart().StartsWith("{", StringComparison.Ordinal)
				|| val.TrimStart().StartsWith("{}", StringComparison.Ordinal))
				return false;
			bool hasDp = _resolver.HasReferences && IsKnownDp(animFqType, name);
			if (IsBindingExpression(val, out string binding) && hasDp)
				w.Line(SetBindingLine(animVar, animFqType, $"{animFqType}.{name}Property", binding));
			else if (IsStaticResourceValue(val, out string key) && hasDp)
				w.Line($"{animVar}.SetValue({animFqType}.{name}Property, " +
					$"{StaticResourceLookup("this", EscapeString(key))});");
			else
				NoteDropped(attr, $"{val.Trim()} on {el.Name.LocalName}.{name}");
			return true;
		}

		// Key frames (and the x:Name of an animation or storyboard) of an animation element.
		void EmitAnimationChildren(
			IndentedWriter w, XElement anim, XNamespace xNs, string animVar, ref int counter)
		{
			if (!anim.Name.LocalName.EndsWith("UsingKeyFrames", StringComparison.Ordinal))
			{
				EmitAnimationPropertyElements(w, anim, xNs, animVar, ref counter);
				return;
			}
			var frames = new List<XElement>();
			foreach (XElement c in anim.Elements())
			{
				if (c.Name.LocalName.IndexOf('.') >= 0) frames.AddRange(c.Elements());
				else frames.Add(c);
			}
			foreach (XElement frame in frames)
			{
				string fq = ResolveType(frame) ?? WpfXmlnsMap.Resolve(frame.Name.LocalName);
				if (fq == null || !_resolver.TypeExists(fq)
					|| !frame.Name.LocalName.EndsWith("KeyFrame", StringComparison.Ordinal))
				{
					NoteDropped(frame, "element " + frame.Name.LocalName + " in " + anim.Name.LocalName);
					continue;
				}
				string v = $"__kf{counter++}";
				EmitElement(w, frame, xNs, v, fq, ref counter);
				w.Line($"{animVar}.KeyFrames.Add({v});");
			}
		}

		static readonly HashSet<string> _timelineBaseAttributes = new HashSet<string>(StringComparer.Ordinal)
		{
			"Duration", "RepeatBehavior", "AutoReverse", "BeginTime", "FillBehavior",
		};

		// An attribute on an animation element that is not a Storyboard attached property or a From/To/By value:
		// the Timeline base properties, then any other dependency property (IsAdditive, DoesRotateWithTangent, ...).
		void EmitAnimationAttribute(IndentedWriter w, XAttribute attr, string animVar, string animFqType)
		{
			string name = attr.Name.LocalName;
			if (_timelineBaseAttributes.Contains(name))
			{
				EmitTimelineProperty(w, animVar, animFqType, name, attr.Value);
				return;
			}
			if (name == "Name") return;
			System.Type pt = _resolver.HasReferences && IsKnownDp(animFqType, name)
				? _resolver.GetPropertyType(animFqType, name) : null;
			if (pt == null)
			{
				NoteDropped(attr, $"attribute {name} on {attr.Parent.Name.LocalName}");
				return;
			}
			string raw = $"\"{EscapeString(attr.Value)}\"";
			string value = pt == typeof(bool)
				? (attr.Value.Trim().ToLowerInvariant() == "true" ? "true" : "false")
				: $"System.Windows.Markup.XamlValueConverter.Convert(typeof({animFqType}), null, " +
					$"typeof(global::{pt.FullName}), {raw})";
			w.Line($"{animVar}.SetValue({animFqType}.{name}Property, {value});");
		}

		// <MatrixAnimationUsingPath.PathGeometry><PathGeometry .../></...>: an object-valued property element of
		// a non-key-frame animation is built and set on the animation.
		void EmitAnimationPropertyElements(
			IndentedWriter w, XElement anim, XNamespace xNs, string animVar, ref int counter)
		{
			foreach (XElement pe in anim.Elements())
			{
				string local = pe.Name.LocalName;
				int dot = local.IndexOf('.');
				if (dot < 0 || local.Substring(0, dot) != anim.Name.LocalName) continue;
				string prop = local.Substring(dot + 1);
				string animFq = ResolveType(anim) ?? WpfXmlnsMap.Resolve(anim.Name.LocalName);
				var children = pe.Elements().ToList();
				string childFq = children.Count == 1 ? ResolveType(children[0]) : null;
				if (animFq == null || childFq == null || !_resolver.HasReferences || !IsKnownDp(animFq, prop)
					|| !_resolver.IsAssignable(childFq, _resolver.GetPropertyType(animFq, prop)))
				{
					NoteDroppedPropertyElement(pe);
					continue;
				}
				string v = $"__e{counter++}";
				EmitElement(w, children[0], xNs, v, childFq, ref counter);
				w.Line($"{animVar}.SetValue({animFq}.{prop}Property, {v});");
			}
		}

		void EmitTimelineName(IndentedWriter w, XElement el, XNamespace xNs, string varName)
		{
			string name = NameOf(el, xNs);
			if (name == null || !_fieldElements.Contains(el)) return;
			w.Line($"this.{name} = {varName};");
			EmitNameRegistration(w, varName, name);
		}
	}
}
