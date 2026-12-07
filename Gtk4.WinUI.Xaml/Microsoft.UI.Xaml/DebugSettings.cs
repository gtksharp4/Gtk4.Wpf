using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml;

public enum LayoutCycleDebugBreakLevel
{
	None = 0,
	Low = 1,
	High = 2,
}

public enum LayoutCycleTracingLevel
{
	None = 0,
	Low = 1,
	High = 2,
}

/// <summary>Describes why a binding did not resolve (the path, the source and the target).</summary>
public sealed class BindingFailedEventArgs
{
	internal BindingFailedEventArgs(string message)
	{
		Message = message;
	}

	public string Message { get; }
}

/// <summary>Describes a resource reference that did not resolve.</summary>
public sealed class XamlResourceReferenceFailedEventArgs
{
	internal XamlResourceReferenceFailedEventArgs(string message)
	{
		Message = message;
	}

	public string Message { get; }
}

public delegate void BindingFailedEventHandler(object sender, BindingFailedEventArgs e);

/// <summary>
/// Diagnostics for the XAML engine. There is one instance per process (<see cref="Application.DebugSettings"/>). The
/// binding engine raises <see cref="BindingFailed"/> when a binding path names a member its source does not have, and
/// <c>XamlReader</c> raises <see cref="XamlResourceReferenceFailed"/> (before it throws) for a resource it cannot
/// find. The flags the GTK engine has nothing to show for (frame rate counter, text performance visualisation, layout
/// cycle tracing and break levels) are stored and read back only; <see cref="FailFastOnErrors"/> is stored and not
/// acted on (the engine reports a failure through its exceptions).
/// </summary>
public sealed class DebugSettings
{
	internal static DebugSettings Instance { get; } = new DebugSettings();

	DebugSettings()
	{
	}

	public bool EnableFrameRateCounter { get; set; }

	public bool FailFastOnErrors { get; set; }

	public bool IsBindingTracingEnabled { get; set; }

	public bool IsTextPerformanceVisualizationEnabled { get; set; }

	public bool IsXamlResourceReferenceTracingEnabled { get; set; }

	public LayoutCycleDebugBreakLevel LayoutCycleDebugBreakLevel { get; set; }

	public LayoutCycleTracingLevel LayoutCycleTracingLevel { get; set; }

	public event BindingFailedEventHandler? BindingFailed;

	public event TypedEventHandler<DebugSettings, XamlResourceReferenceFailedEventArgs>? XamlResourceReferenceFailed;

	internal bool HasBindingFailedHandlers => BindingFailed != null || IsBindingTracingEnabled;

	internal void RaiseBindingFailed(string message)
	{
		if (IsBindingTracingEnabled)
			global::System.Diagnostics.Debug.WriteLine(message);
		BindingFailed?.Invoke(this, new BindingFailedEventArgs(message));
	}

	internal void RaiseResourceReferenceFailed(string message)
	{
		if (IsXamlResourceReferenceTracingEnabled)
			global::System.Diagnostics.Debug.WriteLine(message);
#if !GTK4_UWP
		XamlResourceReferenceFailed?.Invoke(this, new XamlResourceReferenceFailedEventArgs(message));
#endif
	}
}
