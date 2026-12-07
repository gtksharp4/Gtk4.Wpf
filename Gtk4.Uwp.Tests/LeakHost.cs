using System;

/// <summary>The GTK thread access of the shared <c>WindowLeakCheck</c> for this suite.</summary>
static class LeakHost
{
	public static bool Available => GtkFixture.Instance.UnavailableReason == null;

	public static T Invoke<T>(Func<T> func) => GtkFixture.Instance.Invoke(func);
}
