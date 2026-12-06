using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.UI.Xaml.Documents;

namespace Microsoft.UI.Xaml.Markup;

sealed partial class XamlLoader
{
	/// <summary>A settable thing of an object: a property, or an attached property through its static accessors.</summary>
	sealed class Member
	{
		public string Name = "";
		public Type Type = typeof(object);
		public PropertyInfo? Property;
		public MethodInfo? Getter;
		public MethodInfo? Setter;
		public DependencyProperty? Dp;

		public bool CanWrite => Setter != null || Dp is { } && Property == null || Property?.SetMethod is { IsPublic: true };

		public object? Get(object target) =>
			Property != null ? Property.GetValue(target) : Getter?.Invoke(null, new[] { target });

		public void Set(object target, object? value)
		{
			if (Property != null)
				Property.SetValue(target, value);
			else if (Setter != null)
				Setter.Invoke(null, new[] { target, value });
			else
				((DependencyObject)target).SetValue(Dp!, value!);
		}
	}

	Member? FindMember(object target, Type targetType, string name, XElement ctx)
	{
		int dot = name.LastIndexOf('.');
		if (dot <= 0)
		{
			var property = XamlTypeCatalog.FindProperty(targetType, name);
			return property == null ? null : new Member
			{
				Name = name, Type = property.PropertyType, Property = property,
				Dp = XamlTypeCatalog.FindDependencyProperty(targetType, name),
			};
		}
		var owner = ResolveTypeName(name.Substring(0, dot), ctx);
		string prop = name.Substring(dot + 1);
		if (owner.IsAssignableFrom(targetType))
			return FindMember(target, targetType, prop, ctx);
		return FindAttached(owner, prop);
	}

	static Member? FindAttached(Type owner, string name)
	{
		const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;
		var setter = owner.GetMethods(flags).FirstOrDefault(m => m.Name == "Set" + name && m.GetParameters().Length == 2);
		var getter = owner.GetMethods(flags).FirstOrDefault(m => m.Name == "Get" + name && m.GetParameters().Length == 1);
		var dp = XamlTypeCatalog.FindDependencyProperty(owner, name);
		if (setter == null && getter == null && dp == null)
			return null;
		return new Member
		{
			Name = name, Setter = setter, Getter = getter, Dp = dp,
			Type = setter?.GetParameters()[1].ParameterType ?? getter?.ReturnType ?? dp!.PropertyType,
		};
	}

	// ---- attributes ----

	void ProcessAttributes(object obj, Type type, XElement e)
	{
		// TargetType first: a Style's setters and a template's content are read against it.
		var attributes = e.Attributes().Where(a => !a.IsNamespaceDeclaration)
			.OrderBy(a => a.Name.LocalName == "TargetType" ? 0
				: a.Name.NamespaceName.Length == 0 && a.Name.LocalName == "RequestedTheme" ? 2 : 1).ToList();
		if (obj is Setter setter)
		{
			ProcessSetter(setter, e);
			return;
		}
		foreach (var a in attributes)
		{
			if (IsIgnored(a.Name))
				continue;
			if (a.Name.NamespaceName == XamlTypeCatalog.XamlNs)
			{
				ProcessLanguageAttribute(obj, a, e);
				continue;
			}
			if (a.Name.NamespaceName.Length != 0)
				throw Fail(e, "The attribute '" + a.Name + "' is not supported.");
			try { SetFromText(obj, type, a.Name.LocalName, a.Value, e); }
			catch (XamlParseException) { throw; }
			catch (Exception ex) when (ex is not OutOfMemoryException)
			{
				throw Fail(a, Unwrap(ex).Message, ex);
			}
		}
	}

	void ProcessLanguageAttribute(object obj, XAttribute a, XElement e)
	{
		switch (a.Name.LocalName)
		{
			case "Name":
				SetName(obj, a.Value.Trim(), e);
				break;
			case "Key": case "Uid": case "FieldModifier": case "DefaultBindMode": case "Load":
			case "DeferLoadStrategy": case "Phase": case "Bind": case "DataType":
				break;
			case "Class": case "ClassModifier": case "Subclass":
				throw Fail(e, "x:" + a.Name.LocalName + " is not supported by XamlReader.Load: the loaded markup has no code-behind class.");
			default:
				throw Fail(e, "The XAML language attribute 'x:" + a.Name.LocalName + "' is not supported.");
		}
	}

