using System;
using System.ComponentModel;

namespace Microsoft.UI.Xaml
{
	/// <summary>Supplies the services a markup extension asks for while XAML is being applied.</summary>
	public interface IXamlServiceProvider
	{
		object GetService(Type type);
	}
}

namespace Microsoft.UI.Xaml.Markup
{
	/// <summary>The base of a custom markup extension: <c>{local:MyExtension Arg=1}</c> calls <see cref="ProvideValue()"/>.</summary>
	public partial class MarkupExtension
	{
		public MarkupExtension()
		{
		}

		/// <summary>The value the extension stands for. The base implementation returns null.</summary>
		protected virtual object ProvideValue() => null!;

		/// <summary>
		/// The value the extension stands for, with the services of the markup being applied. The base implementation
		/// calls <see cref="ProvideValue()"/>.
		/// </summary>
		protected virtual object ProvideValue(IXamlServiceProvider serviceProvider) => ProvideValue();

		internal object? ProvideValueCore(IXamlServiceProvider serviceProvider) => ProvideValue(serviceProvider);
	}

	/// <summary>The type of the value a markup extension provides.</summary>
	[AttributeUsage(AttributeTargets.Class)]
	public sealed class MarkupExtensionReturnTypeAttribute : Attribute
	{
		public Type ReturnType = null!;

		public MarkupExtensionReturnTypeAttribute()
		{
		}
	}

	/// <summary>The property a markup extension's value is assigned to.</summary>
	public sealed class ProvideValueTargetProperty
	{
		public ProvideValueTargetProperty()
		{
			DeclaringType = typeof(object);
			Name = string.Empty;
			Type = typeof(object);
		}

		internal ProvideValueTargetProperty(Type declaringType, string name, Type type)
		{
			DeclaringType = declaringType;
			Name = name;
			Type = type;
		}

		public Type DeclaringType { get; }

		public string Name { get; }

		public Type Type { get; }
	}

	/// <summary>The object and property a markup extension is evaluated for.</summary>
	public interface IProvideValueTarget
	{
		object TargetObject { get; }

		/// <summary>A <see cref="ProvideValueTargetProperty"/>, or null when the value is not for a property.</summary>
		object TargetProperty { get; }
	}

	public interface IRootObjectProvider
	{
		object RootObject { get; }
	}

	public interface IUriContext
	{
		Uri BaseUri { get; }
	}

	public interface IXamlTypeResolver
	{
		Type Resolve(string qualifiedTypeName);
	}
}
