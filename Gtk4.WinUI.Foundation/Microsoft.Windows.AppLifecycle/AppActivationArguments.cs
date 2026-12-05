using System;

namespace Microsoft.Windows.AppLifecycle;

/// <summary>
/// The activation of the app: <see cref="Kind"/> says what started it and <see cref="Data"/> carries the matching
/// <c>Windows.ApplicationModel.Activation</c> arguments (launch arguments for <c>Launch</c>, the URI for
/// <c>Protocol</c>, the files for <c>File</c>).
/// </summary>
public sealed class AppActivationArguments
{
	internal AppActivationArguments(ExtendedActivationKind kind, object data)
	{
		Kind = kind;
		Data = data;
	}

	public ExtendedActivationKind Kind { get; }

	public object Data { get; }
}
