namespace Microsoft.UI.Xaml.Controls;

/// <summary>Marks a field that names a property of an input control, as the generated XAML metadata does.</summary>
[global::System.AttributeUsage(global::System.AttributeTargets.Field)]
public sealed class InputPropertyAttribute : global::System.Attribute
{
	/// <summary>The name of the input property.</summary>
	public string Name = string.Empty;

	public InputPropertyAttribute()
	{
	}
}
