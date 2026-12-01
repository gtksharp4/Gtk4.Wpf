using System.Windows.Input;

namespace System.Windows;

/// <summary>
/// Wires GTK 4 input controllers to the WPF routed-event system.
/// Focus + key controllers live here; mouse/motion controllers are in
/// <c>UIElement.GtkMouseInput.cs</c>.
/// Controllers are attached once when the backing widget is first created.
/// </summary>
public abstract partial class UIElement
{
	/// <summary>
	/// Implements the partial hook from <c>UIElement.cs OnWidgetCreated</c>.
	/// Attaches all GTK input controllers and handles a pending focus request.
	/// </summary>
	partial void AttachInputControllersOnCreated(Gtk.Widget widget)
	{
		// Key/focus controllers attach to FocusWidget (may differ from widget for
		// multiline TextBox where focus lives on the inner TextView, not ScrolledWindow).
		var focusTarget = FocusWidget;
		AttachFocusController(focusTarget);
		AttachKeyController(focusTarget);
		AttachClickController(widget);
		AttachMotionController(widget);
		AttachScrollController(widget);
		AttachDragDropOnCreated(widget);

		// Honour a Focus() call that arrived before the widget existed.
		if (_focusRequestedBeforeCreation)
		{
			_focusRequestedBeforeCreation = false;
			focusTarget.GrabFocus();
		}
	}

	// ── Focus controller ─────────────────────────────────────────────────────

	void AttachFocusController(Gtk.Widget widget)
	{
		var focus = new Gtk.EventControllerFocus();
		focus.Enter += OnGtkFocusEnter;
		focus.Leave += OnGtkFocusLeave;
		widget.AddController(focus);
	}

	void OnGtkFocusEnter(object? sender, EventArgs e) => SetFocusedInternal(true);
	void OnGtkFocusLeave(object? sender, EventArgs e) => SetFocusedInternal(false);

	// ── Key controller ───────────────────────────────────────────────────────

	internal Gtk.EventControllerKey? _keyController;

	void AttachKeyController(Gtk.Widget widget)
	{
		var key = _keyController = new Gtk.EventControllerKey();
		key.KeyPressed  += OnGtkKeyPressed;
		key.KeyReleased += OnGtkKeyReleased;
		widget.AddController(key);
	}

	void OnGtkKeyPressed(object o, Gtk.KeyPressedArgs args) =>
		args.RetVal = DispatchGtkKeyPressed(args.Keyval, args.State, GdkEventTime(o));

	// An Enter already dispatched before the widget (DispatchEnterBeforeWidget): its event time and result.
	int? _enterDispatchedAt;
	bool _enterHandled;

	internal static bool IsEnterKeyval(uint keyval) => keyval is 0xff0d or 0xff8d or 0xfe34; // Return, KP_Enter, ISO_Enter

	/// <summary>
	/// Adds a capture-phase controller to <paramref name="widget"/> that raises <c>KeyDown</c> for Enter before
	/// the widget's own key handling, for widgets that consume Enter themselves (GtkText binds it to "activate", so
	/// the bubble-phase controller never sees it). WPF raises KeyDown for Enter on a control that does not handle
	/// it, so key bindings and the default button get it; a handled KeyDown keeps it from the widget.
	/// </summary>
	internal void AttachEnterBeforeWidget(Gtk.Widget widget)
	{
		var enter = new Gtk.EventControllerKey { PropagationPhase = Gtk.PropagationPhase.Capture };
		enter.KeyPressed += (o, args) =>
			args.RetVal = DispatchEnterBeforeWidget(args.Keyval, args.State, GdkEventTime(o));
		widget.AddController(enter);
	}

	internal bool DispatchEnterBeforeWidget(uint keyval, Gdk.ModifierType state, int timestamp)
	{
		if (!IsEnterKeyval(keyval)) return false;
		_enterDispatchedAt = null;
		bool handled = DispatchGtkKeyPressed(keyval, state, timestamp);
		_enterDispatchedAt = timestamp;
		_enterHandled = handled;
		return handled;
	}

	/// <summary>The GTK key controller's press dispatch; returns whether the key was handled.</summary>
	internal bool DispatchGtkKeyPressed(uint keyval, Gdk.ModifierType state, int timestamp)
	{
		// The same Enter reaching the bubble controller after the capture one raised it is not raised twice.
		if (_enterDispatchedAt == timestamp && IsEnterKeyval(keyval)) return _enterHandled;
		var key  = GdkKeyMap.FromKeyval(keyval);
		var mods = GdkKeyMap.FromGdkModifier(state);
		Keyboard.SetKeyDown(key);
		Keyboard.Modifiers = mods;

		// Generate text if the keyval is a printable character.
		string text = KeyvalToString(keyval);
		if (!string.IsNullOrEmpty(text))
		{
			var previewTI = new TextCompositionEventArgs(PreviewTextInputEvent, text, timestamp);
			RaiseEvent(previewTI);
			if (!previewTI.Handled)
			{
				var ti = new TextCompositionEventArgs(TextInputEvent, text, timestamp);
				RaiseEvent(ti);
			}
		}

		// Handled keys must not reach the widget class bindings (a Gtk.Scale would step a second time).
		return RaiseKeyDown(key, mods, timestamp);
	}

	void OnGtkKeyReleased(object o, Gtk.KeyReleasedArgs args) =>
		DispatchGtkKeyReleased(args.Keyval, args.State, GdkEventTime(o));

	internal void DispatchGtkKeyReleased(uint keyval, Gdk.ModifierType state, int timestamp)
	{
		var key  = GdkKeyMap.FromKeyval(keyval);
		var mods = GdkKeyMap.FromGdkModifier(state);
		Keyboard.SetKeyUp(key);
		Keyboard.Modifiers = mods;

		var preview = new KeyEventArgs(PreviewKeyUpEvent, key, KeyStates.None, mods, Key.None, timestamp);
		RaiseEvent(preview);
		if (!preview.Handled)
		{
			var e = new KeyEventArgs(KeyUpEvent, key, KeyStates.None, mods, Key.None, timestamp);
			RaiseEvent(e);
		}
	}

	/// <summary>Returns the printable string for a GDK keyval, or empty for non-printable keys.</summary>
	static string KeyvalToString(uint keyval) => GdkKeyText.FromKeyval(keyval) ?? string.Empty;
}
