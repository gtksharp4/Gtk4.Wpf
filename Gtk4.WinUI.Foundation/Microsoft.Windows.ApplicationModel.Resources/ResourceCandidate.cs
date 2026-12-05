using System;
using System.Collections.Generic;
using System.Text;

namespace Microsoft.Windows.ApplicationModel.Resources;

/// <summary>One value of a resource: a string, a file path or embedded data.</summary>
public sealed class ResourceCandidate
{
	readonly string? _text;
	readonly byte[]? _bytes;

	public ResourceCandidate(ResourceCandidateKind kind, string data)
	{
		if (kind == ResourceCandidateKind.EmbeddedData)
			throw new ArgumentException("Embedded data is created from bytes.", nameof(kind));
		Kind = kind;
		_text = data ?? throw new ArgumentNullException(nameof(data));
	}

	public ResourceCandidate(byte[] data)
	{
		Kind = ResourceCandidateKind.EmbeddedData;
		_bytes = (byte[])(data ?? throw new ArgumentNullException(nameof(data))).Clone();
	}

	public ResourceCandidateKind Kind { get; }

	/// <summary>Always empty: the layer resolves strings by name only, with no qualifiers.</summary>
	public IReadOnlyDictionary<string, string> QualifierValues { get; } = new Dictionary<string, string>();

	/// <summary>The string, or the path for a file; for embedded data the bytes decoded as UTF-8.</summary>
	public string ValueAsString => _text ?? Encoding.UTF8.GetString(_bytes!);

	/// <summary>The embedded data, or the UTF-8 bytes of a string or path.</summary>
	public byte[] ValueAsBytes => _bytes != null ? (byte[])_bytes.Clone() : Encoding.UTF8.GetBytes(_text!);
}
