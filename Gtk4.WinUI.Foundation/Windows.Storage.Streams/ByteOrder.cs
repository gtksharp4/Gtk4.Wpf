namespace Windows.Storage.Streams;

/// <summary>The byte order of the numbers in a stream.</summary>
public enum ByteOrder
{
	LittleEndian = 0,
	BigEndian = 1,
}

/// <summary>How a read from an input stream completes.</summary>
public enum InputStreamOptions : uint
{
	None = 0,
	Partial = 1,
	ReadAhead = 2,
}
