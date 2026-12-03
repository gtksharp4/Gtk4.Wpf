using System;

namespace Windows.Storage.FileProperties;

public sealed class BasicProperties
{
	internal BasicProperties(ulong size, DateTimeOffset dateModified)
	{
		Size = size;
		DateModified = dateModified;
		ItemDate = dateModified;
	}

	public DateTimeOffset DateModified { get; }

	public DateTimeOffset ItemDate { get; }

	public ulong Size { get; }
}
