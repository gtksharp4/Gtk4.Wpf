using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Input;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Control templating: <see cref="Template"/> builds a fresh element tree for this control and hosts it on the WPF
/// peer, replacing the peer's own look; the control's visual state (pointer over, pressed, disabled, focus) is read
/// from the pointer, focus and enabled tracking of the engine and fed to the <see cref="VisualStateManager"/>.
/// </summary>
public partial class Control
{
	ControlTemplate? _appliedTemplate;
	FrameworkElement? _templateRoot;
	bool _stateTracking;
	bool _pointerOver;
	bool _pressed;

	public static DependencyProperty TemplateProperty { get; } = DependencyProperty.Register(
		nameof(Template), typeof(ControlTemplate), typeof(Control), new PropertyMetadata(null!));

	public static DependencyProperty DefaultStyleKeyProperty { get; } = DependencyProperty.Register(
		nameof(DefaultStyleKey), typeof(object), typeof(Control), new PropertyMetadata(null!));

	public ControlTemplate Template
	{
		get => (ControlTemplate)GetValue(TemplateProperty);
		set => SetValue(TemplateProperty, value);
	}

	protected object DefaultStyleKey
	{
		get => GetValue(DefaultStyleKeyProperty);
		set => SetValue(DefaultStyleKeyProperty, value);
	}

	internal object? DefaultStyleKeyCore => GetValue(DefaultStyleKeyProperty);

	/// <summary>The root of the applied template's tree, or null while the control has no template applied.</summary>
	internal FrameworkElement? TemplateRoot => _templateRoot;

	internal bool IsTemplated => _templateRoot != null;

	/// <summary>The element the visual state groups of this control sit on.</summary>
	internal FrameworkElement? VisualStateRoot => _templateRoot ?? (this as UserControl)?.Content as FrameworkElement;

	/// <summary>
	/// Builds the template tree if the control has a template that is not applied yet. Returns true when a template
	/// was applied by this call. The tree is built when <see cref="Template"/> is set; this is for code that needs the
	/// parts right away.
	/// </summary>
	public bool ApplyTemplate()
	{
		var template = Template;
		if (ReferenceEquals(template, _appliedTemplate) && (template == null || _templateRoot != null))
			return false;
		Teardown(template == null);
		_appliedTemplate = template;
		if (template == null)
			return false;
		var root = template.Instantiate(this);
		if (root == null)
			return false;
		HostContent(templated: true);
		_templateRoot = root;
		if (Peer is WpfC.Control peer)
		{
			peer.Template = new WpfC.ControlTemplate { Factory = () => root.Peer };
			// The template draws the background and border; the native widget does not paint them under it.
			peer.ClearValue(WpfC.Control.BackgroundProperty);
			peer.ClearValue(WpfC.Control.BorderBrushProperty);
			peer.ClearValue(WpfC.Control.BorderThicknessProperty);
			// Padding and content alignment belong to the template (TemplateBinding); the root fills the control.
			peer.ClearValue(WpfC.Control.PaddingProperty);
			peer.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
			peer.VerticalContentAlignment = Wpf.VerticalAlignment.Stretch;
		}
		root.SetParentCore(this);
		if (this is ContentControl)
			BindImplicitContentPresenters(root);
		ClearTemplatedHostChrome();
		EnsureStateTracking();
		AttachTriggers();
		OnApplyTemplate();
		UpdateVisualState(false);
		return true;
	}

	// As in WinUI, a ContentPresenter in a ContentControl's template that leaves Content unset presents the control's
	// Content, ContentTemplate and ContentTemplateSelector, as if each were a {TemplateBinding}. A presenter inside a
	// nested control belongs to that control.
	static void BindImplicitContentPresenters(UIElement root)
	{
		foreach (var presenter in TemplatePresenters(root))
		{
			BindImplicit(presenter, ContentPresenter.ContentProperty, nameof(ContentControl.Content));
			BindImplicit(presenter, ContentPresenter.ContentTemplateProperty, nameof(ContentControl.ContentTemplate));
			BindImplicit(presenter, ContentPresenter.ContentTemplateSelectorProperty,
				nameof(ContentControl.ContentTemplateSelector));
		}
	}

	static IEnumerable<ContentPresenter> TemplatePresenters(UIElement element)
	{
		if (element is ContentPresenter presenter)
		{
			yield return presenter;
			yield break;
		}
		if (element is Control)
			yield break;
		foreach (var child in element.LogicalChildren.OfType<UIElement>())
			foreach (var found in TemplatePresenters(child))
				yield return found;
	}

	static void BindImplicit(ContentPresenter presenter, DependencyProperty dp, string path)
	{
		if (presenter.HasLocalValue(dp) || presenter.GetBindingExpression(dp) != null)
			return;
		Data.BindingOperations.SetBinding(presenter, dp, new Data.Binding
		{
			Path = new PropertyPath(path),
			RelativeSource = new Data.RelativeSource { Mode = Data.RelativeSourceMode.TemplatedParent },
			Mode = Data.BindingMode.OneWay,
		});
	}

