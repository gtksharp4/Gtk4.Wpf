using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Storage;

namespace Windows.Media.AppRecording;

public enum AppRecordingSaveScreenshotOption
{
	None = 0,
	HdrContentVisible = 1,
}

/// <summary>Why recording is not available: the layer reports a system that has it switched off.</summary>
public sealed class AppRecordingStatusDetails
{
	internal AppRecordingStatusDetails()
	{
	}

	public bool IsAnyAppBroadcasting => false;

	public bool IsAppInactive => false;

	public bool IsBlockedForApp => false;

	public bool IsCaptureResourceUnavailable => false;

	public bool IsDisabledBySystem => true;

	public bool IsDisabledByUser => false;

	public bool IsGameStreamInProgress => false;

	public bool IsGpuConstrained => false;

	public bool IsTimeSpanRecordingDisabled => true;
}

public sealed class AppRecordingStatus
{
	internal AppRecordingStatus()
	{
	}

	public bool CanRecord => false;

	public bool CanRecordTimeSpan => false;

	public AppRecordingStatusDetails Details { get; } = new AppRecordingStatusDetails();

	public TimeSpan HistoricalBufferDuration => TimeSpan.Zero;
}

public sealed class AppRecordingResult
{
	internal AppRecordingResult(Exception error)
	{
		ExtendedError = error;
	}

	public TimeSpan Duration => TimeSpan.Zero;

	public Exception ExtendedError { get; }

	public bool IsFileTruncated => false;

	public bool Succeeded => false;
}

public sealed class AppRecordingSavedScreenshotInfo
{
	internal AppRecordingSavedScreenshotInfo()
	{
	}

	public StorageFile File { get; } = null!;

	public string MediaEncodingSubtype { get; } = string.Empty;
}

public sealed class AppRecordingSaveScreenshotResult
{
	internal AppRecordingSaveScreenshotResult(Exception error)
	{
		ExtendedError = error;
	}

	public Exception ExtendedError { get; }

	public IReadOnlyList<AppRecordingSavedScreenshotInfo> SavedScreenshotInfos { get; } =
		new AppRecordingSavedScreenshotInfo[0];

	public bool Succeeded => false;
}

/// <summary>
/// The Xbox-style app recording service of Windows, which is not available here: <c>GetStatus().CanRecord</c> is
/// false and every recording or screenshot request completes with <c>Succeeded</c> false and a
/// <see cref="NotSupportedException"/> as <c>ExtendedError</c>. Apps that check <c>CanRecord</c> (as the guarded
/// calls of the gallery do) fall back to their own capture.
/// </summary>
public sealed class AppRecordingManager
{
	static readonly AppRecordingManager _default = new AppRecordingManager();

	AppRecordingManager()
	{
	}

	public IReadOnlyList<string> SupportedScreenshotMediaEncodingSubtypes { get; } = new string[0];

	public static AppRecordingManager GetDefault() => _default;

	public AppRecordingStatus GetStatus() => new AppRecordingStatus();

	public IAsyncOperation<AppRecordingResult> StartRecordingToFileAsync(StorageFile file) =>
		Task.FromResult(new AppRecordingResult(Unavailable())).AsAsyncOperation();

	public IAsyncOperation<AppRecordingResult> RecordTimeSpanToFileAsync(DateTimeOffset startTime, TimeSpan duration,
		StorageFile file) =>
		Task.FromResult(new AppRecordingResult(Unavailable())).AsAsyncOperation();

	public IAsyncOperation<AppRecordingSaveScreenshotResult> SaveScreenshotToFilesAsync(StorageFolder folder,
		string filenamePrefix, AppRecordingSaveScreenshotOption option, IEnumerable<string> requestedFormats) =>
		Task.FromResult(new AppRecordingSaveScreenshotResult(Unavailable())).AsAsyncOperation();

	static Exception Unavailable() => new NotSupportedException("App recording is not available on this platform.");
}
