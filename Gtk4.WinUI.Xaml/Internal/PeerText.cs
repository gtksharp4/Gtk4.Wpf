using System.Linq;
using System.Text;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>The plain text an automation peer reads out of a control's content or header.</summary>
static class PeerText
{
	public static string Of(object? content)
	{
		if (content == null) return string.Empty;
		if (content is string s) return s;
		if (content is TextBlock block) return block.Text ?? string.Empty;
		if (content is UIElement element)
		{
			var text = new StringBuilder();
			Collect(element, text, 0);
			return text.ToString().Trim();
		}
		return content.ToString() ?? string.Empty;
	}

	static void Collect(DependencyObject node, StringBuilder into, int depth)
	{
		if (depth > 8) return;
		if (node is TextBlock block)
		{
			if (!string.IsNullOrEmpty(block.Text))
				into.Append(into.Length > 0 ? " " : "").Append(block.Text);
			return;
		}
		if (node is UIElement element)
			foreach (var child in element.LogicalChildren.ToList())
				Collect(child, into, depth + 1);
	}
}
