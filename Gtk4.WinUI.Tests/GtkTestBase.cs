using System;
using Xunit;

/// <summary>Base of the real-window tests: skips when GTK is unavailable (a failure under XF_GTK_REQUIRE_NATIVE).</summary>
public abstract class GtkTestBase
{
	protected GtkTestBase()
	{
		var reason = GtkFixture.Instance.UnavailableReason;
		if (reason == null)
			return;
		Assert.False(
			!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("XF_GTK_REQUIRE_NATIVE")),
			reason + " (XF_GTK_REQUIRE_NATIVE is set, so this is a failure rather than a skip.)");
		Assert.Skip(reason);
	}

	protected void Run(Action body) => GtkFixture.Instance.Invoke(body);

	protected T Run<T>(Func<T> body) => GtkFixture.Instance.Invoke(body);

	/// <summary>Iterates the GLib loop until <paramref name="done"/> is true or the timeout passes.</summary>
	protected static bool Pump(Func<bool> done, int timeoutMs = 10000)
	{
		GtkFixture.Instance.AssertOnGtkThread();
		var end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
		while (DateTime.UtcNow < end)
		{
			if (done())
				return true;
			if (Gtk.Application.EventsPending())
				Gtk.Application.RunIteration(false);
			else
				System.Threading.Thread.Sleep(5);
		}
		return done();
	}
}
