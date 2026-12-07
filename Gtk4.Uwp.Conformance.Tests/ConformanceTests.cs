using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>
/// Every public type and member of Gtk4.Uwp.Xaml (and the app model types of Gtk4.WinUI.Foundation it shares) is
/// compared with the real UWP projection (Microsoft.Windows.UI.Xaml, Microsoft.Windows.SDK.NET): kind, base type,
/// signature, parameter names and enum values. The accepted differences are in docs/uwp/known-differences.txt.
/// </summary>
public sealed class ConformanceTests : IClassFixture<SurfaceFixture>
{
	const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
		| BindingFlags.Static | BindingFlags.DeclaredOnly;

	const BindingFlags Inherited = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
		| BindingFlags.Static;

	readonly Reference _context;

	public ConformanceTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Fact]
	public void The_real_projection_is_available()
	{
		Assert.NotNull(_context.FindReal("Windows.UI.Xaml.Window"));
		Assert.NotNull(_context.FindReal("Windows.UI.Core.CoreDispatcher"));
		Assert.NotNull(_context.FindReal("Windows.UI.Xaml.Application"));
	}

	[Fact]
	public void Every_public_type_and_member_exists_in_the_real_projection()
	{
		var problems = new List<string>();
		// Generated-code entry points (GtkGeneratedHook) have no counterpart: the real framework loads XAML itself.
		foreach (var type in _context.OurTypes().Where(t => !IsGeneratedHook(t)))
			Check(type, _context.FindReal, problems);
		KnownDifferences.Verify("surface", problems);
	}

	[Fact]
	public void Every_namespace_the_template_uses_has_a_public_type()
	{
		var wanted = new[]
		{
			"Windows.ApplicationModel", "Windows.ApplicationModel.Activation", "Windows.UI.Core",
			"Windows.UI.Xaml", "Windows.UI.Xaml.Controls", "Windows.UI.Xaml.Controls.Primitives", "Windows.UI.Xaml.Data",
			"Windows.UI.Xaml.Input", "Windows.UI.Xaml.Media", "Windows.UI.Xaml.Navigation", "Windows.UI.Xaml.Shapes",
		};
		var have = _context.OurTypes().Select(t => t.Namespace).ToHashSet();
		foreach (var ns in wanted) Assert.Contains(ns, have);
	}

	/// <summary>Checks one of our types against the real one that <paramref name="findReal"/> finds by full name.</summary>
	internal static void Check(Type ours, Func<string, Type?> findReal, List<string> problems)
	{
		string name = ours.FullName!;
		var real = findReal(name);
		if (real == null)
		{
			problems.Add(name + ": no such type in the real projection");
			return;
		}
		if (Kind(ours) != Kind(real))
			problems.Add($"{name}: kind {Kind(ours)} but real is {Kind(real)}");
		if (ours.IsClass && !IsStatic(ours) && ours.BaseType?.ToString() != real.BaseType?.ToString())
			problems.Add($"{name}: base {ours.BaseType} but real is {real.BaseType}");
		var realInterfaces = real.GetInterfaces().Select(i => i.ToString()).ToHashSet();
		foreach (var i in ours.GetInterfaces())
			if (!realInterfaces.Contains(i.ToString()))
				problems.Add($"{name}: implements {i} which the real type does not");
		CheckContentProperty(ours, real, problems);
		if (ours.IsEnum)
		{
			CheckEnum(ours, real, problems);
			return;
		}
		if (typeof(Delegate).IsAssignableFrom(ours.BaseType ?? ours) || ours.BaseType?.FullName == "System.MulticastDelegate")
		{
			CheckMethod(ours, real, ours.GetMethod("Invoke")!, problems, true);
			return;
		}
		var ourInterfaceMembers = ours.GetInterfaces().SelectMany(i => i.GetMembers()).Select(m => m.Name).ToHashSet();
		foreach (var ctor in ours.GetConstructors(Declared).Where(IsVisible))
			CheckConstructor(ours, real, ctor, problems);
		foreach (var field in ours.GetFields(Declared).Where(f => f.IsPublic || f.IsFamily))
			CheckField(ours, real, field, problems);
		foreach (var property in ours.GetProperties(Declared).Where(IsVisible))
			CheckProperty(ours, real, property, ourInterfaceMembers, problems);
		foreach (var e in ours.GetEvents(Declared).Where(e => IsVisible(e.AddMethod!)))
			CheckEvent(ours, real, e, problems);
		foreach (var method in ours.GetMethods(Declared).Where(m => !m.IsSpecialName && IsVisible(m)))
			CheckMethod(ours, real, method, problems, !ourInterfaceMembers.Contains(method.Name));
	}

	static bool IsGeneratedHook(Type t) =>
		t.GetCustomAttributesData().Any(a => a.AttributeType.Name == "GtkGeneratedHookAttribute");

	static string Kind(Type t) =>
		t.IsEnum ? "enum" : t.IsInterface ? "interface"
			: t.IsValueType ? "struct"
			: t.BaseType?.FullName == "System.MulticastDelegate" ? "delegate" : "class";

	// A C# static class is a sealed class with static members in the projection.
	static bool IsStatic(Type t) => t.IsAbstract && t.IsSealed;

	static bool IsVisible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;

	static bool IsVisible(PropertyInfo p) =>
		(p.GetMethod != null && IsVisible(p.GetMethod)) || (p.SetMethod != null && IsVisible(p.SetMethod));

	static string Params(MethodBase m) => string.Join(", ", m.GetParameters().Select(p => p.ParameterType.ToString()));

	static string ParamNames(MethodBase m) => string.Join(", ", m.GetParameters().Select(p => p.Name));

	static IEnumerable<Type> Chain(Type t)
	{
		for (var current = t; current != null; current = current.BaseType)
			yield return current;
	}

	static void CheckContentProperty(Type ours, Type real, List<string> problems)
	{
		string? Name(Type t) => t.GetCustomAttributesData()
			.Where(a => a.AttributeType.Name == "ContentPropertyAttribute")
			.Select(a => a.NamedArguments.FirstOrDefault(n => n.MemberName == "Name").TypedValue.Value as string)
			.FirstOrDefault();
		string? mine = Name(ours);
		if (mine != null && Name(real) != mine)
			problems.Add($"{ours.FullName}: [ContentProperty(Name=\"{mine}\")] but real is \"{Name(real)}\"");
	}

	static void CheckEnum(Type ours, Type real, List<string> problems)
	{
		var realValues = real.GetFields(BindingFlags.Public | BindingFlags.Static)
			.ToDictionary(f => f.Name, f => Convert.ToInt64(f.GetRawConstantValue()));
		foreach (var f in ours.GetFields(BindingFlags.Public | BindingFlags.Static))
		{
			long value = Convert.ToInt64(f.GetRawConstantValue());
			if (!realValues.TryGetValue(f.Name, out long other))
				problems.Add($"{ours.FullName}.{f.Name}: no such enum member in the real type");
			else if (other != value)
				problems.Add($"{ours.FullName}.{f.Name}: value {value} but real is {other}");
		}
	}

	static void CheckConstructor(Type ours, Type real, ConstructorInfo ctor, List<string> problems)
	{
		var match = real.GetConstructors(Declared).Where(IsVisible)
			.FirstOrDefault(c => Params(c) == Params(ctor));
		string who = $"{ours.FullName}..ctor({Params(ctor)})";
		if (match == null)
			problems.Add(who + ": no such constructor in the real type");
		else if (ParamNames(match) != ParamNames(ctor))
			problems.Add($"{who}: parameter names ({ParamNames(ctor)}) but real has ({ParamNames(match)})");
		else if (ctor.IsPublic && !match.IsPublic)
			problems.Add(who + ": public but real is protected");
	}

	static void CheckField(Type ours, Type real, FieldInfo field, List<string> problems)
	{
		var match = real.GetFields(Declared).FirstOrDefault(f => f.Name == field.Name && (f.IsPublic || f.IsFamily));
		if (match == null)
			problems.Add($"{ours.FullName}.{field.Name}: no such field in the real type");
		else if (match.FieldType.ToString() != field.FieldType.ToString())
			problems.Add($"{ours.FullName}.{field.Name}: type {field.FieldType} but real is {match.FieldType}");
	}

	static void CheckProperty(
		Type ours, Type real, PropertyInfo property, HashSet<string> interfaceMembers, List<string> problems)
	{
		var match = Chain(real).SelectMany(t => t.GetProperties(Declared)).FirstOrDefault(p =>
			p.Name == property.Name && IsVisible(p)
			&& p.GetIndexParameters().Select(i => i.ParameterType.ToString())
				.SequenceEqual(property.GetIndexParameters().Select(i => i.ParameterType.ToString())));
		string who = $"{ours.FullName}.{property.Name}";
		if (match == null)
		{
			if (!interfaceMembers.Contains(property.Name))
				problems.Add(who + ": no such property in the real type");
			return;
		}
		if (match.PropertyType.ToString() != property.PropertyType.ToString())
			problems.Add($"{who}: type {property.PropertyType} but real is {match.PropertyType}");
		if (property.GetMethod != null && IsVisible(property.GetMethod) && (match.GetMethod == null || !IsVisible(match.GetMethod)))
			problems.Add(who + ": has a getter the real property lacks");
		if (property.SetMethod != null && IsVisible(property.SetMethod) && (match.SetMethod == null || !IsVisible(match.SetMethod)))
			problems.Add(who + ": has a setter the real property lacks");
		if (property.GetMethod?.IsStatic != match.GetMethod?.IsStatic && property.GetMethod != null && match.GetMethod != null)
			problems.Add(who + ": static-ness differs");
	}

	static void CheckEvent(Type ours, Type real, EventInfo e, List<string> problems)
	{
		var match = Chain(real).SelectMany(t => t.GetEvents(Declared)).FirstOrDefault(x => x.Name == e.Name);
		if (match == null)
			problems.Add($"{ours.FullName}.{e.Name}: no such event in the real type");
		else if (match.EventHandlerType!.ToString() != e.EventHandlerType!.ToString())
			problems.Add($"{ours.FullName}.{e.Name}: handler {e.EventHandlerType} but real is {match.EventHandlerType}");
	}

	static void CheckMethod(Type ours, Type real, MethodInfo method, List<string> problems, bool required)
	{
		var match = Chain(real).SelectMany(t => t.GetMethods(Declared)).FirstOrDefault(m =>
			m.Name == method.Name && IsVisible(m) && Params(m) == Params(method));
		string who = $"{ours.FullName}.{method.Name}({Params(method)})";
		if (match == null)
		{
			if (required)
				problems.Add(who + ": no such method in the real type");
			return;
		}
		if (match.ReturnType.ToString() != method.ReturnType.ToString())
			problems.Add($"{who}: returns {method.ReturnType} but real returns {match.ReturnType}");
		if (ParamNames(match) != ParamNames(method))
			problems.Add($"{who}: parameter names ({ParamNames(method)}) but real has ({ParamNames(match)})");
		if (match.IsStatic != method.IsStatic)
			problems.Add(who + ": static-ness differs");
		if (method.IsPublic && !match.IsPublic)
			problems.Add(who + ": public but real is protected");
	}
}

