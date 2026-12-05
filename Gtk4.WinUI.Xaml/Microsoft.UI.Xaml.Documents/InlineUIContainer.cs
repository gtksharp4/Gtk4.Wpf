using System.Text;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// An inline that hosts a <see cref="UIElement"/> in the flow of a <c>TextBlock</c> or <c>RichTextBlock</c> paragraph.
/// The element is drawn and laid out by the engine's inline host. It is not a child of the text control in the element
/// tree: it does not inherit the text control's DataContext or resources through <see cref="FrameworkElement.Parent"/>.
/// It contributes no characters to the text. Limitation: the engine creates the host when the text control's widget
/// is created, so a container added to a text control that is already shown is not displayed; add containers before
/// the control is shown (as XAML loading does).
/// </summary>
[Markup.ContentProperty(Name = "Child")]
public sealed class InlineUIContainer : Inline
{
	UIElement? _child;

	public InlineUIContainer()
	{
	}

	public UIElement Child
	{
		get => _child!;
		set
		{
			if (ReferenceEquals(_child, value))
				return;
			_child = value;
			Owner?.Invoke();
		}
	}

	internal override void AppendText(StringBuilder text)
	{
	}

	internal override WpfD.Inline CreatePeerInline()
	{
		var peer = _child == null ? new WpfD.InlineUIContainer() : new WpfD.InlineUIContainer(_child.Peer);
		ApplyTextProperties(peer);
		return peer;
	}
}
