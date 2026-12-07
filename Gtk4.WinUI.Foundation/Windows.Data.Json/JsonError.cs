using System;
using System.Collections.Generic;

namespace Windows.Data.Json;

public enum JsonErrorStatus
{
	Unknown = 0,
	InvalidJsonString = 1,
	InvalidJsonNumber = 2,
	JsonValueNotFound = 3,
	ImplementationLimit = 4,
}

/// <summary>
/// Maps the HRESULT of a JSON failure to a status. The parser of this layer sets the HRESULT of its exceptions to the
/// WEB_E_* values WinRT uses, so <c>JsonError.GetJsonStatus(e.HResult)</c> works on them; the exception types stay the
/// BCL ones (<see cref="ArgumentException"/>, <see cref="KeyNotFoundException"/>), not COMException.
/// </summary>
public static class JsonError
{
	internal const int InvalidJsonString = unchecked((int)0x83750007);
	internal const int InvalidJsonNumber = unchecked((int)0x83750008);
	internal const int JsonValueNotFound = unchecked((int)0x83750009);

	public static JsonErrorStatus GetJsonStatus(int hresult)
	{
		switch (hresult)
		{
			case InvalidJsonString:
				return JsonErrorStatus.InvalidJsonString;
			case InvalidJsonNumber:
				return JsonErrorStatus.InvalidJsonNumber;
			case JsonValueNotFound:
				return JsonErrorStatus.JsonValueNotFound;
			default:
				return JsonErrorStatus.Unknown;
		}
	}
}

sealed class JsonParseException : ArgumentException
{
	public JsonParseException(string message, int hresult)
		: base(message)
	{
		HResult = hresult;
	}
}

sealed class JsonValueNotFoundException : KeyNotFoundException
{
	public JsonValueNotFoundException(string name)
		: base("There is no member '" + name + "'.")
	{
		HResult = JsonError.JsonValueNotFound;
	}
}
