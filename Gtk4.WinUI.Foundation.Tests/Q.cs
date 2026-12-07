namespace Gtk4.WinUI.Foundation.Tests;

static class Q
{
	/// <summary>Writes JSON with ' for a quote and ` for a backslash, so test texts stay readable.</summary>
	public static string J(string text) => text.Replace((char)39, (char)34).Replace((char)96, (char)92);
}
