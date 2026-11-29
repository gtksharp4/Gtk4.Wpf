using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

public partial class ScrollViewer
{
	IScrollInfo? _scrollInfo;

	/// <summary>
	/// The scrolling region of the template (<c>PART_ScrollContentPresenter</c>), or null without a template.
	/// The ScrollViewer itself stays natively rendered; the presenter maps onto its adjustments.
	/// </summary>
	protected internal IScrollInfo? ScrollInfo => _scrollInfo;

	/// <inheritdoc/>
	protected override void OnTemplateChanged(ControlTemplate? template)
	{
		if (_scrollInfo != null) _scrollInfo.ScrollOwner = null;
		_scrollInfo = null;
		base.OnTemplateChanged(template);
		if (GetTemplateChild("PART_ScrollContentPresenter") is IScrollInfo info)
		{
			_scrollInfo = info;
			info.ScrollOwner = this;
		}
	}
}