	void SetName(object obj, string name, XElement e)
	{
		if (!_names.Add(name))
			throw Fail(e, "The name '" + name + "' is already used in this XAML.");
		if (obj is FrameworkElement fe)
			fe.Name = name;
		else if (obj is DependencyObject d)
			GtkTemplateRuntime.SetName(d, name);
	}

	void SetFromText(object obj, Type type, string name, string text, XElement ctx)
	{
		if (name == "Name" && obj is not FrameworkElement && obj is DependencyObject)
		{
			SetName(obj, text.Trim(), ctx);
			return;
		}
		var member = FindMember(obj, type, name, ctx);
		if (member == null)
		{
			if (name.IndexOf('.') < 0 && type.GetEvent(name) != null)
				throw Fail(ctx, "The event handler '" + text + "' for '" + name
					+ "' cannot be attached: XamlReader.Load has no code-behind to resolve it.");
			throw Fail(ctx, "The property '" + name + "' was not found on type '" + type.Name + "'.");
		}
		AssignText(obj, member, text, ctx);
	}

	void AssignText(object obj, Member member, string text, XElement ctx)
	{
		string trimmed = text.Trim();
		if (IsExtension(trimmed))
		{
			var ext = ParseExtension(trimmed);
			string extName = ExtensionName(ext, ctx);
			_extensionTarget = (obj, member);
			object? value = null;
			try
			{
				if (extName == "ThemeResource" && obj is FrameworkElement themed)
					ThemeResources.WithTheme(themed.ActualTheme, () => value = Evaluate(ext, extName, member.Type, ctx));
				else
					value = Evaluate(ext, extName, member.Type, ctx);
			}
			finally
			{
				_extensionTarget = null;
			}
			if (value is Data.BindingBase binding && obj is not Setter && member.Dp != null)
			{
				Data.BindingOperations.SetBinding((DependencyObject)obj, member.Dp, binding);
				return;
			}
			Assign(obj, member, value, ctx);
			if (extName == "ThemeResource" && obj is FrameworkElement fe && member.CanWrite)
				FollowTheme(fe, member, value, ext, ctx);
			return;
		}
		if (text.StartsWith("{}", StringComparison.Ordinal))
			text = text.Substring(2);
		Assign(obj, member, ConvertText(text, member.Type, ctx), ctx);
	}

	void Assign(object obj, Member member, object? value, XElement ctx)
	{
		if (!member.CanWrite)
			throw Fail(ctx, "The property '" + member.Name + "' is read-only.");
		member.Set(obj, Coerce(value, member.Type, ctx));
	}

	// A theme resource follows the element's theme: reassigned when the element's theme changes, unless the
	// property was set to something else meanwhile.
	void FollowTheme(FrameworkElement fe, Member member, object? last, ExtensionText ext, XElement ctx)
	{
		var scopes = _scopes.ToList();
		fe.ActualThemeChanged += (s, _) =>
		{
			if (!Equals(member.Get(s), last))
				return;
			var theme = ((FrameworkElement)s!).ActualTheme;
			var resolved = last;
			ThemeResources.WithTheme(theme, () => resolved = Coerce(Resolve(ext.Positional.Count > 0
				? ext.Positional[0] : ext.Named.FirstOrDefault().Value, scopes, ctx), member.Type, ctx));
			last = resolved;
			member.Set(s, last);
		};
	}

	// ---- setters ----

	void ProcessSetter(Setter setter, XElement e)
	{
		string? property = null, value = null, target = null;
		foreach (var a in e.Attributes().Where(a => !a.IsNamespaceDeclaration && !IsIgnored(a.Name)))
		{
			if (a.Name.NamespaceName == XamlTypeCatalog.XamlNs)
				ProcessLanguageAttribute(setter, a, e);
			else if (a.Name.LocalName == "Property") property = a.Value.Trim();
			else if (a.Name.LocalName == "Value") value = a.Value;
			else if (a.Name.LocalName == "Target") target = a.Value.Trim();
			else throw Fail(e, "The attribute '" + a.Name.LocalName + "' is not supported on a Setter.");
		}
		Type? valueType = null;
		if (property != null)
		{
			if (_styleTargets.Count == 0)
				throw Fail(e, "Setter.Property is only valid inside a Style; a visual state setter uses Target.");
			setter.Property = SetterProperty(property, _styleTargets.Peek(), e);
			valueType = setter.Property.PropertyType;
		}
		else if (target != null)
		{
			setter.Target = new TargetPropertyPath { Path = new PropertyPath(target) };
			valueType = TargetPropertyType(target, e);
		}
		if (value == null)
			return;
		if (property == null && target == null)
			throw Fail(e, "A Setter with a Value needs a Property (in a Style) or a Target (in a visual state).");
		string trimmed = value.Trim();
		if (IsExtension(trimmed))
		{
			var ext = ParseExtension(trimmed);
			setter.Value = Evaluate(ext, ExtensionName(ext, e), valueType ?? typeof(object), e)!;
		}
		else
		{
			string text = value.StartsWith("{}", StringComparison.Ordinal) ? value.Substring(2) : value;
			setter.Value = (valueType == null ? text : ConvertText(text, valueType, e))!;
		}
	}

