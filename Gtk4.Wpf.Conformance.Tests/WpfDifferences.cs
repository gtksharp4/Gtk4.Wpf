using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Gtk4.Wpf.Conformance.Tests;

/// <summary>
/// Compares the public surface of the WPF layer with the real WPF reference assemblies and returns each difference
/// as one stable line. Prefixes: <c>T+</c> type only here, <c>T-</c> real type the layer lacks (reported, not
/// gated), <c>K</c> kind, <c>B</c> base type, <c>I</c> interface, <c>S</c> sealed/abstract, <c>M-</c> member the real
/// type has and we lack, <c>M+</c> member only here, <c>M~</c> member that differs.
/// </summary>
static class WpfDifferences
{
	const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
		| BindingFlags.Static | BindingFlags.DeclaredOnly;

	public static List<string> Find(WpfSurface surface)
	{
		var result = new List<string>();
		var ours = surface.OurTypes().ToList();
		foreach (var type in ours)
		{
			var real = surface.FindReal(type.FullName!);
			if (real == null)
				result.Add("T+ " + type.FullName);
			else
				Compare(type, real, result);
		}
		var have = ours.Select(t => t.FullName).ToHashSet();
		foreach (var real in surface.RealTypes().Where(t => !have.Contains(t.FullName)))
			result.Add("T- " + real.FullName);
		result.Sort(StringComparer.Ordinal);
		return result;
	}

	static void Compare(Type ours, Type real, List<string> result)
	{
		string name = ours.FullName!;
		if (Kind(ours) != Kind(real))
		{
			result.Add($"K {name} ours={Kind(ours)} real={Kind(real)}");
			return;
		}
		if (ours.IsClass && !IsStatic(ours) && ours.BaseType?.ToString() != real.BaseType?.ToString())
			result.Add($"B {name} ours={ours.BaseType} real={real.BaseType}");
		var realInterfaces = real.GetInterfaces().Select(i => i.ToString()).ToHashSet();
		foreach (var i in ours.GetInterfaces().Where(i => !realInterfaces.Contains(i.ToString())))
			result.Add($"I {name} implements {i}");
		var ourInterfaces = ours.GetInterfaces().Select(i => i.ToString()).ToHashSet();
		foreach (var i in real.GetInterfaces().Where(i => !ourInterfaces.Contains(i.ToString())))
			result.Add($"I {name} lacks {i}");
		if (ours.IsClass && !IsStatic(ours) && IsStatic(real))
			result.Add($"S {name} is not static");
		else if (IsStatic(ours) && !IsStatic(real))
			result.Add($"S {name} is static, real is not");
		else if (ours.IsClass && !IsStatic(ours) && ours.IsAbstract != real.IsAbstract)
			result.Add($"S {name} abstract={ours.IsAbstract} real={real.IsAbstract}");
		else if (ours.IsClass && !IsStatic(ours) && ours.IsSealed != real.IsSealed)
			result.Add($"S {name} sealed={ours.IsSealed} real={real.IsSealed}");

		if (ours.IsEnum)
		{
			CompareEnum(ours, real, result);
			return;
		}
		bool isDelegate = Kind(ours) == "delegate";
		var ourMembers = Members(ours, isDelegate);
		var realMembers = Members(real, isDelegate);
		var ourChain = Chain(ours).Concat(ours.GetInterfaces()).SelectMany(t => Members(t, isDelegate))
			.GroupBy(m => m.Key).ToDictionary(g => g.Key, g => g.First());
		var realChain = Chain(real).Concat(real.GetInterfaces()).SelectMany(t => Members(t, isDelegate))
			.GroupBy(m => m.Key).ToDictionary(g => g.Key, g => g.First());
		foreach (var m in realMembers)
			if (!ourChain.ContainsKey(m.Key))
				result.Add($"M- {name}.{m.Key}");
		foreach (var m in ourMembers)
		{
			if (!realChain.TryGetValue(m.Key, out var other))
				result.Add($"M+ {name}.{m.Key}");
			else if (m.Detail != other.Detail)
				result.Add($"M~ {name}.{m.Key}: ours {m.Detail}, real {other.Detail}");
		}
	}

	static void CompareEnum(Type ours, Type real, List<string> result)
	{
		var o = Values(ours);
		var r = Values(real);
		foreach (var (n, v) in r)
			if (!o.ContainsKey(n))
				result.Add($"M- {ours.FullName}.{n}");
			else if (o[n] != v)
				result.Add($"M~ {ours.FullName}.{n}: ours {o[n]}, real {v}");
		foreach (var n in o.Keys.Where(n => !r.ContainsKey(n)))
			result.Add($"M+ {ours.FullName}.{n}");
	}

	static Dictionary<string, long> Values(Type t) => t.GetFields(BindingFlags.Public | BindingFlags.Static)
		.ToDictionary(f => f.Name, f => Convert.ToInt64(f.GetRawConstantValue()));

	sealed record Member(string Key, string Detail);

	static List<Member> Members(Type t, bool isDelegate)
	{
		var list = new List<Member>();
		foreach (var c in t.GetConstructors(Declared).Where(IsVisible))
			if (!isDelegate)
				list.Add(new Member($".ctor({Params(c)})", string.Empty));
		foreach (var f in t.GetFields(Declared).Where(f => (f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly) && !f.IsSpecialName))
			list.Add(new Member(f.Name, $"field {f.FieldType}{(f.IsInitOnly ? " readonly" : string.Empty)}"));
		foreach (var p in t.GetProperties(Declared).Where(IsVisible))
		{
			string index = p.GetIndexParameters().Length == 0 ? string.Empty : "[" + string.Join(", ", p.GetIndexParameters()
				.Select(i => i.ParameterType.ToString())) + "]";
			bool get = p.GetMethod != null && IsVisible(p.GetMethod);
			bool set = p.SetMethod != null && IsVisible(p.SetMethod);
			list.Add(new Member(p.Name + index, $"property {p.PropertyType} {(get ? "get" : string.Empty)}{(set ? "set" : string.Empty)}"
				+ $"{(IsStaticMember(p) ? " static" : string.Empty)}"));
		}
		foreach (var e in t.GetEvents(Declared).Where(e => e.AddMethod != null && IsVisible(e.AddMethod)))
			list.Add(new Member(e.Name, "event " + e.EventHandlerType));
		foreach (var m in t.GetMethods(Declared).Where(m => !m.IsSpecialName && IsVisible(m)))
		{
			if (isDelegate && m.Name != "Invoke")
				continue;
			list.Add(new Member($"{m.Name}({Params(m)})", $"returns {m.ReturnType}{(m.IsStatic ? " static" : string.Empty)}"));
		}
		return list;
	}

	static bool IsStaticMember(PropertyInfo p) => (p.GetMethod ?? p.SetMethod)!.IsStatic;

	static string Kind(Type t) =>
		t.IsEnum ? "enum" : t.IsInterface ? "interface"
			: t.IsValueType ? "struct"
			: t.BaseType?.FullName == "System.MulticastDelegate" ? "delegate" : "class";

	static bool IsStatic(Type t) => t.IsAbstract && t.IsSealed;

	static bool IsVisible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;

	static bool IsVisible(PropertyInfo p) =>
		(p.GetMethod != null && IsVisible(p.GetMethod)) || (p.SetMethod != null && IsVisible(p.SetMethod));

	static string Params(MethodBase m) => string.Join(", ", m.GetParameters().Select(p => p.ParameterType.ToString()));

	static IEnumerable<Type> Chain(Type t)
	{
		for (var current = t; current != null; current = current.BaseType)
			yield return current;
	}
}
