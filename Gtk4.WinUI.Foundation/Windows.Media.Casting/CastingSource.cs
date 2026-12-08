using System;

namespace Windows.Media.Casting;

/// <summary>
/// The content an element offers to a cast receiver. The layer has no casting stack, so nothing creates one:
/// <c>Image.GetAsCastingSource</c> returns <see langword="null"/>.
/// </summary>
public sealed class CastingSource
{
	internal CastingSource()
	{
	}

	/// <summary>The address a receiver can fetch the content from instead of the stream of the element.</summary>
	public Uri PreferredSourceUri { get; set; } = null!;
}
