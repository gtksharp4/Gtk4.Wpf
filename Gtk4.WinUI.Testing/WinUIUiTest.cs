using System;
using System.Runtime.CompilerServices;
using Gtk4.Wpf.Testing;
using Microsoft.UI.Xaml;
using Xunit;

namespace Gtk4.WinUI.Testing;

/// <summary>Serialises every WinUI UI test class: they share one GTK thread and process-wide state.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WinUIUiCollection
{
	public const string Name = "Gtk4.WinUI.Testing";
}

/// <summary>
/// Base class of a WinUI UI test class: starts the app before each test and, when the test fails, saves the
/// automation tree and a PNG of the window to <see cref="WinUIAppHost.EvidenceDirectory"/>.
/// </summary>
[Collection(WinUIUiCollection.Name)]
public abstract class WinUIUiTest : IDisposable
{
	protected WinUIUiTest(WinUIAppHost app) => App = app ?? throw new ArgumentNullException(nameof(app));

	/// <summary>The app under test.</summary>
	protected WinUIAppHost App { get; }

	public virtual void Dispose()
	{
		try
		{
			if (TestContext.Current.TestState?.Result == TestResult.Failed)
				foreach (string file in App.SaveEvidence(TestContext.Current.Test?.TestDisplayName ?? "failed-test"))
					TestContext.Current.SendDiagnosticMessage("UI evidence: " + file);
		}
		finally { App.Dispose(); }
	}
}

/// <summary>Starts <typeparamref name="TApp"/> in process for each test.</summary>
public abstract class WinUIUiTest<TApp> : WinUIUiTest where TApp : Application, new()
{
	protected WinUIUiTest() : base(WinUIAppHost.Start<TApp>())
	{
	}
}

/// <summary>Shows a new <typeparamref name="TWindow"/> in a fresh <see cref="Application"/> for each test.</summary>
public abstract class WinUIUiWindowTest<TWindow> : WinUIUiTest where TWindow : Window, new()
{
	protected WinUIUiWindowTest() : base(WinUIAppHost.Start(() => new TWindow()))
	{
	}
}

/// <summary>
/// A WinUI UI test. It is skipped when no GTK runtime or display is available, unless <c>XF_GTK_REQUIRE_NATIVE</c>
/// is set: CI sets it so a broken install fails instead of passing by absence.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class WinUIUiFactAttribute : FactAttribute
{
	public WinUIUiFactAttribute([CallerFilePath] string? sourceFilePath = null,
		[CallerLineNumber] int sourceLineNumber = -1) : base(sourceFilePath, sourceLineNumber)
	{
		SkipUnless = nameof(WpfUiEnvironment.CanRun);
		SkipType = typeof(WpfUiEnvironment);
		Skip = "No GTK 4 runtime or display is available (set XF_GTK_REQUIRE_NATIVE=1 to fail instead).";
	}
}
