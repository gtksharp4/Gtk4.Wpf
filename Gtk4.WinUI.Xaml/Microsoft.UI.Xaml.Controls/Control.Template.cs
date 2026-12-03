using System;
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
	Microsoft.UI.Xaml.Window? _triggerWindow;
	Action? _triggerWindowDetach;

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
			peer.Template = new WpfC.ControlTemplate { Factory = () => root.Peer };
		root.SetParentCore(this);
		EnsureStateTracking();
		AttachTriggers();
		OnApplyTemplate();
		UpdateVisualState(false);
		return true;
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
		foreach (var group in VisualStateManager.GroupsOf(_templateRoot) ?? new System.Collections.Generic.List<VisualStateGroup>())
		{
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
	}

	// While a template is applied the control's content is shown by the template's ContentPresenter, not by the peer.
	void HostContent(bool templated)
	{
		if (Peer is not WpfC.ContentControl peer)
			return;
		switch (this)
		{
			case ContentControl cc:
				ContentHost.Set(this, peer, templated ? null : cc.Content);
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
		Loaded += (s, e) => AttachTriggers();
	}

	/// <summary>Moves the common and focus states to what the tracked input says; derived controls add their own.</summary>
	internal virtual void UpdateVisualState(bool useTransitions)
	{
		if (_templateRoot == null)
			return;
		string common = !IsEnabled ? "Disabled" : _pressed && _pointerOver ? "Pressed" : _pointerOver ? "PointerOver" : "Normal";
		VisualStateManager.GoToState(this, common, useTransitions);
		string focus = FocusState == FocusState.Unfocused ? "Unfocused"
			: FocusState == FocusState.Pointer ? "PointerFocused" : "Focused";
		if (!IsEnabled || FocusState == FocusState.Unfocused)
			focus = "Unfocused";
		VisualStateManager.GoToState(this, focus, useTransitions);
	}

	// ---- state triggers ----

	void AttachTriggers()
	{
		DetachTriggers();
		var groups = VisualStateManager.GroupsOf(_templateRoot);
		if (groups == null || groups.Count == 0)
			return;
		var window = FindWindow();
		foreach (var group in groups)
			foreach (var state in group.States)
				foreach (var trigger in state.StateTriggers)
					trigger.ActiveChanged += ReevaluateTriggers;
		if (window != null)
		{
			global::Windows.Foundation.TypedEventHandler<object, WindowSizeChangedEventArgs> handler = (s, e) => PushWindowSize(e.Size.Width, e.Size.Height);
			window.SizeChanged += handler;
			_triggerWindow = window;
			_triggerWindowDetach = () => window.SizeChanged -= handler;
			PushWindowSize(window.Bounds.Width, window.Bounds.Height);
		}
		ReevaluateTriggers();
	}

	void DetachTriggers()
	{
		_triggerWindowDetach?.Invoke();
		_triggerWindowDetach = null;
		_triggerWindow = null;
		var groups = VisualStateManager.GroupsOf(_templateRoot);
		if (groups == null)
			return;
		foreach (var group in groups)
			foreach (var state in group.States)
				foreach (var trigger in state.StateTriggers)
					trigger.ActiveChanged -= ReevaluateTriggers;
	}

	void PushWindowSize(double width, double height)
	{
		foreach (var group in VisualStateManager.GroupsOf(_templateRoot) ?? new System.Collections.Generic.List<VisualStateGroup>())
			foreach (var state in group.States)
				foreach (var trigger in state.StateTriggers.OfType<AdaptiveTrigger>())
					trigger.SetWindowSize(width, height);
	}

	void ReevaluateTriggers()
	{
		foreach (var group in VisualStateManager.GroupsOf(_templateRoot) ?? new System.Collections.Generic.List<VisualStateGroup>())
		{
			var picked = group.PickTriggered();
			if (picked != null && !ReferenceEquals(picked, group.CurrentState))
				VisualStateManager.GoToState(this, picked.Name, true);
		}
	}

	Microsoft.UI.Xaml.Window? FindWindow()
	{
		DependencyObject top = this;
		while (top is FrameworkElement fe && fe.ParentCore != null)
			top = fe.ParentCore;
		return WindowRegistry.Live().FirstOrDefault(w => ReferenceEquals(w.Content, top));
	}
}
