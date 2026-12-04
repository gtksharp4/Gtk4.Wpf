using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Windows.Foundation.Metadata;

/// <summary>
/// Feature detection answered from what the layer really implements: a type, member or enum value is present when
/// the public surface of <c>Gtk4.WinUI.Foundation</c> or <c>Gtk4.WinUI.Xaml</c> declares it. An API contract is
/// present when the version asked for is not above the baseline the layer implements (see
/// <see cref="IsApiContractPresent(string, ushort, ushort)"/>).
/// </summary>
public static class ApiInformation
{
	static readonly string[] _assemblyNames = { "Gtk4.WinUI.Foundation", "Gtk4.WinUI.Xaml" };

	/// <summary>
	/// The contracts answered, with the highest version present. The Windows App SDK 2.x requires Windows 10 1809,
	/// which is UniversalApiContract 7.0 and FoundationContract 3.0; the layer answers up to those, so an app that
	/// guards a newer API behind a newer contract takes its fallback path instead of calling an API the layer lacks.
	/// </summary>
	static readonly Dictionary<string, (ushort Major, ushort Minor)> _contracts =
		new Dictionary<string, (ushort, ushort)>(StringComparer.Ordinal)
		{
			["Windows.Foundation.UniversalApiContract"] = (7, 0),
			["Windows.Foundation.FoundationContract"] = (3, 0),
		};

	public static bool IsTypePresent(string typeName) => FindType(typeName) != null;

	public static bool IsMethodPresent(string typeName, string methodName) =>
		Methods(typeName, methodName).Any();

	public static bool IsMethodPresent(string typeName, string methodName, uint inputParameterCount) =>
		Methods(typeName, methodName).Any(m => m.GetParameters().Length == inputParameterCount);

	public static bool IsEventPresent(string typeName, string eventName) =>
		Members(typeName).OfType<EventInfo>().Any(e => e.Name == eventName);

	public static bool IsPropertyPresent(string typeName, string propertyName) =>
		Properties(typeName, propertyName).Any();

	public static bool IsReadOnlyPropertyPresent(string typeName, string propertyName) =>
		Properties(typeName, propertyName).Any(p => p.GetMethod != null && p.SetMethod == null);

	public static bool IsWriteablePropertyPresent(string typeName, string propertyName) =>
		Properties(typeName, propertyName).Any(p => p.SetMethod != null);

	public static bool IsEnumNamedValuePresent(string enumTypeName, string valueName)
	{
		var type = FindType(enumTypeName);
		return type != null && type.IsEnum && Enum.GetNames(type).Contains(valueName);
	}

	public static bool IsApiContractPresent(string contractName, ushort majorVersion) =>
		IsApiContractPresent(contractName, majorVersion, 0);

	public static bool IsApiContractPresent(string contractName, ushort majorVersion, ushort minorVersion) =>
		contractName != null && _contracts.TryGetValue(contractName, out var max)
			&& (majorVersion < max.Major || (majorVersion == max.Major && minorVersion <= max.Minor));

	static Type? FindType(string typeName)
	{
		if (string.IsNullOrEmpty(typeName))
			return null;
		foreach (var assembly in Assemblies())
		{
			var type = assembly.GetType(typeName, false);
			if (type != null && type.IsPublic)
				return type;
		}
		return null;
	}

	static IEnumerable<Assembly> Assemblies()
	{
		foreach (var name in _assemblyNames)
		{
			Assembly? assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name);
			if (assembly == null)
			{
				try
				{
					assembly = Assembly.Load(new AssemblyName(name));
				}
				catch (Exception e) when (e is global::System.IO.IOException || e is BadImageFormatException)
				{
					continue;
				}
			}
			yield return assembly;
		}
	}

	const BindingFlags _flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

	static IEnumerable<MemberInfo> Members(string typeName)
	{
		var type = FindType(typeName);
		return type == null ? Enumerable.Empty<MemberInfo>() : type.GetMembers(_flags);
	}

	static IEnumerable<MethodInfo> Methods(string typeName, string methodName) =>
		Members(typeName).OfType<MethodInfo>().Where(m => m.Name == methodName && !m.IsSpecialName);

	static IEnumerable<PropertyInfo> Properties(string typeName, string propertyName) =>
		Members(typeName).OfType<PropertyInfo>().Where(p => p.Name == propertyName);
}
