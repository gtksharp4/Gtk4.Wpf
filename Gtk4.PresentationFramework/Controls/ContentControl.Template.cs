namespace System.Windows.Controls;

public partial class ContentControl
{
	UIElement? _templateHosted;

	internal override bool IsTemplateRootHosted => _templateHosted != null;

	/// <summary>Whether the control's own widget can take a template root (the default Box host).</summary>
	internal virtual bool CanHostTemplateRoot => _box != null;

	/// <summary>Whether the current template root is shown (a native control may keep its GTK look instead).</summary>
	internal virtual bool ShowsTemplateRoot => true;

	/// <summary>Puts the template root's widget into the control's widget.</summary>
	internal virtual void AddTemplateWidget(Gtk.Widget widget) => _box!.Add(widget);

	/// <summary>Takes the template root's widget out of the control's widget.</summary>
	internal virtual void RemoveTemplateWidget(Gtk.Widget widget) => _box!.Remove(widget);

	/// <summary>Shows the control's own content again once no template root is hosted.</summary>
	internal virtual void RestoreOwnContent()
	{
		_box!.Prepend(_label!);
		RefreshPresentation();
	}

	// A ControlTemplate replaces the control's own content widgets; its ContentPresenter shows the content.
	/// <inheritdoc/>
	protected override void ApplyTemplateRoot()
	{
		if (!CanHostTemplateRoot) return;
		var root = ShowsTemplateRoot ? TemplateRootInternal : null;
		if (ReferenceEquals(root, _templateHosted)) return;

		if (_templateHosted != null)
		{
			RemoveTemplateWidget(_templateHosted.Widget);
			_templateHosted.LogicalParent = null;
			_templateHosted = null;
		}
		if (root != null)
		{
			DetachOwnContent();
			root.LogicalParent = this;
			_templateHosted = root;
			AddTemplateWidget(root.Widget);
			OnApplyTemplate();
			return;
		}
		RestoreOwnContent();
	}

	void DetachOwnContent()
	{
		if (_hosted != null)
		{
			UnhostElement(_hosted.Widget);
			ContentResolution.Release(_hosted, _hostedContent);
			_hosted = null;
			_hostedContent = null;
		}
		if (_label != null && _box != null && ReferenceEquals(_label.Parent, _box)) _box.Remove(_label);
	}
}
