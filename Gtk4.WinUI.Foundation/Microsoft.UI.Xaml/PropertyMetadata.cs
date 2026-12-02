using System;

namespace Microsoft.UI.Xaml;

public delegate void PropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e);

public delegate object CreateDefaultValueCallback();

public delegate void DependencyPropertyChangedCallback(DependencyObject sender, DependencyProperty dp);

/// <summary>The default value and change callback of a dependency property.</summary>
public class PropertyMetadata
{
	public PropertyMetadata(object defaultValue) : this(defaultValue, null)
	{
	}

	public PropertyMetadata(object defaultValue, PropertyChangedCallback? propertyChangedCallback)
	{
		DefaultValue = defaultValue;
		ChangedCallback = propertyChangedCallback;
	}

	PropertyMetadata(CreateDefaultValueCallback createDefaultValueCallback, PropertyChangedCallback? callback)
	{
		CreateDefaultValueCallback = createDefaultValueCallback
			?? throw new ArgumentNullException(nameof(createDefaultValueCallback));
		ChangedCallback = callback;
	}

	public object DefaultValue { get; } = null!;

	public CreateDefaultValueCallback CreateDefaultValueCallback { get; } = null!;

	internal PropertyChangedCallback? ChangedCallback { get; }

	public static PropertyMetadata Create(object defaultValue) => new PropertyMetadata(defaultValue);

	public static PropertyMetadata Create(object defaultValue, PropertyChangedCallback propertyChangedCallback) =>
		new PropertyMetadata(defaultValue, propertyChangedCallback);

	public static PropertyMetadata Create(CreateDefaultValueCallback createDefaultValueCallback) =>
		new PropertyMetadata(createDefaultValueCallback, null);

	public static PropertyMetadata Create(
		CreateDefaultValueCallback createDefaultValueCallback, PropertyChangedCallback propertyChangedCallback) =>
		new PropertyMetadata(createDefaultValueCallback, propertyChangedCallback);
}
