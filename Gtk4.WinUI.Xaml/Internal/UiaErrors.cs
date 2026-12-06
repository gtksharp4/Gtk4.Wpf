using System;
using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// Carries the two UI Automation exceptions across the pattern bridge: a client that calls a pattern of a
/// disabled or gone element gets the exception type of its own API, with the other one as inner exception.
/// </summary>
static class UiaErrors
{
	/// <summary>Runs an engine provider call for a WinUI caller.</summary>
	internal static void ForWinUI(Action call) => ForWinUI<object?>(() => { call(); return null; });

	internal static T ForWinUI<T>(Func<T> call)
	{
		try
		{
			return call();
		}
		catch (WpfAutomation.ElementNotEnabledException e)
		{
			throw new ElementNotEnabledException(e.Message, e);
		}
		catch (WpfAutomation.ElementNotAvailableException e)
		{
			throw new ElementNotAvailableException(e.Message, e);
		}
	}

	/// <summary>Runs a WinUI provider call for the engine.</summary>
	internal static void ForEngine(Action call) => ForEngine<object?>(() => { call(); return null; });

	internal static T ForEngine<T>(Func<T> call)
	{
		try
		{
			return call();
		}
		catch (ElementNotEnabledException e)
		{
			throw new WpfAutomation.ElementNotEnabledException(e.Message, e);
		}
		catch (ElementNotAvailableException e)
		{
			throw new WpfAutomation.ElementNotAvailableException(e.Message, e);
		}
	}
}
