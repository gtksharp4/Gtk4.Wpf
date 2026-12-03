using System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The visual structure of a <see cref="Control"/>; see <see cref="FrameworkTemplate"/>.</summary>
public sealed class ControlTemplate : FrameworkTemplate
{
	public ControlTemplate()
	{
	}

	public Type TargetType { get; set; } = null!;
}
