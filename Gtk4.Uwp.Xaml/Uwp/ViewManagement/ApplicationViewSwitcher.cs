using System;
using System.Threading.Tasks;
using Windows.ApplicationModel.Core;
using Windows.Foundation;

namespace Windows.UI.ViewManagement;

public enum ViewSizePreference
{
	Default = 0,
	UseLess = 1,
	UseHalf = 2,
	UseMore = 3,
	UseMinimum = 4,
	UseNone = 5,
	Custom = 6,
}

public enum ApplicationViewSwitchingOptions
{
	Default = 0,
	SkipAnimation = 1,
	ConsolidateViews = 2,
}

/// <summary>
/// Shows the views of <see cref="CoreApplication.CreateNewView()"/>. A view is a GTK toplevel, so showing one means
/// presenting its window: size preferences and the switch animation have no counterpart and are ignored, and
/// <see cref="SwitchAsync(int)"/> shows the target without hiding the view it leaves (the windows of a desktop
/// session do not replace one another). A view id that names no open view throws <see cref="ArgumentException"/>.
/// </summary>
public static class ApplicationViewSwitcher
{
	/// <summary>Not tracked: the layer shows no view on its own when the app is activated.</summary>
	public static void DisableShowingMainViewOnActivation()
	{
	}

	/// <summary>Not tracked: the layer has no system view activation policy.</summary>
	public static void DisableSystemViewActivationPolicy()
	{
	}

	public static IAsyncOperation<bool> TryShowAsStandaloneAsync(int viewId) => Show(viewId);

	public static IAsyncOperation<bool> TryShowAsStandaloneAsync(int viewId, ViewSizePreference sizePreference) =>
		Show(viewId);

	public static IAsyncOperation<bool> TryShowAsStandaloneAsync(
		int viewId, ViewSizePreference sizePreference, int anchorViewId, ViewSizePreference anchorSizePreference) =>
		Show(viewId);

	public static IAsyncAction SwitchAsync(int viewId) => Switch(viewId);

	public static IAsyncAction SwitchAsync(int toViewId, int fromViewId) => Switch(toViewId);

	public static IAsyncAction SwitchAsync(int toViewId, int fromViewId, ApplicationViewSwitchingOptions options) =>
		Switch(toViewId);

	static IAsyncOperation<bool> Show(int viewId)
	{
		var view = Find(viewId);
		var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		Present(view, () => done.SetResult(true), done.SetException);
		return Async.FromTask(done.Task);
	}

	static IAsyncAction Switch(int viewId)
	{
		var view = Find(viewId);
		var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		Present(view, () => done.SetResult(true), done.SetException);
		return Async.FromTask((Task)done.Task);
	}

	static CoreApplicationView Find(int viewId) =>
		CoreApplication.FindView(viewId)
		?? throw new ArgumentException("No open view has the id " + viewId + ".", nameof(viewId));

	// Presenting a toplevel is UI-thread work: run it there, whichever thread asked.
	static void Present(CoreApplicationView view, Action completed, Action<Exception> failed)
	{
		var ui = global::System.Windows.Threading.Dispatcher.Host ?? global::System.Windows.Threading.Dispatcher.CurrentDispatcher;
		ui.BeginInvoke(new Action(() =>
		{
			try
			{
				view.Window.Activate();
				completed();
			}
			catch (Exception ex)
			{
				failed(ex);
			}
		}));
	}
}
