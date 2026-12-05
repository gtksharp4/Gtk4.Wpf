using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public partial class ListViewBase
{
	/// <summary>
	/// Prepares a connected animation for the item. Documented no-op: the animation is remembered under its key and
	/// nothing is drawn between the pages (see <see cref="ConnectedAnimation"/>).
	/// </summary>
	public ConnectedAnimation PrepareConnectedAnimation(string key, object item, string elementName) =>
		ConnectedAnimationService.GetForCurrentView().PrepareToAnimate(key, this);

	/// <summary>
	/// Starts the connected animation on the list. Documented no-op: reports whether it started, which happens once
	/// per animation, and raises its Completed event.
	/// </summary>
	public IAsyncOperation<bool> TryStartConnectedAnimationAsync(ConnectedAnimation animation, object item,
		string elementName)
	{
		if (animation == null)
			throw new ArgumentNullException(nameof(animation));
		return Task.FromResult(animation.TryStart(this)).AsAsyncOperation();
	}
}