	DependencyProperty SetterProperty(string name, Type targetType, XElement e)
	{
		var owner = targetType;
		string prop = name;
		int dot = name.LastIndexOf('.');
		if (dot > 0)
		{
			owner = ResolveTypeName(name.Substring(0, dot), e);
			prop = name.Substring(dot + 1);
		}
		return XamlTypeCatalog.FindDependencyProperty(owner, prop)
			?? throw Fail(e, "'" + name + "' is not a dependency property of '" + owner.Name + "', so a Style cannot set it.");
	}

	// "Name.Property" of a visual state setter: the type of the named element's property, when it is a plain one.
	Type? TargetPropertyType(string target, XElement e)
	{
		int dot = target.IndexOf('.');
		if (dot <= 0 || target.IndexOfAny(new[] { '(', ')' }) >= 0 || target.IndexOf('.', dot + 1) >= 0)
			return null;
		string name = target.Substring(0, dot);
		var scope = e.Ancestors().FirstOrDefault(a => !IsPropertyElement(a) && ResolveOrNull(a) is { } t
			&& typeof(FrameworkTemplate).IsAssignableFrom(t)) ?? e.AncestorsAndSelf().Last();
		foreach (var d in scope.DescendantsAndSelf())
		{
			string? n = (string?)d.Attribute(XName.Get("Name", XamlTypeCatalog.XamlNs)) ?? (string?)d.Attribute("Name");
			if (n?.Trim() != name || IsPropertyElement(d))
				continue;
			var type = ResolveOrNull(d);
			var property = type == null ? null : XamlTypeCatalog.FindProperty(type, target.Substring(dot + 1));
			return property?.PropertyType;
		}
		return null;
	}

	Type? ResolveOrNull(XElement e) =>
		e.Name.NamespaceName == XamlTypeCatalog.XamlNs ? null : XamlTypeCatalog.Find(e.Name.NamespaceName, e.Name.LocalName);

	// ---- children ----

	sealed class Node
	{
		public XElement? Element;
		public string? Text;
	}

	static readonly Regex _whitespace = new Regex(@"\s+", RegexOptions.Compiled);

	void ProcessChildren(object obj, Type type, XElement e)
	{
		var items = new List<Node>();
		var text = new global::System.Text.StringBuilder();
		void Flush()
		{
			string t = _whitespace.Replace(text.ToString(), " ");
			text.Clear();
			if (t.Trim().Length > 0)
				items.Add(new Node { Text = t });
		}
		foreach (var node in e.Nodes())
		{
			if (node is XText xt)
			{
				text.Append(xt.Value);
				continue;
			}
			if (node is not XElement c || IsIgnored(c.Name))
				continue;
			if (IsPropertyElement(c))
			{
				Flush();
				ProcessPropertyElement(obj, type, c);
			}
			else
			{
				Flush();
				items.Add(new Node { Element = c });
			}
		}
		Flush();
		if (items.Count == 0)
			return;
		if (items.Count == 1 && items[0].Text != null)
			items[0].Text = items[0].Text!.Trim();
		if (XamlTypeCatalog.IsDictionary(type) && obj is not Setter)
		{
			AddKeyed(obj, items, e);
			return;
		}
		var content = XamlTypeCatalog.ContentProperty(type);
		if (content != null)
		{
			Fill(obj, new Member { Name = content.Name, Type = content.PropertyType, Property = content }, items, e);
			return;
		}
		if (XamlTypeCatalog.IsCollection(type))
		{
			AddItems(obj, XamlTypeCatalog.ItemType(type), items, e);
			return;
		}
		throw Fail(e, "The type '" + type.FullName + "' has no content property, so it cannot contain child content.");
	}