	/// <summary>The element of the applied template with the given x:Name; null when there is none.</summary>
	protected DependencyObject GetTemplateChild(string childName)
	{
		if (childName == null) throw new ArgumentNullException(nameof(childName));
		return (_templateRoot == null ? null : FrameworkElement.FindNameIn(_templateRoot, childName) as DependencyObject)!;
	}

	void Teardown(bool restoreContent)
	{
		if (_templateRoot == null)
			return;
		DetachTriggers();
		foreach (var group in VisualStateManager.GroupsOf(_templateRoot) ?? new global::System.Collections.Generic.List<VisualStateGroup>())
		{
			group.StopTransitions();
			group.CurrentState?.Deactivate();
			group.CurrentState = null!;
		}
		var old = _templateRoot;
		_templateRoot = null;
		if (Peer is WpfC.Control peer)
			peer.Template = null;
		old.SetParentCore(null);
		if (restoreContent)
			HostContent(templated: false);
		if (restoreContent && Peer is WpfC.Control restored)
		{
			if (HasLocalValue(BackgroundProperty) || GetValue(BackgroundProperty) != null)
				restored.Background = Background.ToWpf();
			if (HasLocalValue(BorderBrushProperty) || GetValue(BorderBrushProperty) != null)
				restored.BorderBrush = BorderBrush.ToWpf();
			if (HasLocalValue(BorderThicknessProperty)) restored.BorderThickness = BorderThickness.ToWpf();
			restored.Padding = Padding.ToWpf();
			restored.HorizontalContentAlignment = HorizontalContentAlignment.ToWpf();
			restored.VerticalContentAlignment = VerticalContentAlignment.ToWpf();
			(this as UserControl)?.StretchUntemplatedContent();
		}
	}

	// While a template is applied the control's content is shown by the template's ContentPresenter, not by the peer.
	void HostContent(bool templated)
	{
		if (Peer is not WpfC.ContentControl peer)
			return;
		switch (this)
		{
			case ContentControl when templated:
				ContentHost.Set(this, peer, null);
				break;
			case ContentControl cc:
				cc.PresentContent(cc.Content);
				break;
			case UserControl uc when templated:
				ContentHost.Set(this, peer, null);
				break;
			case UserControl uc:
				ContentHost.Set(this, peer, uc.Content);
				break;
		}
	}

	// ---- visual state, fed by the engine's pointer, focus and enabled tracking ----

	void EnsureStateTracking()
	{
		if (_stateTracking)
			return;
		_stateTracking = true;
		PointerEntered += (s, e) => { _pointerOver = true; UpdateVisualState(true); };
		PointerExited += (s, e) => { _pointerOver = false; UpdateVisualState(true); };
		PointerPressed += (s, e) => { _pressed = true; UpdateVisualState(true); };
		PointerReleased += (s, e) => { _pressed = false; UpdateVisualState(true); };
		PointerCaptureLost += (s, e) => { _pressed = false; UpdateVisualState(true); };
		GotFocus += (s, e) => UpdateVisualState(true);
		LostFocus += (s, e) => UpdateVisualState(true);
		RegisterPropertyChangedCallback(IsEnabledProperty, (o, p) => UpdateVisualState(true));

	}

	/// <summary>Moves the common and focus states to what the tracked input says; derived controls add their own.</summary>
	internal virtual void UpdateVisualState(bool useTransitions)
	{
		if (_templateRoot == null)
			return;
		string common = !IsEnabled ? "Disabled" : _pressed && _pointerOver ? "Pressed" : _pointerOver ? "PointerOver" : "Normal";
		VisualStateManager.GoToState(this, CommonStateName(common), useTransitions);
		UpdateExtraStates(useTransitions);
		string focus = FocusState == FocusState.Unfocused ? "Unfocused"
			: FocusState == FocusState.Pointer ? "PointerFocused" : "Focused";
		if (!IsEnabled || FocusState == FocusState.Unfocused)
			focus = "Unfocused";
		VisualStateManager.GoToState(this, focus, useTransitions);
	}

	// ---- state triggers ----

	void AttachTriggers() => StateTriggerHost.Hook(this, this, () => VisualStateRoot);

	void DetachTriggers() => StateTriggerHost.Release(this);

	/// <summary>Called when a UserControl's content changes: its content element carries the state groups.</summary>
	internal void HookContentStateTriggers() => AttachTriggers();

	/// <summary>The children the logical walks see for a templated control: the template tree, else none.</summary>
	internal IEnumerable<DependencyObject>? TemplateChildren =>
		_templateRoot == null ? null : new DependencyObject[] { _templateRoot };

	/// <summary>
	/// The elements of the control's own content, not of its template: the name scope of a templated control is
	/// the content, the names inside the template belong to the template.
	/// </summary>
	internal IEnumerable<DependencyObject> ContentChildren => this switch
	{
		ContentControl { Content: UIElement element } => new DependencyObject[] { element },
		UserControl { Content: { } element } => new DependencyObject[] { element },
		_ => Array.Empty<DependencyObject>(),
	};
}
