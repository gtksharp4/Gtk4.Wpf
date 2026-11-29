namespace System.Windows.Controls;

public abstract partial class Control
{
	internal override FrameworkTemplate? TemplateInternal => Template;

	internal override UIElement? TemplateRootInternal => _templateRoot;

	/// <summary>Whether <see cref="TemplateRootInternal"/> is in the widget tree (a native control keeps it detached).</summary>
	internal virtual bool IsTemplateRootHosted => _templateHost != null && _templateRoot != null;
}
