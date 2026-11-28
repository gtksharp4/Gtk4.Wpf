using System;
using System.Runtime.CompilerServices;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>A UI test of a sample that calls user32.dll: it runs on Windows only (and where GTK runs).</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class WindowsOnlyUiFactAttribute : FactAttribute
{
	public WindowsOnlyUiFactAttribute([CallerFilePath] string sourceFilePath = null,
		[CallerLineNumber] int sourceLineNumber = -1) : base(sourceFilePath, sourceLineNumber)
	{
		SkipUnless = nameof(WindowsUiEnvironment.CanRun);
		SkipType = typeof(WindowsUiEnvironment);
		Skip = OperatingSystem.IsWindows()
			? "No GTK 4 runtime or display is available (set XF_GTK_REQUIRE_NATIVE=1 to fail instead)."
			: "The sample calls user32.dll (Get/SetWindowPlacement), so it runs on Windows only.";
	}
}

public static class WindowsUiEnvironment
{
	public static bool CanRun => OperatingSystem.IsWindows() && WpfUiEnvironment.CanRun;
}
