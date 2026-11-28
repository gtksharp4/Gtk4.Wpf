namespace System.Windows.Media.Imaging;

/// <summary>Data of a <see cref="BitmapSource.DownloadProgress"/> event.</summary>
public class DownloadProgressEventArgs : EventArgs
{
	public int Progress { get; internal set; }
}

public abstract partial class BitmapSource
{
	/// <summary>
	/// Always <c>false</c>: the layer decodes a bitmap when it is first used, so the Download* events never fire
	/// and a bitmap is complete as soon as <c>EndInit</c> returns.
	/// </summary>
	public virtual bool IsDownloading => false;

	/// <summary>Raised when a download completes; never raised (see <see cref="IsDownloading"/>).</summary>
	public virtual event EventHandler? DownloadCompleted { add { } remove { } }

	/// <summary>Raised on download progress; never raised (see <see cref="IsDownloading"/>).</summary>
	public virtual event EventHandler<DownloadProgressEventArgs>? DownloadProgress { add { } remove { } }

	/// <summary>Raised when a download fails; never raised (see <see cref="IsDownloading"/>).</summary>
	public virtual event EventHandler<ExceptionEventArgs>? DownloadFailed { add { } remove { } }
}
