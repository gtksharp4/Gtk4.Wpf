using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	/// <summary>
	/// The template tree of a templated control, so the logical walks (theme, style, data context, focus) reach the
	/// parts of a control that has no content of its own (NumberBox, Slider and the like). Content controls and the
	/// controls with their own children override this.
	/// </summary>
	internal override IEnumerable<DependencyObject> LogicalChildren => TemplateChildren ?? base.LogicalChildren;
}
