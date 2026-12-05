using System;

namespace WinRT;

/// <summary>
/// The cast helper the Windows App SDK projection puts on every object. Objects here are managed, so no COM interface
/// query is involved: the cast is the managed cast. The agile-reference and object-reference members of the real
/// class belong to COM interop and are not provided.
/// </summary>
public static class CastExtensions
{
	/// <summary>Casts <paramref name="value"/> to <typeparamref name="TInterface"/>; an invalid cast throws, as in the projection.</summary>
	public static TInterface As<TInterface>(this object value)
	{
		if (value is TInterface typed)
			return typed;
		if (value == null)
			return default!;
		throw new InvalidCastException(
			"The object of type " + value.GetType().FullName + " does not implement " + typeof(TInterface).FullName + ".");
	}
}
