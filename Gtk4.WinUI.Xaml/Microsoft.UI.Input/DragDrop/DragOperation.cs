using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Microsoft.UI.Content;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using global::Windows.ApplicationModel.DataTransfer;
using global::Windows.Foundation;
using global::Windows.Graphics.Imaging;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input.DragDrop;

/// <summary>
/// A drag that an app drives itself: <see cref="StartAsync"/> starts it at a pointer point on an island, and from then
/// on the mouse over the window decides the target. The innermost island under the pointer that has a
/// <see cref="DragDropManager"/> whose <c>TargetRequested</c> handler names a target gets EnterAsync, then OverAsync on
/// every move, LeaveAsync when the pointer leaves it and DropAsync on the release of the left button that an
/// accepting target answered (Escape cancels). The operation completes with what the drop answered, limited to
/// <see cref="AllowedOperations"/>. A target's asynchronous calls are awaited one at a time. The drag image set with
/// <c>SetDragUIContentFromSoftwareBitmap</c> is accepted and ignored.
/// </summary>
public sealed class DragOperation : IDisposable
{
	readonly TaskCompletionSource<DataPackageOperation> _done = new TaskCompletionSource<DataPackageOperation>();
	readonly Queue<Action> _steps = new Queue<Action>();
	Window? _window;
	DispatcherQueue? _queue;
	DragDropManager? _current;
	IDropOperationTarget? _target;
	DragUIOverride _ui = new DragUIOverride();
	DataPackageOperation _accepted;
	bool _started;
	bool _busy;
	bool _finished;
	global::System.Windows.Point _last;
	DragDropModifiers _modifiers;
	Action? _unhook;

	public DragOperation()
	{
	}

	public DataPackageOperation AllowedOperations { get; set; }

	public DataPackage Data { get; } = new DataPackage();

	public DragUIContentMode DragUIContentMode { get; set; }

	public void SetDragUIContentFromSoftwareBitmap(SoftwareBitmap bitmap)
	{
		if (bitmap == null)
			throw new ArgumentNullException(nameof(bitmap));
	}

	public void SetDragUIContentFromSoftwareBitmap(SoftwareBitmap bitmap, Point anchorPoint) =>
		SetDragUIContentFromSoftwareBitmap(bitmap);

	/// <exception cref="InvalidOperationException">The operation was started, the island is in no window, or the
	/// window already has an operation.</exception>
	public IAsyncOperation<DataPackageOperation> StartAsync(DragDropManager initialTarget, PointerPoint initialPointerPoint)
	{
		if (initialPointerPoint == null)
			throw new ArgumentNullException(nameof(initialPointerPoint));
		return StartAsync(initialTarget, initialPointerPoint.Position);
	}

	/// <summary>Starts at <paramref name="position"/>, in the coordinates of the island of <paramref name="initialTarget"/>.</summary>
	internal IAsyncOperation<DataPackageOperation> StartAsync(DragDropManager initialTarget, Point position)
	{
		if (initialTarget == null)
			throw new ArgumentNullException(nameof(initialTarget));
		if (initialTarget.IsDisposed)
			throw new ObjectDisposedException(nameof(DragDropManager));
		if (_started)
			throw new InvalidOperationException("The drag operation was started already.");
		var window = initialTarget.Island.RootWindow
			?? throw new InvalidOperationException("The island is not shown in a window.");
		if (Active.TryGetValue(window, out _))
			throw new InvalidOperationException("The window already has a drag operation.");
		_started = true;
		_window = window;
		_queue = DispatcherQueue.GetForCurrentThread();
		Active[window] = this;
		var start = ToWindow(initialTarget.Island, position);
		HookWindow(window);
		_modifiers = DragDropModifiers.LeftButton | CurrentKeys();
		Move(start, _modifiers);
		return Async.FromTask(_done.Task);
	}

	public void Dispose()
	{
		if (_started && !_finished)
			Cancel();
	}

