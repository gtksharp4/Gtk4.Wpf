using System;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The keyed ScrollViewer template of the UWP generic.xaml that styles copied from it still reference: the template
/// without scroll bars (a presenter showing the content, scrolling both ways), found without XamlControlsResources.
/// </summary>
static class FluentScrollTemplates
{
	public const string ScrollBarless = "ScrollViewerScrollBarlessTemplate";

	[ThreadStatic]
	static ControlTemplate? _scrollBarless;

	public static bool TryGet(string key, out ControlTemplate template)
	{
		template = null!;
		if (key != ScrollBarless)
			return false;
		template = _scrollBarless ??= GtkTemplateRuntime.CreateControlTemplate(typeof(ScrollViewer), owner =>
		{
			var presenter = new ScrollContentPresenter { CanHorizontallyScroll = true, CanVerticallyScroll = true };
			BindingOperations.SetBinding(presenter, ContentPresenter.ContentProperty, new Binding
			{
				Path = new PropertyPath("Content"),
				RelativeSource = new RelativeSource { Mode = RelativeSourceMode.TemplatedParent },
				Mode = BindingMode.OneWay,
			});
			return presenter;
		});
		return true;
	}
}