	void ProcessPropertyElement(object obj, Type type, XElement c)
	{
		var member = FindMember(obj, type, c.Name.LocalName, c);
		if (member == null)
			throw Fail(c, "The property '" + c.Name.LocalName + "' was not found on type '" + type.Name + "'.");
		var items = new List<Node>();
		string text = "";
		foreach (var node in c.Nodes())
		{
			if (node is XText xt)
				text += xt.Value;
			else if (node is XElement child && !IsIgnored(child.Name))
				items.Add(new Node { Element = child });
		}
		string collapsed = _whitespace.Replace(text, " ").Trim();
		if (collapsed.Length > 0)
			items.Insert(0, new Node { Text = collapsed });
		if (items.Count == 0)
			return;
		try { Fill(obj, member, items, c); }
		catch (XamlParseException) { throw; }
		catch (Exception ex) when (ex is not OutOfMemoryException)
		{
			throw Fail(c, Unwrap(ex).Message, ex);
		}
	}

	/// <summary>Sets <paramref name="member"/> from <paramref name="items"/>: one value, or items added to a collection.</summary>
	void Fill(object obj, Member member, List<Node> items, XElement ctx)
	{
		var type = member.Type;
		if (XamlTypeCatalog.IsDictionary(type))
		{
			if (items.Count == 1 && items[0].Element != null && ResolveOrNull(items[0].Element!) is { } one
				&& type.IsAssignableFrom(one) && member.CanWrite && !HasKey(items[0].Element!))
			{
				member.Set(obj, CreateObject(items[0].Element!));
				return;
			}
			var dictionary = member.Get(obj);
			if (dictionary == null)
			{
				dictionary = Activator.CreateInstance(type)!;
				Assign(obj, member, dictionary, ctx);
			}
			bool scope = dictionary is ResourceDictionary;
			if (scope)
				_scopes.Add(dictionary);
			try { AddKeyed(dictionary, items, ctx); }
			finally
			{
				if (scope)
					_scopes.RemoveAt(_scopes.Count - 1);
			}
			return;
		}
		if (XamlTypeCatalog.IsCollection(type))
		{
			if (items.Count == 1 && items[0].Element != null && member.CanWrite
				&& ResolveOrNull(items[0].Element!) is { } single && type.IsAssignableFrom(single))
			{
				member.Set(obj, CreateObject(items[0].Element!));
				return;
			}
			var collection = member.Get(obj);
			if (collection == null)
			{
				collection = Activator.CreateInstance(type)!;
				Assign(obj, member, collection, ctx);
			}
			AddItems(collection, XamlTypeCatalog.ItemType(type), items, ctx);
			return;
		}
		if (items.Count != 1)
			throw Fail(ctx, "The property '" + member.Name + "' takes a single value.");
		var item = items[0];
		object? value = item.Element != null ? CreateObject(item.Element) : ConvertText(item.Text!, type, ctx);
		Assign(obj, member, value, ctx);
	}

	void AddItems(object collection, Type itemType, List<Node> items, XElement ctx)
	{
		foreach (var item in items)
		{
			object? value = item.Element != null ? CreateObject(item.Element) : TextItem(item.Text!, itemType, ctx);
			XamlTypeCatalog.AddItem(collection, Coerce(value, itemType, ctx));
		}
	}

	// Text among inlines is a Run; elsewhere it converts to the item type.
	object? TextItem(string text, Type itemType, XElement ctx) =>
		itemType.IsAssignableFrom(typeof(Run)) && itemType != typeof(object) ? new Run { Text = text }
			: ConvertText(text, itemType, ctx);

	static bool HasKey(XElement e) =>
		e.Attribute(XName.Get("Key", XamlTypeCatalog.XamlNs)) != null;

	void AddKeyed(object dictionary, List<Node> items, XElement ctx)
	{
		foreach (var item in items)
		{
			if (item.Element == null)
				throw Fail(ctx, "A dictionary cannot contain text.");
			var e = item.Element;
			object? key = (string?)e.Attribute(XName.Get("Key", XamlTypeCatalog.XamlNs))
				?? (string?)e.Attribute(XName.Get("Name", XamlTypeCatalog.XamlNs));
			if (key == null && ResolveOrNull(e) == typeof(Style))
			{
				string? target = (string?)e.Attribute("TargetType");
				if (target != null)
					key = ResolveTypeName(target, e);
			}
			if (key == null)
				throw Fail(e, "Every resource needs an x:Key.");
			var value = CreateObject(e);
			try { XamlTypeCatalog.AddEntry(dictionary, key, value); }
			catch (Exception ex) when (ex is not OutOfMemoryException)
			{
				throw Fail(e, Unwrap(ex).Message, ex);
			}
		}
	}
}
