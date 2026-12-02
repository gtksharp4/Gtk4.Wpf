using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Gtk4.WinUI.Tests;

/// <summary>The hello-world app of the phase-1 gate, built in code (what its generated InitializeComponent does).</summary>
sealed class HelloPage : Page
{
	public HelloPage()
	{
		Greeting = new TextBlock { Name = "Greeting", Text = "Hello, WinUI on GTK!" };
		ClickButton = new Button { Name = "ClickButton", Content = "Click me" };
		ClickButton.Click += (s, e) => Greeting.Text = "Clicked";
		var panel = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			Spacing = 12,
		};
		panel.Children.Add(Greeting);
		panel.Children.Add(ClickButton);
		Content = panel;
	}

	public TextBlock Greeting { get; }

	public Button ClickButton { get; }

	public NavigationEventArgs? NavigatedTo { get; private set; }

	public NavigationEventArgs? NavigatedFrom { get; private set; }

	protected override void OnNavigatedTo(NavigationEventArgs e) => NavigatedTo = e;

	protected override void OnNavigatedFrom(NavigationEventArgs e) => NavigatedFrom = e;
}

sealed class HelloWindow : Window
{
	public HelloWindow()
	{
		NoActivate = true;
		Title = "HelloWinUI";
		var grid = new Grid();
		grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		AppTitleBar = new TitleBar { Name = "AppTitleBar", Title = "HelloWinUI" };
		grid.Children.Add(AppTitleBar);
		RootFrame = new Frame { Name = "RootFrame" };
		Grid.SetRow(RootFrame, 1);
		grid.Children.Add(RootFrame);
		Content = grid;
		ExtendsContentIntoTitleBar = true;
		SetTitleBar(AppTitleBar);
		RootFrame.Navigate(typeof(HelloPage));
	}

	public TitleBar AppTitleBar { get; }

	public Frame RootFrame { get; }

	public HelloPage Page => (HelloPage)RootFrame.Content;
}

sealed class HelloApplication : Application
{
	public Action<HelloApplication>? Launched { get; set; }

	public LaunchActivatedEventArgs? LaunchArgs { get; private set; }

	public HelloWindow? Window { get; private set; }

	public bool OnLaunchedCalled { get; private set; }

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		OnLaunchedCalled = true;
		LaunchArgs = args;
		if (Launched != null)
		{
			Launched(this);
			return;
		}
		Window = new HelloWindow();
		Window.Activate();
	}
}
