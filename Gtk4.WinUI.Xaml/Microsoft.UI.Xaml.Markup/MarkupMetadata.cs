using System;
using System.Collections.Generic;
using Windows.Storage.Streams;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>Marks the assembly that holds the full XAML metadata provider of the app (a build-time marker).</summary>
public sealed class FullXamlMetadataProviderAttribute : Attribute
{
	public FullXamlMetadataProviderAttribute()
	{
	}
}

/// <summary>
/// Implemented by an object that wants to switch off the diagnostics (the binding failure messages) of an
/// <c>x:Bind</c> scope at a position of the markup. The layer's generated code does not call it.
/// </summary>
public interface IXamlBindScopeDiagnostics
{
	void Disable(int lineNumber, int columnNumber);
}

/// <summary>The position of the XAML error that stopped <see cref="XamlBinaryWriter.Write"/>.</summary>
public struct XamlBinaryWriterErrorInformation : IEquatable<XamlBinaryWriterErrorInformation>
{
	public uint InputStreamIndex;
	public uint LineNumber;
	public uint LinePosition;

	public XamlBinaryWriterErrorInformation(uint _InputStreamIndex, uint _LineNumber, uint _LinePosition)
	{
		InputStreamIndex = _InputStreamIndex;
		LineNumber = _LineNumber;
		LinePosition = _LinePosition;
	}

	public bool Equals(XamlBinaryWriterErrorInformation other) =>
		InputStreamIndex == other.InputStreamIndex && LineNumber == other.LineNumber && LinePosition == other.LinePosition;

	public override bool Equals(object? obj) => obj is XamlBinaryWriterErrorInformation other && Equals(other);

	public override int GetHashCode() => HashCode.Combine(InputStreamIndex, LineNumber, LinePosition);

	public static bool operator ==(XamlBinaryWriterErrorInformation left, XamlBinaryWriterErrorInformation right) =>
		left.Equals(right);

	public static bool operator !=(XamlBinaryWriterErrorInformation left, XamlBinaryWriterErrorInformation right) =>
		!left.Equals(right);
}

/// <summary>
/// Compiles XAML to XBF, the binary format of the Windows XAML engine. The layer has no XBF: it compiles markup to
/// C# at build time (the MarkupCompiler) and parses text XAML at run time (<c>XamlReader</c>), so <see cref="Write"/>
/// always throws <see cref="PlatformNotSupportedException"/> after checking its arguments.
/// </summary>
public sealed class XamlBinaryWriter
{
	XamlBinaryWriter()
	{
	}

	public static XamlBinaryWriterErrorInformation Write(
		IList<IRandomAccessStream> inputStreams, IList<IRandomAccessStream> outputStreams,
		IXamlMetadataProvider xamlMetadataProvider)
	{
		if (inputStreams == null) throw new ArgumentNullException(nameof(inputStreams));
		if (outputStreams == null) throw new ArgumentNullException(nameof(outputStreams));
		if (xamlMetadataProvider == null) throw new ArgumentNullException(nameof(xamlMetadataProvider));
		if (inputStreams.Count != outputStreams.Count)
			throw new ArgumentException("There must be one output stream for each input stream.", nameof(outputStreams));
		throw new PlatformNotSupportedException(
			"XBF (binary XAML) is a format of the Windows XAML engine; this layer compiles XAML to C# instead.");
	}
}
