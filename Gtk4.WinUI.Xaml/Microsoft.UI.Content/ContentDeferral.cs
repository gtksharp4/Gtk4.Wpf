using System;

namespace Microsoft.UI.Content;

/// <summary>
/// Holds back the <see cref="ContentIsland.StateChanged"/> notifications of an island until every deferral taken
/// on it is completed. The island's properties already show the new state meanwhile.
/// </summary>
public sealed class ContentDeferral
{
	readonly Action _complete;
	bool _done;

	internal ContentDeferral(Action complete)
	{
		_complete = complete;
	}

	/// <summary>Completes the deferral; a second call does nothing.</summary>
	public void Complete()
	{
		if (_done)
			return;
		_done = true;
		_complete();
	}
}
