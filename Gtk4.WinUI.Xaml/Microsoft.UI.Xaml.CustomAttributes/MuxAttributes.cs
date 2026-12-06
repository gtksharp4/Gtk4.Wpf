using System;

namespace Microsoft.UI.Xaml.CustomAttributes;

// Build-time markers of the WinUI controls' property generator. They carry data only: nothing reads them at run time.

public sealed class MUXHasCustomActivationFactoryAttribute : Attribute
{
	public MUXHasCustomActivationFactoryAttribute()
	{
	}
}

public sealed class MUXOverrideEnsurePropertiesAttribute : Attribute
{
	public MUXOverrideEnsurePropertiesAttribute()
	{
	}
}

public sealed class MUXPropertyNeedsDependencyPropertyFieldAttribute : Attribute
{
	public MUXPropertyNeedsDependencyPropertyFieldAttribute()
	{
	}
}

public sealed class MUXPropertyChangedCallbackAttribute : Attribute
{
	public bool enable;

	public MUXPropertyChangedCallbackAttribute()
	{
	}
}

public sealed class MUXPropertyChangedCallbackMethodNameAttribute : Attribute
{
	public string value = string.Empty;

	public MUXPropertyChangedCallbackMethodNameAttribute()
	{
	}
}

public sealed class MUXPropertyDefaultValueAttribute : Attribute
{
	public string value = string.Empty;

	public MUXPropertyDefaultValueAttribute()
	{
	}
}

public sealed class MUXPropertyTypeAttribute : Attribute
{
	public string value = string.Empty;

	public MUXPropertyTypeAttribute()
	{
	}
}

public sealed class MUXPropertyValidationCallbackAttribute : Attribute
{
	public string value = string.Empty;

	public MUXPropertyValidationCallbackAttribute()
	{
	}
}
