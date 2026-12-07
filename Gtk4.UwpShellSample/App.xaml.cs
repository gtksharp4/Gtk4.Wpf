using System;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace ShellApp
{
	/// <summary>The shell application: a root frame hosting <see cref="ShellPage"/>; theme and session state restored on launch.</summary>
	sealed partial class App : Application
	{
		Frame _root;

		public App()
		{
			InitializeComponent();
			Suspending += OnSuspending;
		}

		protected override void OnLaunched(LaunchActivatedEventArgs e)
		{
			_root = Window.Current.Content as Frame;
			if (_root == null)
			{
				_root = new Frame();
				_root.NavigationFailed += OnNavigationFailed;
				Window.Current.Content = _root;
			}

			if (!e.PrelaunchActivated)
			{
				if (_root.Content == null)
				{
					// Only a terminated app restores its session; any other start begins on the home page.
					_root.Navigate(typeof(ShellPage), e.PreviousExecutionState == ApplicationExecutionState.Terminated);
				}
				ThemeService.Apply(_root);
				Window.Current.Activate();
			}
		}

		void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
		{
			throw new Exception("Failed to load page " + e.SourcePageType.FullName);
		}

		void OnSuspending(object sender, SuspendingEventArgs e)
		{
			var deferral = e.SuspendingOperation.GetDeferral();
			if (_root?.Content is ShellPage shell)
			{
				SessionState.Save(shell);
			}
			deferral.Complete();
		}
	}
}
