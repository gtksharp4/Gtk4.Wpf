using System;

namespace System.Windows.Navigation;

/// <summary>One entry of a navigator's journal; created by the <see cref="NavigationService"/>.</summary>
public class JournalEntry : DependencyObject
{
	/// <summary>Identifies the attached <c>Name</c> property: the text the journal shows for the entry or page.</summary>
	public static readonly DependencyProperty NameProperty =
		DependencyProperty.RegisterAttached("Name", typeof(string), typeof(JournalEntry),
			new PropertyMetadata(string.Empty));

	/// <summary>Identifies the attached <c>KeepAlive</c> property: whether the journal keeps the page instance.</summary>
	public static readonly DependencyProperty KeepAliveProperty =
		DependencyProperty.RegisterAttached("KeepAlive", typeof(bool), typeof(JournalEntry),
			new PropertyMetadata(false));

	internal JournalEntry(object? content, Uri? source)
	{
		Content = content;
		Source = source;
	}

	/// <summary>Gets the journal name of <paramref name="dependencyObject"/>.</summary>
	public static string GetName(DependencyObject dependencyObject)
	{
		if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));
		return (string)dependencyObject.GetValue(NameProperty)!;
	}

	/// <summary>Sets the journal name of <paramref name="dependencyObject"/>.</summary>
	public static void SetName(DependencyObject dependencyObject, string name)
	{
		if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));
		dependencyObject.SetValue(NameProperty, name);
	}

	/// <summary>Gets whether the journal keeps <paramref name="dependencyObject"/> alive.</summary>
	public static bool GetKeepAlive(DependencyObject dependencyObject)
	{
		if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));
		return (bool)dependencyObject.GetValue(KeepAliveProperty)!;
	}

	/// <summary>Sets whether the journal keeps <paramref name="dependencyObject"/> alive.</summary>
	public static void SetKeepAlive(DependencyObject dependencyObject, bool keepAlive)
	{
		if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));
		dependencyObject.SetValue(KeepAliveProperty, keepAlive);
	}

	/// <summary>Gets or sets the name the journal shows for this entry.</summary>
	public string Name
	{
		get => GetName(this);
		set => SetName(this, value);
	}

	/// <summary>The URI the entry's content was navigated to, or null for content navigated to as an object.</summary>
	public Uri? Source { get; internal set; }

	/// <summary>The state restored when the entry is navigated to, or null.</summary>
	public CustomContentState? CustomContentState { get; internal set; }

	internal object? Content { get; set; }
}
