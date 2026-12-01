using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>
/// A simple content label backed by <see cref="Gtk.Label"/>.
/// When <see cref="ContentControl.Content"/> is a string the GTK label text
/// is updated directly; <see cref="UIElement"/> content is not supported
/// (use <see cref="Border"/> or a layout panel for that case).
/// </summary>
public partial class Label : ContentControl
{
	static Label()
	{
		DefaultStyleKeyProperty.OverrideMetadata(typeof(Label),
			new PropertyMetadata(typeof(Label)));
	}

	/// <inheritdoc/>
	protected override System.Windows.Automation.Peers.AutomationPeer? OnCreateAutomationPeer() =>
		new System.Windows.Automation.Peers.LabelAutomationPeer(this);

	/// <summary>The inner label that carries the accessible node; the box around it is only a wrapper.</summary>
	internal Gtk.Widget AccessibleTarget => _label ?? Widget;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_box = new Gtk.Box(Gtk.Orientation.Horizontal, 0);
		_label = new RoundedWidthLabel(string.Empty)
		{
			Xalign = 0f
		};
		if (Content is string text)
			AccessKeyBinding.SetLabel(_label, AccessKeyBinding.Apply(this, text));
		_box.Add(_label);
		RefreshPresentation();
		ApplyTemplateRoot();
		return _box;
	}

	// WPF's Label template pads the content (Padding) and places it by VerticalContentAlignment inside the
	// control: the text sits at the top padding, not centred, when the Label is taller than its text.
	internal override void ApplyTextInset(Gtk.Label label)
	{
		var pad = Padding;
		label.MarginStart = (int)Math.Round(pad.Left);
		label.MarginEnd = (int)Math.Round(pad.Right);
		label.MarginTop = (int)Math.Round(pad.Top);
		label.MarginBottom = (int)Math.Round(pad.Bottom);
		label.Valign = VerticalContentAlignment switch
		{
			VerticalAlignment.Center => Gtk.Align.Center,
			VerticalAlignment.Bottom => Gtk.Align.End,
			VerticalAlignment.Stretch => Gtk.Align.Fill,
			_ => Gtk.Align.Start,
		};
	}
}
