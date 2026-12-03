using System.Collections;

namespace System.Windows.Controls;

public partial class Border
{
	/// <summary>The logical child is <see cref="Child"/>, as for a WPF Decorator.</summary>
	protected internal override IEnumerator? LogicalChildren =>
		Child != null ? new[] { Child }.GetEnumerator() : base.LogicalChildren;
}