public sealed class SealednessTests : IClassFixture<SurfaceFixture>
{
	readonly Reference _context;

	public SealednessTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	/// <summary>
	/// A class sealed in the real projection must be sealed here (an app cannot subclass it on Windows, so code that
	/// compiles here must not rely on it), and a real class an app can derive from (unsealed, with a visible
	/// constructor) must not be sealed here.
	/// </summary>
	[Fact]
	public void Classes_are_sealed_exactly_when_the_real_class_is()
	{
		var problems = new List<string>();
		foreach (var ours in _context.OurTypes().Where(t => t.IsClass && !t.IsAbstract))
		{
			var real = _context.FindReal(ours.FullName!);
			if (real == null || !real.IsClass)
				continue;
			if (real.IsSealed && !real.IsAbstract && !ours.IsSealed)
				problems.Add(ours.FullName + ": unsealed but the real class is sealed");
			else if (!real.IsSealed && ours.IsSealed
				&& real.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
					.Any(c => c.IsPublic || c.IsFamily || c.IsFamilyOrAssembly))
				problems.Add(ours.FullName + ": sealed but the real class can be derived from");
		}
		KnownDifferences.Verify("sealedness", problems);
	}

	[Fact]
	public void Abstract_classes_are_abstract_in_the_real_projection_too()
	{
		var problems = _context.OurTypes()
			.Where(t => t.IsClass && t.IsAbstract && !t.IsSealed)
			.Select(t => (Ours: t, Real: _context.FindReal(t.FullName!)))
			.Where(p => p.Real != null && p.Real.IsClass && !p.Real.IsAbstract)
			.Select(p => p.Ours.FullName + ": abstract but the real class is not")
			.ToList();
		KnownDifferences.Verify("abstractness", problems);
	}
}
