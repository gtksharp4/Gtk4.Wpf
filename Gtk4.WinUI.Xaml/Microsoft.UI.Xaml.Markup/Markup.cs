using System;

namespace Microsoft.UI.Xaml.Markup;

[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public sealed class ContentPropertyAttribute : Attribute
{
	public string Name = string.Empty;
}

public class XamlParseException : Exception
{
	public XamlParseException()
	{
	}

	public XamlParseException(string message) : base(message)
	{
	}

	public XamlParseException(string message, Exception innerException) : base(message, innerException)
	{
	}
}
