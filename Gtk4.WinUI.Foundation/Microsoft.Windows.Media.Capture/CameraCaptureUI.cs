using System.Threading.Tasks;
using global::Windows.Foundation;
using global::Windows.Storage;

namespace Microsoft.Windows.Media.Capture;

public enum CameraCaptureUIMode
{
	PhotoOrVideo = 0,
	Photo = 1,
	Video = 2,
}

public enum CameraCaptureUIPhotoFormat
{
	Jpeg = 0,
	Png = 1,
	JpegXR = 2,
}

public enum CameraCaptureUIVideoFormat
{
	Mp4 = 0,
	Wmv = 1,
}

public enum CameraCaptureUIMaxPhotoResolution
{
	HighestAvailable = 0,
	VerySmallQvga = 1,
	SmallVga = 2,
	MediumXga = 3,
	Large3M = 4,
	VeryLarge5M = 5,
}

public enum CameraCaptureUIMaxVideoResolution
{
	HighestAvailable = 0,
	LowDefinition = 1,
	StandardDefinition = 2,
	HighDefinition = 3,
}

public sealed class CameraCaptureUIPhotoCaptureSettings
{
	public CameraCaptureUIPhotoCaptureSettings()
	{
	}

	public bool AllowCropping { get; set; } = true;

	public Size CroppedAspectRatio { get; set; }

	public Size CroppedSizeInPixels { get; set; }

	public CameraCaptureUIPhotoFormat Format { get; set; }

	public CameraCaptureUIMaxPhotoResolution MaxResolution { get; set; }
}

public sealed class CameraCaptureUIVideoCaptureSettings
{
	public CameraCaptureUIVideoCaptureSettings()
	{
	}

	public bool AllowTrimming { get; set; }

	public CameraCaptureUIVideoFormat Format { get; set; }

	public float MaxDurationInSeconds { get; set; }

	public CameraCaptureUIMaxVideoResolution MaxResolution { get; set; }
}

/// <summary>
/// The system camera capture dialog. A GTK layer has no such dialog and no camera capture pipeline, so
/// <see cref="CaptureFileAsync"/> completes with <c>null</c>, which is the result the real API gives when the user
/// closes the dialog without capturing; a caller that handles cancellation handles this. The settings are kept
/// and not used.
/// </summary>
public sealed class CameraCaptureUI
{
	public CameraCaptureUI(global::Microsoft.UI.WindowId windowId)
	{
	}

	public CameraCaptureUIPhotoCaptureSettings PhotoSettings { get; } = new CameraCaptureUIPhotoCaptureSettings();

	public CameraCaptureUIVideoCaptureSettings VideoSettings { get; } = new CameraCaptureUIVideoCaptureSettings();

	public IAsyncOperation<StorageFile> CaptureFileAsync(CameraCaptureUIMode mode) =>
		global::Windows.Foundation.Async.FromTask(Task.FromResult<StorageFile>(null!));
}
