using System;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;

namespace Windows.ApplicationModel.Core;

/// <summary>The view provider of an app that runs on a <c>CoreWindow</c> only (no XAML application).</summary>
public interface IFrameworkView
{
	void Initialize(CoreApplicationView applicationView);

	void SetWindow(global::Windows.UI.Core.CoreWindow window);

	void Load(string entryPoint);

	void Run();

	void Uninitialize();
}

public interface IFrameworkViewSource
{
	IFrameworkView CreateView();
}

/// <summary>
/// The application behind <see cref="CoreApplication.Run"/>: starts the layer's own loop, then drives the view
/// provider through Initialize, SetWindow, Load, Run (which normally ends in <c>ProcessEvents(ProcessUntilQuit)</c>)
/// and Uninitialize.
/// </summary>
sealed class FrameworkViewApplication : Application
{
	readonly IFrameworkViewSource _source;

	public FrameworkViewApplication(IFrameworkViewSource source)
	{
		_source = source;
	}

	internal override bool RaisesViewActivated => false;

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		var view = _source.CreateView() ?? throw new InvalidOperationException("CreateView returned null.");
		var main = CoreApplication.MainView;
		var window = main.CoreWindow;
		// Closing the window ends the ProcessEvents loop the provider is in, as the end of a view's thread does in UWP.
		window.Closed += (s, e) => main.Dispatcher.StopProcessEvents();
		view.Initialize(main);
		view.SetWindow(window);
		view.Load(string.Empty);
		main.RaiseActivated(args);
		try
		{
			view.Run();
		}
		finally
		{
			view.Uninitialize();
		}
		// A provider whose Run returns ends the app.
		Exit();
	}
}
