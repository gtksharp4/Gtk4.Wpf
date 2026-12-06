// The shapes of the Fluent default control templates follow the WinUI 3 generic.xaml (MIT, Copyright (c) Microsoft
// Corporation, https://github.com/microsoft/microsoft-ui-xaml). They are written in C# because there is no runtime
// XAML loader; part and state names are those of the Windows App SDK 2.7.0 templates.

using System;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Small helpers to write a Fluent template as a C# factory: theme brushes, template bindings, states.</summary>
static class FluentKit
{
	/// <summary>Sets <paramref name="property"/> to the theme brush <paramref name="key"/>, again on a theme change.</summary>
	public static T Theme<T>(this T element, DependencyProperty property, string key) where T : FrameworkElement
	{
		void Apply()
		{
			if (FluentResources.TryGet(key, element.ActualTheme, out var brush))
				element.SetValue(property, brush);
		}

		Apply();
		element.ActualThemeChanged += (s, e) => Apply();
		return element;
	}

	/// <summary>
	/// <paramref name="property"/> shows the owner's own value of <paramref name="ownerProperty"/> when it has one, else
	/// the theme brush <paramref name="key"/>; follows both changes.
	/// </summary>
	public static T ThemeUnlessSet<T>(
		this T element, DependencyProperty property, string key, Control owner, DependencyProperty ownerProperty)
		where T : FrameworkElement
	{
		void Apply()
		{
			object? value = owner.GetValue(ownerProperty);
			if (value == null)
				FluentResources.TryGet(key, element.ActualTheme, out value!);
			element.SetValue(property, value);
		}

		Apply();
		element.ActualThemeChanged += (s, e) => Apply();
		owner.OnPropertyChanged(element, ownerProperty, Apply);
		return element;
	}

	/// <summary>
	/// Runs <paramref name="action"/> when <paramref name="property"/> of the templated <paramref name="owner"/> changes,
	/// for as long as <paramref name="part"/> belongs to the owner's current template: the first change after the template
	/// was replaced unregisters the callback, so that a discarded template is not kept alive and updated.
	/// </summary>
	public static void OnPropertyChanged(
		this Control owner, FrameworkElement part, DependencyProperty property, Action action)
	{
		long token = 0;
		token = owner.RegisterPropertyChangedCallback(property, (o, p) =>
		{
			var root = owner.TemplateRoot;
			if (root != null)
			{
				var top = part;
				while (!ReferenceEquals(top, root) && top.ParentCore is FrameworkElement parent)
					top = parent;
				if (!ReferenceEquals(top, root))
				{
					owner.UnregisterPropertyChangedCallback(property, token);
					return;
				}
			}
			action();
		});
	}

	/// <summary>A OneWay <c>{TemplateBinding}</c> of <paramref name="source"/> on the templated parent.</summary>
	public static T Bind<T>(
		this T element, DependencyProperty property, string source, BindingMode mode = BindingMode.OneWay,
		UpdateSourceTrigger trigger = UpdateSourceTrigger.Default)
		where T : FrameworkElement
	{
		BindingOperations.SetBinding(element, property, new Binding
		{
			Path = new PropertyPath(source),
			Mode = mode,
			UpdateSourceTrigger = trigger,
			RelativeSource = new RelativeSource { Mode = RelativeSourceMode.TemplatedParent },
		});
		return element;
	}

	public static T Named<T>(this T element, string name) where T : FrameworkElement
	{
		element.Name = name;
		return element;
	}

	/// <summary>A state group with its name, set on the template root.</summary>
	public static VisualStateGroup Group(string name, params VisualState[] states)
	{
		var group = new VisualStateGroup();
		GtkTemplateRuntime.SetName(group, name);
		foreach (var state in states)
			group.States.Add(state);
		return group;
	}

	/// <summary>A state whose setters are <see cref="Brush"/> theme resources or plain values.</summary>
	public static VisualState State(string name, params Setter[] setters)
	{
		var state = new VisualState();
		GtkTemplateRuntime.SetName(state, name);
		foreach (var setter in setters)
			state.Setters.Add(setter);
		return state;
	}

	/// <summary>A setter of "Part.Property" to the theme resource <paramref name="key"/>.</summary>
	public static Setter ThemeSetter(string target, string key) =>
		new Setter { Target = new TargetPropertyPath { Path = new PropertyPath(target) }, Value = new ThemeRef(key) };

	public static Setter ValueSetter(string target, object value) =>
		new Setter { Target = new TargetPropertyPath { Path = new PropertyPath(target) }, Value = value };

	/// <summary>
	/// Adds the groups to the template root and re-applies the active states when the theme changes (a state's theme
	/// resources are resolved when it is activated).
	/// </summary>
	public static T Groups<T>(this T root, params VisualStateGroup[] groups) where T : FrameworkElement
	{
		var list = VisualStateManager.GetVisualStateGroups(root);
		foreach (var group in groups)
			list.Add(group);
		root.ActualThemeChanged += (s, e) =>
		{
			foreach (var group in VisualStateManager.GroupsOf(root) ?? new global::System.Collections.Generic.List<VisualStateGroup>())
				group.CurrentState?.Activate(root, startStoryboard: false);
		};
		return root;
	}

	public static Thickness T(double all) => new Thickness(all);

	public static CornerRadius Radius(double all) => new CornerRadius(all);
}
