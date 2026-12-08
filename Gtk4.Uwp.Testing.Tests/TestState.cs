using System;
using System.IO;
using System.Runtime.CompilerServices;
using Windows.UI.Xaml;

namespace Gtk4.Uwp.Testing.Tests;

/// <summary>Keeps the execution state marker the layer writes when a hosted app ends out of the user's profile.</summary>
static class TestState
{
	[ModuleInitializer]
	internal static void Init() => ExecutionStateStore.PathOverride =
		Path.Combine(Path.GetTempPath(), "gtk4-uwp-testing-tests-" + Environment.ProcessId, "state.txt");
}
