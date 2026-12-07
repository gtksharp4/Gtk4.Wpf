using System.Globalization;

namespace System.Windows.Controls;

/// <summary>
/// The selection colours of a GTK text widget, as a CSS provider on the widget (consumed by the WinUI layer). The
/// <c>selection</c> node of an entry or text view is in the focus state while the widget has focus; the colour for
/// the other state is the plain <c>selection</c> rule, which the focused rule overrides.
/// </summary>
internal sealed class SelectionCss
{
	Gtk.CssProvider? _provider;
	Gtk.Widget? _target;

	/// <summary>The CSS last loaded (empty before there is a provider).</summary>
	internal string Css { get; private set; } = string.Empty;

	/// <summary>CSS parse errors GTK reported for the loaded rules.</summary>
	internal int ParseErrors { get; private set; }

	/// <summary>Puts the colours on <paramref name="target"/>; null leaves a state to the theme.</summary>
	internal void Apply(Gtk.Widget? target, Gdk.RGBA? focused, Gdk.RGBA? inactive)
	{
		if (target == null || (_provider == null && focused == null && inactive == null))
			return;
		string css = Build(focused, inactive);
		if (_provider != null && ReferenceEquals(_target, target) && css == Css)
			return;
		if (_provider == null || !ReferenceEquals(_target, target))
		{
			if (_provider != null && _target != null)
				_target.StyleContext.RemoveProvider(_provider);
			_provider = new Gtk.CssProvider();
			_provider.ParsingError += (_, __) => ParseErrors++;
			target.StyleContext.AddProvider(_provider, 650);
			_target = target;
		}
		ParseErrors = 0;
		Css = css;
		_provider.LoadFromData(css);
		target.QueueDraw();
	}

	static string Build(Gdk.RGBA? focused, Gdk.RGBA? inactive)
	{
		var css = new System.Text.StringBuilder();
		if (inactive is Gdk.RGBA i)
			css.Append("selection { background-color: ").Append(Color(i)).Append("; }");
		if (focused is Gdk.RGBA f)
			css.Append("selection:focus, selection:focus-within { background-color: ").Append(Color(f)).Append("; }");
		return css.ToString();
	}

	static string Color(Gdk.RGBA c) => string.Format(CultureInfo.InvariantCulture, "rgba({0}, {1}, {2}, {3})",
		(int)Math.Round(c.Red * 255), (int)Math.Round(c.Green * 255), (int)Math.Round(c.Blue * 255), Math.Round(c.Alpha, 3));
}