	static readonly Dictionary<Window, DragOperation> Active = new Dictionary<Window, DragOperation>();

	/// <summary>The pointer moved to <paramref name="windowPoint"/> (device-independent pixels of the window).</summary>
	internal void Move(Point windowPoint, DragDropModifiers modifiers)
	{
		_last = new global::System.Windows.Point(windowPoint.X, windowPoint.Y);
		_modifiers = modifiers;
		Post(() => DoMove(windowPoint, modifiers));
	}

	/// <summary>The left button was released at <paramref name="windowPoint"/>.</summary>
	internal void Release(Point windowPoint, DragDropModifiers modifiers)
	{
		Move(windowPoint, modifiers);
		Post(() => DoDrop(windowPoint, modifiers));
	}

	internal void Cancel() => Post(() =>
	{
		var target = _target;
		_target = null;
		if (target != null)
			Await(target.LeaveAsync(Info(_last, _modifiers)), () => Finish(DataPackageOperation.None));
		else
			Finish(DataPackageOperation.None);
	});

	void HookWindow(Window window)
	{
		var peer = window.Peer;
		WpfInput.MouseEventHandler move = (s, e) => Move(At(peer, e), _modifiers);
		WpfInput.MouseButtonEventHandler up = (s, e) => Release(At(peer, e), _modifiers);
		WpfInput.KeyEventHandler key = (s, e) =>
		{
			if (e.Key == WpfInput.Key.Escape)
				Cancel();
		};
		peer.PreviewMouseMove += move;
		peer.PreviewMouseLeftButtonUp += up;
		peer.PreviewKeyDown += key;
		global::System.EventHandler closed = (s, e) => Cancel();
		peer.Closed += closed;
		_unhook = () =>
		{
			peer.PreviewMouseMove -= move;
			peer.PreviewMouseLeftButtonUp -= up;
			peer.PreviewKeyDown -= key;
			peer.Closed -= closed;
		};
	}

	static Point At(global::System.Windows.Window peer, WpfInput.MouseEventArgs e)
	{
		var p = e.GetPosition(peer);
		return new Point(p.X, p.Y);
	}

	static DragDropModifiers CurrentKeys()
	{
		var keys = WpfInput.Keyboard.Modifiers;
		var result = DragDropModifiers.None;
		if ((keys & WpfInput.ModifierKeys.Shift) != 0) result |= DragDropModifiers.Shift;
		if ((keys & WpfInput.ModifierKeys.Control) != 0) result |= DragDropModifiers.Control;
		if ((keys & WpfInput.ModifierKeys.Alt) != 0) result |= DragDropModifiers.Alt;
		return result;
	}

	static Point ToWindow(ContentIsland island, Point local)
	{
		var m = island.LocalToClientTransformMatrix;
		var p = Vector2.Transform(new Vector2((float)local.X, (float)local.Y), m);
		return new Point(p.X, p.Y);
	}

	static Point ToLocal(ContentIsland island, Point window)
	{
		if (!Matrix4x4.Invert(island.LocalToClientTransformMatrix, out var inverse))
			return window;
		var p = Vector2.Transform(new Vector2((float)window.X, (float)window.Y), inverse);
		return new Point(p.X, p.Y);
	}

	DragInfo Info(global::System.Windows.Point windowPoint, DragDropModifiers modifiers) =>
		Info(new Point(windowPoint.X, windowPoint.Y), modifiers);

	DragInfo Info(Point windowPoint, DragDropModifiers modifiers)
	{
		var local = _current != null ? ToLocal(_current.Island, windowPoint) : windowPoint;
		return new DragInfo(Data.GetView(), local, modifiers, AllowedOperations);
	}

