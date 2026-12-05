using System;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Storage.Streams;

namespace Windows.Graphics.Imaging;

public sealed partial class SoftwareBitmap
{
	/// <summary>
	/// Copies the pixels (tightly packed, in this bitmap's format) into <paramref name="buffer"/> and sets its
	/// Length to their byte count. The buffer's capacity must hold them.
	/// </summary>
	public void CopyToBuffer(IBuffer buffer)
	{
		if (buffer == null)
			throw new ArgumentNullException(nameof(buffer));
		var pixels = Pixels;
		if (buffer.Capacity < pixels.Length)
			throw new ArgumentException("The buffer is too small for the pixels.", nameof(buffer));
		pixels.CopyTo(buffer);
		buffer.Length = (uint)pixels.Length;
	}
}
