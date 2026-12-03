using System.Windows.Automation;

namespace WinUIReferenceCapture;

/// <summary>Semantic UI Automation actions: no synthesized mouse or keyboard input, no focus change.</summary>
static class Uia
{
	public static AutomationElement? Find(IntPtr hwnd, string selector, TimeSpan timeout)
	{
		var root = AutomationElement.FromHandle(hwnd);
		var property = selector.StartsWith('#') ? AutomationElement.AutomationIdProperty : AutomationElement.NameProperty;
		var value = selector.StartsWith('#') ? selector.Substring(1) : selector;
		var condition = new PropertyCondition(property, value);
		var deadline = DateTime.UtcNow + timeout;
		do
		{
			var found = root.FindFirst(TreeScope.Descendants, condition);
			if (found != null)
			{
				return found;
			}

			Thread.Sleep(200);
		}
		while (DateTime.UtcNow < deadline);
		return null;
	}

	public static string Act(IntPtr hwnd, string step)
	{
		var colon = step.IndexOf(':');
		var verb = colon < 0 ? step : step.Substring(0, colon);
		var target = colon < 0 ? "" : step.Substring(colon + 1);
		if (verb == "wait")
		{
			Thread.Sleep(int.Parse(target));
			return "waited " + target + " ms";
		}

		if (verb == "dump")
		{
			var all = AutomationElement.FromHandle(hwnd).FindAll(TreeScope.Descendants, Condition.TrueCondition);
			var max = int.Parse(target.Length == 0 ? "300" : target);
			for (var i = 0; i < Math.Min(all.Count, max); i++)
			{
				var c = all[i].Current;
				Console.Error.WriteLine($"uia {c.ControlType.ProgrammaticName} name='{c.Name}' id='{c.AutomationId}'");
			}

			return "dumped " + all.Count;
		}

		var element = Find(hwnd, target, TimeSpan.FromSeconds(8))
			?? throw new InvalidOperationException("UIA element not found: " + target);
		switch (verb)
		{
			case "invoke" when element.TryGetCurrentPattern(InvokePattern.Pattern, out var p):
				((InvokePattern)p).Invoke();
				return "InvokePattern.Invoke " + target;
			case "invoke" when element.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var s):
				((SelectionItemPattern)s).Select();
				return "SelectionItemPattern.Select " + target;
			case "invoke" when element.TryGetCurrentPattern(TogglePattern.Pattern, out var t):
				((TogglePattern)t).Toggle();
				return "TogglePattern.Toggle " + target;
			case "select" when element.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var s2):
				((SelectionItemPattern)s2).Select();
				return "SelectionItemPattern.Select " + target;
			case "expand" when element.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var e):
				((ExpandCollapsePattern)e).Expand();
				return "ExpandCollapsePattern.Expand " + target;
			default:
				throw new InvalidOperationException($"{verb} is not supported by {target}");
		}
	}

	/// <summary>
	/// Every element with an AutomationId: control type and bounds in client-area pixels (the origin is the client
	/// rectangle's top left, the same origin as the client PNG). Read-only UI Automation, no input.
	/// </summary>
	public static List<Dictionary<string, object?>> Bounds(IntPtr hwnd, int originX, int originY)
	{
		var result = new List<Dictionary<string, object?>>();
		var all = AutomationElement.FromHandle(hwnd).FindAll(TreeScope.Descendants, Condition.TrueCondition);
		foreach (AutomationElement element in all)
		{
			var c = element.Current;
			if (c.AutomationId.Length == 0)
			{
				continue;
			}

			var r = c.BoundingRectangle;
			result.Add(new Dictionary<string, object?>
			{
				["id"] = c.AutomationId,
				["type"] = c.ControlType.ProgrammaticName.Replace("ControlType.", ""),
				["name"] = c.Name,
				["enabled"] = c.IsEnabled,
				["x"] = (int)Math.Round(r.X) - originX,
				["y"] = (int)Math.Round(r.Y) - originY,
				["width"] = (int)Math.Round(r.Width),
				["height"] = (int)Math.Round(r.Height),
			});
		}

		return result;
	}
}
