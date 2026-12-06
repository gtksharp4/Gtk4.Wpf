using System;
using System.Reflection;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml.Resources;

/// <summary>
/// Resolves <c>{CustomResource key}</c> in markup. Derive from it, override <see cref="GetResource"/> and assign the
/// instance to <see cref="Current"/>; the key, the type name of the target object, the property and the property
/// type name are handed to the override, and its result is assigned to the property (strings are converted to the
/// property type the way an attribute value is).
/// </summary>
public class CustomXamlResourceLoader
{
	static CustomXamlResourceLoader? _current;

	public CustomXamlResourceLoader()
	{
	}

	/// <summary>The loader {CustomResource} uses; null until the app sets one.</summary>
	public static CustomXamlResourceLoader Current
	{
		get => _current!;
		set => _current = value;
	}

	/// <summary>Returns the resource for the key. The base class has no resources and fails.</summary>
	protected virtual object GetResource(string resourceId, string objectType, string propertyName, string propertyType) =>
		throw new XamlParseException("CustomXamlResourceLoader.GetResource is not overridden: {CustomResource "
			+ resourceId + "} cannot be resolved.");

	/// <summary>Resolves a {CustomResource} for the markup of a property, converting the result to <paramref name="type"/>.</summary>
	internal static object? Resolve(string resourceId, string objectType, string propertyName, Type? type)
	{
		var loader = _current ?? throw new XamlParseException(
			"{CustomResource " + resourceId + "} needs CustomXamlResourceLoader.Current to be set.");
		object? value;
		try
		{
			value = loader.GetResource(resourceId, objectType, propertyName, type?.FullName ?? typeof(object).FullName!);
		}
		catch (XamlParseException)
		{
			throw;
		}
		catch (TargetInvocationException e) when (e.InnerException != null)
		{
			throw e.InnerException;
		}
		return value != null && type != null && type != typeof(object) ? XamlBindingHelper.ConvertValue(type, value) : value;
	}
}
