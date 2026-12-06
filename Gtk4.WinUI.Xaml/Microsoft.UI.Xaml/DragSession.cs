using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.DataTransfer.DragDrop;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml;

/// <summary>
/// One drag inside the app: the drag source's data, the target under the pointer and the events the targets get.
/// The pointer is driven by the source's mouse events (or by a caller of <see cref="Move"/> and
/// <see cref="Release"/>); the targets are the elements with <c>AllowDrop</c> under the pointer, found by hit
/// testing the window content. Positions are in host coordinates (the top-left of the window content).
/// </summary>
sealed class DragSession
{
	readonly TaskCompletionSource<DataPackageOperation> _result = new TaskCompletionSource<DataPackageOperation>();
	List<UIElement> _chain = new List<UIElement>();
	int _deferrals;
	Action? _afterDeferrals;
	DataPackageOperation _accepted;

	public DragSession(UIElement source)
	{
		Source = source;
	}

	public UIElement Source { get; }

	public DataPackage Data { get; } = new DataPackage();

	public DataPackageOperation AllowedOperations { get; set; }

	public bool IsActive { get; private set; }

	public Task<DataPackageOperation> Task => _result.Task;

	/// <summary>The accepted operation of the last DragEnter or DragOver.</summary>
	public DataPackageOperation Accepted => _accepted;

	/// <summary>The innermost drop target under the pointer, or null.</summary>
	public UIElement? Target => _chain.Count > 0 ? _chain[0] : null;

	public DragOperationDeferral TakeDeferral()
	{
		_deferrals++;
		return new DragOperationDeferral(() =>
		{
			if (--_deferrals == 0)
			{
				var next = _afterDeferrals;
				_afterDeferrals = null;
				next?.Invoke();
			}
		});
	}

	/// <summary>Runs <paramref name="next"/> once every deferral the handlers took is completed.</summary>
	public void WhenIdle(Action next)
	{
		if (_deferrals == 0)
			next();
		else
			_afterDeferrals = next;
	}

	public void Activate() => IsActive = true;

	/// <summary>The pointer moved to <paramref name="host"/>: Leave and Enter for a changed target, then Over.</summary>
	public void Move(Point host, DragDropModifiers modifiers)
	{
		if (!IsActive)
			return;
		var chain = TargetsAt(host);
		bool changed = chain.Count == 0 ? _chain.Count != 0 : _chain.Count == 0 || !ReferenceEquals(chain[0], _chain[0]);
		if (changed && _chain.Count > 0)
			Raise(_chain, host, modifiers, UIElement.DragLeaveEvent, (e, h) => e._dragLeave?.Invoke(e, h),
				preset: DataPackageOperation.None);
		_chain = chain;
		if (chain.Count == 0)
		{
			_accepted = DataPackageOperation.None;
			return;
		}
		if (changed)
			_accepted = Raise(chain, host, modifiers, UIElement.DragEnterEvent, (e, h) => e._dragEnter?.Invoke(e, h),
				DataPackageOperation.None);
		var over = Raise(chain, host, modifiers, UIElement.DragOverEvent, (e, h) => e._dragOver?.Invoke(e, h),
			DataPackageOperation.None);
		_accepted = over;
	}

	/// <summary>The button was released at <paramref name="host"/>: Drop on an accepting target, then DropCompleted.</summary>
	public void Release(Point host, DragDropModifiers modifiers)
	{
		if (!IsActive)
			return;
		Move(host, modifiers);
		var result = DataPackageOperation.None;
		var chain = _chain;
		if (chain.Count > 0 && _accepted != DataPackageOperation.None)
			result = Raise(chain, host, modifiers, UIElement.DropEvent, (e, h) => e._drop?.Invoke(e, h), _accepted);
		_chain = new List<UIElement>();
		WhenIdle(() => Finish(result & AllowedOperations));
	}

	/// <summary>The drag was cancelled (Escape, lost capture): DragLeave on the target, no drop.</summary>
	public void Cancel(Point host, DragDropModifiers modifiers)
	{
		if (!IsActive)
			return;
		if (_chain.Count > 0)
			Raise(_chain, host, modifiers, UIElement.DragLeaveEvent, (e, h) => e._dragLeave?.Invoke(e, h),
				DataPackageOperation.None);
		_chain = new List<UIElement>();
		Finish(DataPackageOperation.None);
	}

	/// <summary>Ends the drag: DropCompleted on the source and the result of <c>StartDragAsync</c>.</summary>
	public void Finish(DataPackageOperation result)
	{
		if (_result.Task.IsCompleted)
			return;
		IsActive = false;
		Source.EndDrag(this, result);
		_result.TrySetResult(result);
	}

	/// <summary>
	/// Raises a drag event on each drop target of the chain, innermost first, with one set of arguments, until a
	/// handler sets Handled. The result is the accepted operation the handlers left, limited to the allowed ones.
	/// </summary>
	DataPackageOperation Raise(List<UIElement> chain, Point host, DragDropModifiers modifiers, RoutedEvent routedEvent,
		Action<UIElement, DragEventArgs> invoke, DataPackageOperation preset)
	{
		var targets = chain.ToArray();
		if (targets.Length == 0)
			return DataPackageOperation.None;
		var args = new DragEventArgs(this, host, modifiers, targets[0]) { AcceptedOperation = preset };
		foreach (var element in targets)
		{
			if (!args.Handled)
				invoke(element, args);
			// Past a handler that handled the event only the handledEventsToo handlers are called.
			element.InvokeHandledToo(routedEvent, args);
		}
		return args.AcceptedOperation & AllowedOperations;
	}

	List<UIElement> TargetsAt(Point host)
	{
		var found = new List<UIElement>();
		var root = Source.XamlRoot?.Content?.Peer ?? Source.Peer;
		var hit = WpfMedia.VisualTreeHelper.HitTest(root, new Wpf.Point(host.X, host.Y));
		for (Wpf.DependencyObject? v = hit?.VisualHit; v != null; v = WpfMedia.VisualTreeHelper.GetParent(v))
			if (UIElement.OwnerOf(v) is { AllowDrop: true } element && !found.Contains(element))
				found.Add(element);
		return found;
	}
}
