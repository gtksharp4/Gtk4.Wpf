using System;

namespace Microsoft.UI.Dispatching;

/// <summary>How <see cref="DispatcherQueue.RunEventLoop(DispatcherRunOptions, DispatcherExitDeferral)"/> reacts to an exit request.</summary>
public enum DispatcherRunOptions
{
	None = 0,
	ContinueOnQuit = 1,
	QuitOnlyLocalLoop = 2,
}
