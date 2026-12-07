using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>
/// No public or protected signature may mention a Gtk4.WindowsBase, Gtk4.PresentationFramework or GtkSharp type, so
/// the markup compiler can reflect over the surface and consumer IntelliSense never offers WPF.
/// </summary>
public sealed class PurityTests : IClassFixture<SurfaceFixture>
{
	static readonly string[] Forbidden = { "Gtk4.WindowsBase", "Gtk4.PresentationFramework", "GtkSharp" };

	const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
		| BindingFlags.DeclaredOnly;

	readonly Reference _context;

	public PurityTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Fact]
	public void No_public_or_protected_signature_mentions_the_engine()
	{
		var problems = new List<string>();
		foreach (var type in _context.OurTypes())
		{
			Check(type, type.BaseType, "base type", problems);
			foreach (var i in type.GetInterfaces())
				Check(type, i, "interface", problems);
			foreach (var f in type.GetFields(All).Where(f => f.IsPublic || f.IsFamily))
				Check(type, f.FieldType, "field " + f.Name, problems);
			foreach (var m in type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All))
				.Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly))
			{
				foreach (var p in m.GetParameters())
					Check(type, p.ParameterType, m.Name + " parameter " + p.Name, problems);
				if (m is MethodInfo mi)
					Check(type, mi.ReturnType, m.Name + " return", problems);
			}
			foreach (var e in type.GetEvents(All).Where(e => e.AddMethod!.IsPublic || e.AddMethod.IsFamily))
				Check(type, e.EventHandlerType, "event " + e.Name, problems);
		}
		Assert.True(problems.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, problems));
	}

	[Fact]
	public void No_public_type_lives_outside_the_Windows_namespaces_unless_the_projection_has_it()
	{
		var outside = _context.OurTypes()
			.Where(t => t.Namespace != null && !t.Namespace.StartsWith("Windows.", StringComparison.Ordinal) && _context.FindReal(t.FullName!) == null
				&& t.GetCustomAttributesData().All(a => a.AttributeType.Name != "GtkGeneratedHookAttribute"))
			.Select(t => t.FullName)
			.ToList();
		Assert.True(outside.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, outside));
	}

	static void Check(Type owner, Type? used, string where, List<string> problems)
	{
		if (used == null)
			return;
		foreach (var t in Flatten(used))
		{
			string assembly = t.Assembly.GetName().Name ?? string.Empty;
			if (Forbidden.Any(f => assembly.StartsWith(f, StringComparison.Ordinal)))
				problems.Add($"{owner.FullName}: {where} uses {t.FullName} from {assembly}");
		}
	}

	static IEnumerable<Type> Flatten(Type t)
	{
		yield return t;
		if (t.HasElementType)
			foreach (var e in Flatten(t.GetElementType()!))
				yield return e;
		if (t.IsGenericType)
			foreach (var a in t.GetGenericArguments())
				foreach (var e in Flatten(a))
					yield return e;
	}
}
