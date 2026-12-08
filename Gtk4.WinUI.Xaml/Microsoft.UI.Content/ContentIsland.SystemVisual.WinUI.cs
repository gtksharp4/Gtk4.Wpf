using System;
using Microsoft.UI.Dispatching;
using WindowsComposition = global::Windows.UI.Composition;

namespace Microsoft.UI.Content;

public partial class ContentIsland
{
	/// <summary>
	/// Makes an island from a system (<c>Windows.UI.Composition</c>) visual. The layer composes with its own
	/// <c>Microsoft.UI.Composition</c> visuals and has no system compositor, so no system visual can exist and
	/// every call fails: a null argument with <see cref="ArgumentNullException"/>, anything else with
	/// <see cref="PlatformNotSupportedException"/>.
	/// </summary>
	public static ContentIsland CreateForSystemVisual(DispatcherQueue queue, WindowsComposition.Visual root)
	{
		if (queue == null) throw new ArgumentNullException(nameof(queue));
		if (root == null) throw new ArgumentNullException(nameof(root));
		throw new PlatformNotSupportedException("The layer has no system compositor to host a system visual.");
	}

	/// <summary>The islands of a system compositor: none, as the layer has no system compositor (null is an <see cref="ArgumentNullException"/>).</summary>
	public static ContentIsland[] FindAllForSystemCompositor(WindowsComposition.Compositor compositor)
	{
		if (compositor == null) throw new ArgumentNullException(nameof(compositor));
		return Array.Empty<ContentIsland>();
	}

	/// <summary>The island a system visual belongs to: null, as no island is made from a system visual (null is an <see cref="ArgumentNullException"/>).</summary>
	public static ContentIsland GetBySystemVisual(WindowsComposition.Visual child)
	{
		if (child == null) throw new ArgumentNullException(nameof(child));
		return null!;
	}
}
