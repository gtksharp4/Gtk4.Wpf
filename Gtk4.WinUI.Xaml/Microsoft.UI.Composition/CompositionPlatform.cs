using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.UI.Composition.Diagnostics;
using global::Windows.Foundation;

namespace Microsoft.UI.Composition
{
	/// <summary>An object that has a visual: the elements of a XAML tree.</summary>
	public interface IVisualElement
	{
	}

	/// <summary>An <see cref="IVisualElement"/> that gives out its visual.</summary>
	public interface IVisualElement2
	{
		Visual GetVisualInternal();
	}

	/// <summary>
	/// What the compositor version says. Fallback: the layer is not a numbered build of the Windows compositor, so
	/// <see cref="ApiVersion"/> is 1.
	/// </summary>
	public static class CompositionApiInformation
	{
		public static ulong ApiVersion => 1UL;
	}

	/// <summary>The composition engines; the layer draws every tree itself, which is the in-process engine.</summary>
	public enum CompositionEngineType
	{
		System = 0,
		InProcess = 1,
	}

	/// <summary>
	/// Selects the engine of the process. The layer has one engine, in process: asking for it succeeds, asking for the
	/// system engine (the Windows compositor process) fails, and <see cref="GetForSystemEngine"/> throws because no
	/// object lives there.
	/// </summary>
	public static class CompositionEngine
	{
		public static bool TrySetProcessEngine(CompositionEngineType requested) =>
			requested == CompositionEngineType.InProcess;

		public static object GetForInProcessEngine(object compositionObject)
		{
			if (compositionObject == null)
				throw new ArgumentNullException(nameof(compositionObject));
			return compositionObject;
		}

		public static object GetForSystemEngine(object compositionObject)
		{
			if (compositionObject == null)
				throw new ArgumentNullException(nameof(compositionObject));
			throw new NotSupportedException("The layer has no system composition engine.");
		}
	}
}

namespace Microsoft.UI.Composition.Core
{
	/// <summary>
	/// Owns a compositor whose commits the application controls. Changes of the layer's composition objects apply at
	/// once and are drawn at the next frame, so <see cref="Commit"/> has nothing to submit and the previous commit is
	/// always complete; <see cref="CommitNeeded"/> is raised once for the first change after the controller was made or
	/// <see cref="Commit"/> was called, as the real controller does to ask for the next commit.
	/// </summary>
	public sealed class CompositorController : IDisposable
	{
		bool _needed;
		bool _disposed;

		public CompositorController()
		{
			Compositor = new Compositor();
			Compositor.Controller = this;
		}

		public Compositor Compositor { get; }

		public event TypedEventHandler<CompositorController, object>? CommitNeeded;

		public void Commit()
		{
			ThrowIfDisposed();
			_needed = false;
		}

		public IAsyncAction EnsurePreviousCommitCompletedAsync()
		{
			ThrowIfDisposed();
			return Async.FromTask(Task.CompletedTask);
		}

		public void Dispose()
		{
			if (_disposed)
				return;
			_disposed = true;
			Compositor.Controller = null;
			Compositor.Dispose();
		}

		void ThrowIfDisposed()
		{
			if (_disposed)
				throw new ObjectDisposedException(nameof(CompositorController));
		}

		internal void NoteChange()
		{
			if (_needed || _disposed)
				return;
			_needed = true;
			CommitNeeded?.Invoke(this, this);
		}
	}
}

namespace Microsoft.UI.Composition.Diagnostics
{
	/// <summary>Which content a debug overdraw view counts.</summary>
	[Flags]
	public enum CompositionDebugOverdrawContentKinds : uint
	{
		None = 0,
		OffscreenRendered = 1,
		Colors = 2,
		Effects = 4,
		Shadows = 8,
		Lights = 16,
		Surfaces = 32,
		SwapChains = 64,
		All = 4294967295,
	}

	/// <summary>
	/// The debug overlays of a compositor. Fallback: the layer draws no heat maps; the calls record which subtrees were
	/// asked for (<see cref="IsShown"/>, held weakly) and show nothing, as the real overlays are a debugging aid only.
	/// </summary>
	public sealed class CompositionDebugHeatMaps
	{
		readonly ConditionalWeakTable<Visual, string> _shown = new ConditionalWeakTable<Visual, string>();

		internal CompositionDebugHeatMaps()
		{
		}

		/// <summary>The overlay asked for on the subtree ("memory", "overdraw", "redraw"), or null.</summary>
		internal string? IsShown(Visual subtree) => _shown.TryGetValue(subtree, out var kind) ? kind : null;

		static void Check(Visual subtree)
		{
			if (subtree == null)
				throw new ArgumentNullException(nameof(subtree));
		}

		public void Hide(Visual subtree)
		{
			Check(subtree);
			_shown.Remove(subtree);
		}

		public void ShowMemoryUsage(Visual subtree)
		{
			Check(subtree);
			_shown.AddOrUpdate(subtree, "memory");
		}

		public void ShowOverdraw(Visual subtree, CompositionDebugOverdrawContentKinds contentKinds)
		{
			Check(subtree);
			_shown.AddOrUpdate(subtree, "overdraw");
		}

		public void ShowRedraw(Visual subtree)
		{
			Check(subtree);
			_shown.AddOrUpdate(subtree, "redraw");
		}
	}

	/// <summary>The debug settings of a compositor (see <see cref="CompositionDebugHeatMaps"/>).</summary>
	public sealed class CompositionDebugSettings
	{
		static readonly ConditionalWeakTable<Compositor, CompositionDebugSettings> Settings =
			new ConditionalWeakTable<Compositor, CompositionDebugSettings>();

		CompositionDebugSettings()
		{
		}

		public CompositionDebugHeatMaps HeatMaps { get; } = new CompositionDebugHeatMaps();

		public static CompositionDebugSettings TryGetSettings(Compositor compositor)
		{
			if (compositor == null)
				throw new ArgumentNullException(nameof(compositor));
			return Settings.GetValue(compositor, _ => new CompositionDebugSettings());
		}
	}
}

namespace Microsoft.UI.Composition
{
	public sealed partial class Compositor
	{
		internal Core.CompositorController? Controller { get; set; }

		internal void OnObjectChanged() => Controller?.NoteChange();

		/// <summary>Completes at once: a change applies when it is made, and the next frame draws it.</summary>
		public IAsyncAction RequestCommitAsync() => Async.FromTask(Task.CompletedTask);
	}
}
