using System.Collections.Generic;

namespace System.Windows.Media.Animation;

/// <summary>An ordered, freezable list of <see cref="PointKeyFrame"/>.</summary>
public partial class PointKeyFrameCollection : Freezable
{
	/// <summary>The shared frozen empty collection.</summary>
	public static PointKeyFrameCollection Empty { get; } = MakeEmpty();

	/// <summary>Creates an empty collection.</summary>
	public PointKeyFrameCollection() { }

	static PointKeyFrameCollection MakeEmpty()
	{
		var c = new PointKeyFrameCollection();
		c.Freeze();
		return c;
	}

	/// <summary>Creates a modifiable clone.</summary>
	public new PointKeyFrameCollection Clone() => (PointKeyFrameCollection)base.Clone();

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new PointKeyFrameCollection();
}