	/// <summary>The innermost island under the point that has a manager.</summary>
	DragDropManager? ManagerAt(Point windowPoint)
	{
		DragDropManager? best = null;
		int bestDepth = -1;
		foreach (var manager in DragDropManager.OfWindow(_window!))
		{
			var island = manager.Island;
			if (!island.IsConnected || !island.IsSiteVisible)
				continue;
			var local = ToLocal(island, windowPoint);
			var size = island.ActualSize;
			if (local.X < 0 || local.Y < 0 || local.X >= size.X || local.Y >= size.Y)
				continue;
			int depth = 0;
			for (var l = island.Link; l != null; l = l.Parent.Link)
				depth++;
			if (depth > bestDepth)
			{
				best = manager;
				bestDepth = depth;
			}
		}
		return best;
	}

	void DoMove(Point windowPoint, DragDropModifiers modifiers)
	{
		if (_finished)
			return;
		var manager = ManagerAt(windowPoint);
		if (ReferenceEquals(manager, _current) && (manager == null || _target != null))
		{
			if (_target != null)
				Await(_target.OverAsync(Info(windowPoint, modifiers), _ui), r => _accepted = r & AllowedOperations);
			return;
		}
		var old = _target;
		var oldInfo = Info(windowPoint, modifiers);
		_target = null;
		_accepted = DataPackageOperation.None;
		if (old != null)
			Await(old.LeaveAsync(oldInfo), () => Enter(manager, windowPoint, modifiers));
		else
			Enter(manager, windowPoint, modifiers);
	}

	void Enter(DragDropManager? manager, Point windowPoint, DragDropModifiers modifiers)
	{
		_current = manager;
		if (manager == null)
			return;
		var target = manager.RequestTarget();
		if (target == null)
			return;
		_target = target;
		_ui = new DragUIOverride();
		Await(target.EnterAsync(Info(windowPoint, modifiers), _ui), r => _accepted = r & AllowedOperations);
	}

	void DoDrop(Point windowPoint, DragDropModifiers modifiers)
	{
		var target = _target;
		_target = null;
		if (target == null)
		{
			Finish(DataPackageOperation.None);
			return;
		}
		if (_accepted == DataPackageOperation.None)
		{
			Await(target.LeaveAsync(Info(windowPoint, modifiers)), () => Finish(DataPackageOperation.None));
			return;
		}
		Await(target.DropAsync(Info(windowPoint, modifiers)), r => Finish(r & AllowedOperations));
	}

	void Finish(DataPackageOperation result)
	{
		if (_finished)
			return;
		_finished = true;
		_unhook?.Invoke();
		if (_window != null)
			Active.Remove(_window);
		_done.TrySetResult(result);
	}

	// A target's calls run one after the other: a step that starts a call holds the queue until it completes.
	void Post(Action step)
	{
		_steps.Enqueue(step);
		Pump();
	}

	void Pump()
	{
		while (!_busy && _steps.Count > 0)
			_steps.Dequeue()();
	}

	void Await<T>(IAsyncOperation<T> operation, Action<T> next)
	{
		_busy = true;
		void Complete()
		{
			T value = default!;
			try
			{
				if (operation.Status == AsyncStatus.Completed)
					value = operation.GetResults();
			}
			catch (Exception)
			{
				// A target that failed accepts nothing.
			}
			_busy = false;
			next(value);
			Pump();
		}
		Subscribe(operation.Status, h => operation.Completed = (o, s) => h(), Complete);
	}

	void Await(IAsyncAction action, Action next)
	{
		_busy = true;
		void Complete()
		{
			_busy = false;
			next();
			Pump();
		}
		Subscribe(action.Status, h => action.Completed = (o, s) => h(), Complete);
	}

	void Subscribe(AsyncStatus status, Action<Action> attach, Action complete)
	{
		if (status != AsyncStatus.Started)
		{
			complete();
			return;
		}
		attach(() =>
		{
			if (_queue == null || _queue.HasThreadAccess)
				complete();
			else
				_queue.TryEnqueue(() => complete());
		});
	}
}
