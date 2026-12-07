using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace Windows.UI.Xaml;

/// <summary>
/// Turns the signals that end a desktop session (SIGTERM, SIGHUP; on Windows what .NET maps to them) into
/// <c>Application.EndSession</c>, so the app is suspended with its deferrals instead of being cut off.
/// </summary>
static class SessionEndWatcher
{
	static int _signalled;

	public static IDisposable Start(Application app)
	{
		_signalled = 0;
		var ui = Dispatcher.CurrentDispatcher;
		var registrations = new List<PosixSignalRegistration>();
		foreach (var signal in new[] { PosixSignal.SIGTERM, PosixSignal.SIGHUP })
		{
			try
			{
				registrations.Add(PosixSignalRegistration.Create(signal, context =>
				{
					if (Interlocked.Exchange(ref _signalled, 1) != 0)
						return; // a repeated signal ends the process as usual
					context.Cancel = true;
					ui.BeginInvoke(new Action(app.EndSession));
				}));
			}
			catch (Exception ex) when (ex is PlatformNotSupportedException or ArgumentException)
			{
			}
		}
		return new Registrations(registrations);
	}

	sealed class Registrations : IDisposable
	{
		readonly List<PosixSignalRegistration> _items;

		public Registrations(List<PosixSignalRegistration> items)
		{
			_items = items;
		}

		public void Dispose()
		{
			foreach (var item in _items)
				item.Dispose();
			_items.Clear();
		}
	}
}
