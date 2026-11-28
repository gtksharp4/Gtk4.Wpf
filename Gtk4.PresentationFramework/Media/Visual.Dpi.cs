namespace System.Windows.Media;

public abstract partial class Visual
{
	/// <summary>Called when the DPI this visual is rendered at changes (for example, moved to another monitor).</summary>
	protected virtual void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) { }

	/// <summary>Runs <see cref="OnDpiChanged"/> for this visual; the seam the GTK scale-factor notification calls.</summary>
	internal void RaiseDpiChanged(DpiScale oldDpi, DpiScale newDpi) => OnDpiChanged(oldDpi, newDpi);
}
