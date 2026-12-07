using Windows.Storage;
using Windows.UI.Xaml;

namespace ShellApp
{
	/// <summary>The app theme choice (Light, Dark or Default), persisted in the local settings.</summary>
	static class ThemeService
	{
		public const string SettingKey = "AppTheme";

		public static ElementTheme Current
		{
			get
			{
				var stored = ApplicationData.Current.LocalSettings.Values[SettingKey] as string;
				return System.Enum.TryParse(stored, out ElementTheme theme) ? theme : ElementTheme.Default;
			}
		}

		public static void Set(ElementTheme theme)
		{
			ApplicationData.Current.LocalSettings.Values[SettingKey] = theme.ToString();
			Apply(Window.Current?.Content as FrameworkElement);
		}

		public static void Apply(FrameworkElement root)
		{
			if (root != null)
			{
				root.RequestedTheme = Current;
			}
		}
	}
}
