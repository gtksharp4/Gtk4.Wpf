using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Xps.Serialization;

namespace System.Windows.Documents.Serialization;

/// <summary>Describes a registered document serializer.</summary>
public sealed class SerializerDescriptor
{
	Type? _factoryType;

	SerializerDescriptor(string displayName, string manufacturerName, Uri manufacturerWebsite,
		string defaultFileExtension)
	{
		DisplayName = displayName;
		ManufacturerName = manufacturerName;
		ManufacturerWebsite = manufacturerWebsite;
		DefaultFileExtension = defaultFileExtension;
	}

	/// <summary>Describes the serializer created by <paramref name="factoryInstance"/>.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="factoryInstance"/> is null.</exception>
	/// <exception cref="ArgumentException">A name, the web site or the extension of the factory is null.</exception>
	public static SerializerDescriptor CreateFromFactoryInstance(ISerializerFactory factoryInstance)
	{
		if (factoryInstance == null) throw new ArgumentNullException(nameof(factoryInstance));
		if (factoryInstance.DisplayName == null)
			throw new ArgumentException("The factory has no DisplayName.", nameof(factoryInstance));
		if (factoryInstance.ManufacturerName == null)
			throw new ArgumentException("The factory has no ManufacturerName.", nameof(factoryInstance));
		if (factoryInstance.ManufacturerWebsite == null)
			throw new ArgumentException("The factory has no ManufacturerWebsite.", nameof(factoryInstance));
		if (factoryInstance.DefaultFileExtension == null)
			throw new ArgumentException("The factory has no DefaultFileExtension.", nameof(factoryInstance));
		Type type = factoryInstance.GetType();
		var assembly = type.Assembly;
		return new SerializerDescriptor(factoryInstance.DisplayName, factoryInstance.ManufacturerName,
			factoryInstance.ManufacturerWebsite, factoryInstance.DefaultFileExtension)
		{
			_factoryType = type,
			AssemblyName = assembly.FullName ?? string.Empty,
			AssemblyPath = SafeLocation(assembly),
			AssemblyVersion = assembly.GetName().Version ?? new Version(),
			FactoryInterfaceName = type.FullName ?? type.Name,
			WinFXVersion = typeof(SerializerDescriptor).Assembly.GetName().Version ?? new Version(),
			IsLoadable = true,
		};
	}

	static string SafeLocation(Reflection.Assembly assembly)
	{
		try
		{
			return assembly.Location;
		}
		catch (NotSupportedException)
		{
			return string.Empty;
		}
	}

	/// <summary>The name shown to users.</summary>
	public string DisplayName { get; }

	/// <summary>The name of the maker of the serializer.</summary>
	public string ManufacturerName { get; }

	/// <summary>The web site of the maker of the serializer.</summary>
	public Uri ManufacturerWebsite { get; }

	/// <summary>The extension, with its dot, of the files the serializer writes.</summary>
	public string DefaultFileExtension { get; }

	/// <summary>The full name of the assembly that holds the factory.</summary>
	public string AssemblyName { get; private set; } = string.Empty;

	/// <summary>The path of the assembly that holds the factory.</summary>
	public string AssemblyPath { get; private set; } = string.Empty;

	/// <summary>The full name of the factory type.</summary>
	public string FactoryInterfaceName { get; private set; } = string.Empty;

	/// <summary>The version of the assembly that holds the factory.</summary>
	public Version AssemblyVersion { get; private set; } = new Version();

	/// <summary>The version of the framework the serializer was registered against.</summary>
	public Version WinFXVersion { get; private set; } = new Version();

	/// <summary>Whether the factory can be created. A descriptor made from an instance always can.</summary>
	public bool IsLoadable { get; private set; }

	internal string Key => DisplayName + "/" + AssemblyName + "/" + AssemblyVersion + "/" + WinFXVersion;

	internal ISerializerFactory? CreateFactory() =>
		_factoryType == null ? null : (ISerializerFactory?)Activator.CreateInstance(_factoryType);

	/// <inheritdoc/>
	public override bool Equals(object? obj) => obj is SerializerDescriptor other && other.Key == Key;

	/// <inheritdoc/>
	public override int GetHashCode() => Key.GetHashCode();
}

/// <summary>
/// Registers document serializers and creates their writers. WPF keeps the registrations in the Windows registry;
/// here they live in the process, so a serializer registered by one run is gone in the next. The built-in XPS
/// serializer is always installed.
/// </summary>
public sealed class SerializerProvider
{
	static readonly object Gate = new object();
	static readonly List<SerializerDescriptor> Registered = new List<SerializerDescriptor>();
	static readonly SerializerDescriptor Xps =
		SerializerDescriptor.CreateFromFactoryInstance(new XpsSerializerFactory());

	/// <summary>Creates a provider.</summary>
	public SerializerProvider()
	{
	}

	/// <summary>The built-in XPS serializer followed by the registered ones.</summary>
	public ReadOnlyCollection<SerializerDescriptor> InstalledSerializers
	{
		get
		{
			lock (Gate)
				return new ReadOnlyCollection<SerializerDescriptor>(new[] { Xps }.Concat(Registered).ToList());
		}
	}

	/// <summary>Registers a serializer.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="serializerDescriptor"/> is null.</exception>
	/// <exception cref="ArgumentException">
	/// It is already registered and <paramref name="overwrite"/> is false.
	/// </exception>
	public static void RegisterSerializer(SerializerDescriptor serializerDescriptor, bool overwrite)
	{
		if (serializerDescriptor == null) throw new ArgumentNullException(nameof(serializerDescriptor));
		lock (Gate)
		{
			int index = Registered.FindIndex(d => d.Equals(serializerDescriptor));
			if (index >= 0 && !overwrite)
				throw new ArgumentException("The serializer is already registered.", serializerDescriptor.Key);
			if (index >= 0)
				Registered[index] = serializerDescriptor;
			else
				Registered.Add(serializerDescriptor);
		}
	}

	/// <summary>Removes a registered serializer.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="serializerDescriptor"/> is null.</exception>
	/// <exception cref="ArgumentException">The serializer is not registered.</exception>
	public static void UnregisterSerializer(SerializerDescriptor serializerDescriptor)
	{
		if (serializerDescriptor == null) throw new ArgumentNullException(nameof(serializerDescriptor));
		lock (Gate)
		{
			if (Registered.RemoveAll(d => d.Equals(serializerDescriptor)) == 0)
				throw new ArgumentException("The serializer is not registered.", serializerDescriptor.Key);
		}
	}

	/// <summary>Creates a writer of the described serializer that writes to <paramref name="stream"/>.</summary>
	/// <exception cref="ArgumentNullException">An argument is null.</exception>
	/// <exception cref="InvalidOperationException">The serializer cannot be loaded.</exception>
	public SerializerWriter CreateSerializerWriter(SerializerDescriptor serializerDescriptor, Stream stream)
	{
		if (serializerDescriptor == null) throw new ArgumentNullException(nameof(serializerDescriptor));
		if (stream == null) throw new ArgumentNullException(nameof(stream));
		if (!serializerDescriptor.IsLoadable)
			throw new InvalidOperationException("The serializer " + serializerDescriptor.DisplayName
				+ " is not loadable.");
		var factory = serializerDescriptor.CreateFactory()
			?? throw new InvalidOperationException("The serializer has no factory.");
		return factory.CreateSerializerWriter(stream);
	}
}
