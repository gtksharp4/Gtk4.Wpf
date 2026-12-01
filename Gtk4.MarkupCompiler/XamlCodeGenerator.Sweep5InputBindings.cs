using System;
using System.Linq;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler
{
	public partial class XamlCodeGenerator
	{
		const string KeyBindingType = "System.Windows.Input.KeyBinding";
		const string MouseBindingType = "System.Windows.Input.MouseBinding";

		const string KeyType = "System.Windows.Input.Key";
		const string MouseActionType = "System.Windows.Input.MouseAction";

		static readonly System.Collections.Generic.Dictionary<string, string> KeyAliases =
			new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			["CTRL"] = "LeftCtrl", ["CONTROL"] = "LeftCtrl", ["ALT"] = "LeftAlt", ["SHIFT"] = "LeftShift",
			["ESC"] = "Escape", ["PGUP"] = "PageUp", ["PGDN"] = "PageDown", ["INS"] = "Insert",
			["DEL"] = "Delete", ["WIN"] = "LWin", ["WINDOWS"] = "LWin", ["BACKSPACE"] = "Back",
			["BKSP"] = "Back", ["BS"] = "Back", ["ENTER"] = "Return", ["PLUS"] = "OemPlus",
			["MINUS"] = "OemMinus", ["COMMA"] = "OemComma", ["PERIOD"] = "OemPeriod",
			["SEMICOLON"] = "OemSemicolon", ["QUESTION"] = "OemQuestion", ["TILDE"] = "OemTilde",
			["OPENBRACKETS"] = "OemOpenBrackets", ["CLOSEBRACKETS"] = "OemCloseBrackets", ["PIPE"] = "OemPipe",
			["QUOTES"] = "OemQuotes", ["BACKSLASH"] = "OemBackslash", ["BREAK"] = "Cancel",
			["PRINTSCREEN"] = "PrintScreen", ["APPS"] = "Apps", ["PAUSE"] = "Pause", ["SCROLLLOCK"] = "Scroll",
			["NUMLOCK"] = "NumLock",
		};

		// The member of enum fqEnum named by text (case-insensitive), or null when the enum or member is unknown.
		string EnumMember(string fqEnum, string text)
		{
			string[] names = _resolver.GetEnumMemberNames(fqEnum);
			return names?.FirstOrDefault(n => string.Equals(n, text, StringComparison.OrdinalIgnoreCase));
		}

		// Mirrors the layer's KeyConverter at generation time: a digit is D0-D9, a letter is itself, then the
		// alias table, then an enum name. Null when nothing matches, so the element is reported as skipped.
		string ResolveKeyName(string text)
		{
			text = text.Trim();
			if (text.Length == 1 && text[0] >= '0' && text[0] <= '9') return EnumMember(KeyType, "D" + text);
			if (text.Length == 1 && char.IsLetter(text[0])) return EnumMember(KeyType, text);
			if (KeyAliases.TryGetValue(text, out string alias)) return EnumMember(KeyType, alias);
			return EnumMember(KeyType, text);
		}

		// <Window.InputBindings><KeyBinding Command="..." Key="F4" Modifiers="Alt"/> or Gesture="CTRL+R", and
		// <MouseBinding Command="..." MouseAction="LeftDoubleClick"/> or Gesture="Ctrl+LeftClick". A command and
		// parameter given as values make one object-creation expression; a {Binding} for either is set after the
		// binding joins the element's InputBindings, whose element is its inheritance context (DataContext,
		// RelativeSource FindAncestor). Anything else (a Command property element, an unknown gesture) is left to
		// the skip message.
		bool TryEmitInputBindings(IndentedWriter w, XElement pe, string parentVar, ref int counter)
		{
			if (!_resolver.HasReferences || !_resolver.TypeExists(KeyBindingType) || !pe.Elements().Any()
				|| pe.Nodes().OfType<XText>().Any(t => !string.IsNullOrWhiteSpace(t.Value))) return false;
			var lines = new System.Collections.Generic.List<string>();
			int next = counter;
			foreach (XElement e in pe.Elements())
				if (!TryInputBindingLines(e, parentVar, ref next, lines)) return false;
			counter = next;
			foreach (string l in lines) w.Line(l);
			return true;
		}

		bool TryInputBindingLines(XElement e, string parentVar, ref int counter,
			System.Collections.Generic.List<string> lines)
		{
			string kind = e.Name.LocalName;
			if (e.HasElements || (kind != "KeyBinding" && kind != "MouseBinding")) return false;
			string commandText = (string)e.Attribute("Command");
			string commandBinding = null, cmd = null;
			if (!IsBindingExpression(commandText, out commandBinding))
			{
				cmd = CommandBindingCommand(e);
				if (cmd == null) return false;
			}
			string parameter = null, parameterBinding = null;
			foreach (XAttribute a in e.Attributes().Where(IsPlainAttribute))
			{
				string n = a.Name.LocalName;
				if (n == "Command" || n == "Key" || n == "Modifiers" || n == "MouseAction" || n == "Gesture") continue;
				if (n == "CommandParameter" && IsBindingExpression(a.Value, out string pb)) parameterBinding = pb;
				else if (n == "CommandParameter" && a.Value.IndexOf('{') < 0) parameter = a.Value;
				else return false;
			}
			string gesture = kind == "KeyBinding" ? KeyGestureArguments(e) : MouseGestureExpression(e);
			if (gesture == null) return false;
			string type = kind == "KeyBinding" ? KeyBindingType : MouseBindingType;
			string parameterInit = parameter == null ? "" : $" {{ CommandParameter = \"{EscapeString(parameter)}\" }}";
			if (commandBinding == null && parameterBinding == null)
			{
				lines.Add($"{parentVar}.InputBindings.Add(new global::{type}({cmd}, {gesture}){parameterInit});");
				return true;
			}
			string v = "__ib" + counter++;
			string gestureObject = kind == "KeyBinding"
				? $"new global::System.Windows.Input.KeyGesture({gesture})"
				: gesture;
			lines.Add($"var {v} = new global::{type}(){parameterInit};");
			lines.Add($"{v}.Gesture = {gestureObject};");
			if (cmd != null) lines.Add($"{v}.Command = {cmd};");
			lines.Add($"{parentVar}.InputBindings.Add({v});");
			const string Owner = "global::System.Windows.Input.InputBinding";
			const string Bind = "global::System.Windows.Data.BindingOperations.SetBinding";
			if (commandBinding != null) lines.Add($"{Bind}({v}, {Owner}.CommandProperty, {commandBinding});");
			if (parameterBinding != null)
				lines.Add($"{Bind}({v}, {Owner}.CommandParameterProperty, {parameterBinding});");
			return true;
		}

		// "global::...Key.F4, modifiers" for a KeyBinding's Key/Modifiers or Gesture="CTRL+R"; null when unknown.
		string KeyGestureArguments(XElement e)
		{
			string key = (string)e.Attribute("Key");
			string modifiers = (string)e.Attribute("Modifiers");
			string gestureText = (string)e.Attribute("Gesture");
			if (gestureText != null && key == null && modifiers == null
				&& !TryParseKeyGesture(gestureText, out key, out modifiers)) return null;
			if (key == null || key.IndexOf('{') >= 0 || !TryParseModifiers(modifiers, out string mods)) return null;
			string keyName = ResolveKeyName(key);
			return keyName == null ? null : $"global::System.Windows.Input.Key.{keyName}, {mods}";
		}

		// The MouseGesture of MouseAction="LeftDoubleClick" (with Modifiers) or Gesture="Ctrl+LeftClick" (WPF's
		// MouseGestureConverter: the last token is the action, the rest modifiers); null when unknown.
		string MouseGestureExpression(XElement e)
		{
			string action = (string)e.Attribute("MouseAction");
			string modifiers = (string)e.Attribute("Modifiers");
			string gestureText = (string)e.Attribute("Gesture");
			if (gestureText != null)
			{
				if (action != null || modifiers != null
					|| !TryParseKeyGesture(gestureText, out action, out modifiers)) return null;
			}
			if (action == null || action.IndexOf('{') >= 0 || !TryParseModifiers(modifiers, out string mods))
				return null;
			string actionName = EnumMember(MouseActionType, action.Trim());
			if (actionName == null) return null;
			return "new global::System.Windows.Input.MouseGesture(" + $"global::{MouseActionType}.{actionName}, {mods})";
		}

		// "CTRL+R" is the last token as the key and the rest as modifiers (WPF KeyGestureConverter).
		static bool TryParseKeyGesture(string text, out string key, out string modifiers)
		{
			key = null;
			modifiers = null;
			string[] parts = text.Split('+');
			if (parts.Length == 0 || parts.Any(p => p.Trim().Length == 0)) return false;
			key = parts[parts.Length - 1].Trim();
			modifiers = parts.Length > 1 ? string.Join("+", parts.Take(parts.Length - 1)) : null;
			return true;
		}

		// The ModifierKeys expression for "Alt", "Ctrl+Shift" (WPF ModifierKeysConverter), "None" when absent.
		static bool TryParseModifiers(string text, out string expr)
		{
			expr = "global::System.Windows.Input.ModifierKeys.None";
			if (string.IsNullOrWhiteSpace(text)) return true;
			var names = new System.Collections.Generic.List<string>();
			foreach (string p in text.Split('+'))
			{
				switch (p.Trim().ToLowerInvariant())
				{
					case "ctrl": case "control": names.Add("Control"); break;
					case "alt": names.Add("Alt"); break;
					case "shift": names.Add("Shift"); break;
					case "windows": case "win": names.Add("Windows"); break;
					case "none": break;
					default: return false;
				}
			}
			if (names.Count > 0)
				expr = string.Join(" | ", names.Select(n => "global::System.Windows.Input.ModifierKeys." + n));
			return true;
		}
	}
}
