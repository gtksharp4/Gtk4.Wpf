namespace Gtk4.MarkupCompiler.WinUI
{
	/// <summary>
	/// The change-tracking engine emitted into every page that uses <c>{x:Bind}</c>, as a nested class so it can reach
	/// the page's private members. It only uses the public <c>Microsoft.UI.Xaml</c> API.
	/// </summary>
	static class XBindEngine
	{
		internal const string Source = @"
sealed class __GFBindings
{
	internal sealed class Step
	{
		internal global::System.Func<object> Owner;
		internal string Name;
	}

	internal sealed class Entry
	{
		internal int Mode;
		internal bool Explicit;
		internal global::System.Func<object> Get;
		internal Step[] Steps;
		internal global::System.Action<object, bool> Write;
		internal global::System.Action Reset;
		internal global::System.Action Back;
		internal global::System.Func<object> Fallback;
		internal global::System.Func<object> TargetNull;
		internal global::System.Func<object, global::System.Type, object> Convert;
		internal global::System.Func<object, global::System.Type, object> ConvertBack;
		internal global::Microsoft.UI.Xaml.DependencyObject Target;
		internal global::Microsoft.UI.Xaml.DependencyProperty Property;
		internal __GFBindings Owner;
		readonly global::System.Collections.Generic.List<global::System.Action> _undo =
			new global::System.Collections.Generic.List<global::System.Action>();
		bool _applying;

		internal void Apply()
		{
			if (_applying) return;
			Untrack();
			object value = null;
			bool ok;
			try { value = Get(); ok = true; }
			catch (global::System.NullReferenceException ex) when (IsPathNull(ex)) { ok = false; }
			if (Mode != 0 && Owner.Tracking) Track();
			_applying = true;
			try
			{
				if (ok) Write(value, true);
				else if (Fallback != null) Write(Fallback(), false);
				else if (Reset != null) Reset();
			}
			catch (global::System.Exception ex) when (IsConversion(ex))
			{
				if (Fallback != null)
				{
					try { Write(Fallback(), false); }
					catch (global::System.Exception inner) when (IsConversion(inner)) { }
				}
			}
			finally { _applying = false; }
		}

		// A null step in a binding path throws from the generated lambda itself; a null reference thrown inside user
		// code (a getter, a bound function, a handler owner) is a real bug and must not be swallowed.
		internal static bool IsPathNull(global::System.NullReferenceException ex)
		{
			global::System.Reflection.MethodBase top = ex.TargetSite;
			if (top == null) return true;
			if (top.Name.IndexOf(""b__"", global::System.StringComparison.Ordinal) < 0
				&& top.Name.IndexOf(""g__"", global::System.StringComparison.Ordinal) < 0) return false;
			for (global::System.Type t = top.DeclaringType; t != null; t = t.DeclaringType)
				if (t == typeof(__GFBindings).DeclaringType) return true;
			return false;
		}

		internal static bool IsConversion(global::System.Exception ex)
		{
			return ex is global::System.InvalidCastException || ex is global::System.FormatException
				|| ex is global::System.OverflowException || ex is global::System.ArgumentException
				|| ex is global::Microsoft.UI.Xaml.Markup.XamlParseException;
		}

		internal void Assign<T>(global::System.Func<T> probe, global::System.Action<T> set, object value, bool fromSource)
		{
			if (fromSource)
			{
				if (Convert != null) value = Convert(value, typeof(T));
				if (value == null && TargetNull != null) value = TargetNull();
			}
			set(To<T>(value));
		}

		internal void AssignBack<T>(global::System.Func<T> probe, global::System.Action<T> set)
		{
			object value = Target.GetValue(Property);
			if (TargetNull != null && object.Equals(value, TargetNull())) value = null;
			try
			{
				if (ConvertBack != null) value = ConvertBack(value, typeof(T));
				set(To<T>(value));
			}
			catch (global::System.Exception ex) when (IsConversion(ex) || (ex is global::System.NullReferenceException && IsPathNull((global::System.NullReferenceException)ex))) { }
		}

		internal void CallBack(object owner, global::System.Type type, string method)
		{
			object value = Target.GetValue(Property);
			if (TargetNull != null && object.Equals(value, TargetNull())) value = null;
			if (ConvertBack != null) value = ConvertBack(value, typeof(object));
			global::System.Reflection.BindingFlags flags = global::System.Reflection.BindingFlags.Public
				| global::System.Reflection.BindingFlags.NonPublic | global::System.Reflection.BindingFlags.Instance
				| global::System.Reflection.BindingFlags.Static;
			foreach (global::System.Reflection.MethodInfo m in (owner != null ? owner.GetType() : type).GetMethods(flags))
			{
				global::System.Reflection.ParameterInfo[] ps = m.GetParameters();
				if (m.Name != method || ps.Length != 1) continue;
				m.Invoke(m.IsStatic ? null : owner, new object[] { global::Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(ps[0].ParameterType, value) });
				return;
			}
		}

		void Track()
		{
			if (Steps != null)
			{
				foreach (Step step in Steps)
				{
					object owner;
					try { owner = step.Owner(); }
					catch (global::System.NullReferenceException ex) when (IsPathNull(ex)) { owner = null; }
					if (owner == null) break;
					Watch(owner, step.Name);
				}
			}
			if (Mode == 2 && !Explicit && Target != null && Property != null)
			{
				long token = Target.RegisterPropertyChangedCallback(Property, (o, p) => { if (!_applying && Back != null) Back(); });
				_undo.Add(() => Target.UnregisterPropertyChangedCallback(Property, token));
			}
		}

		void Watch(object owner, string name)
		{
			global::System.ComponentModel.INotifyPropertyChanged notify = owner as global::System.ComponentModel.INotifyPropertyChanged;
			if (notify != null)
			{
				global::System.ComponentModel.PropertyChangedEventHandler handler = (s, e) =>
				{
					if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == name) Apply();
				};
				notify.PropertyChanged += handler;
				_undo.Add(() => notify.PropertyChanged -= handler);
				return;
			}
			global::Microsoft.UI.Xaml.DependencyObject dobj = owner as global::Microsoft.UI.Xaml.DependencyObject;
			if (dobj == null) return;
			global::System.Reflection.PropertyInfo info = dobj.GetType().GetProperty(name + ""Property"",
				global::System.Reflection.BindingFlags.Public | global::System.Reflection.BindingFlags.Static
				| global::System.Reflection.BindingFlags.FlattenHierarchy);
			global::Microsoft.UI.Xaml.DependencyProperty dp = info != null
				? info.GetValue(null) as global::Microsoft.UI.Xaml.DependencyProperty : null;
			if (dp == null) return;
			long registered = dobj.RegisterPropertyChangedCallback(dp, (o, p) => Apply());
			_undo.Add(() => dobj.UnregisterPropertyChangedCallback(dp, registered));
		}

		internal void Untrack()
		{
			foreach (global::System.Action undo in _undo) undo();
			_undo.Clear();
		}
	}

	readonly global::System.Collections.Generic.List<Entry> _entries = new global::System.Collections.Generic.List<Entry>();

	internal bool Tracking;

	/// <summary>The entries built with one deferred (x:Load) element, released when it is unloaded.</summary>
	internal sealed class Scope
	{
		internal readonly global::System.Collections.Generic.List<Entry> Entries = new global::System.Collections.Generic.List<Entry>();
		internal readonly global::System.Collections.Generic.List<Scope> Children = new global::System.Collections.Generic.List<Scope>();
	}

	sealed class ScopeEnter : global::System.IDisposable
	{
		readonly __GFBindings _owner;
		readonly Scope _previous;

		internal ScopeEnter(__GFBindings owner, Scope scope)
		{
			_owner = owner;
			_previous = owner._current;
			owner._current = scope;
		}

		public void Dispose() { _owner._current = _previous; }
	}

	Scope _current;

	internal Scope NewScope()
	{
		Scope scope = new Scope();
		if (_current != null) _current.Children.Add(scope);
		return scope;
	}

	internal global::System.IDisposable Enter(Scope scope) { return new ScopeEnter(this, scope); }

	// Applies only the entries built with a realized element, not the whole page.
	internal void Realize(Scope scope)
	{
		foreach (Entry entry in scope.Entries.ToArray()) entry.Apply();
	}

	// Drops the entries of an unloaded element (and of the deferred elements realized inside it).
	internal void Release(Scope scope)
	{
		foreach (Entry entry in scope.Entries)
		{
			entry.Untrack();
			_entries.Remove(entry);
		}
		scope.Entries.Clear();
		foreach (Scope child in scope.Children) Release(child);
		scope.Children.Clear();
	}

	internal void Add(Entry entry)
	{
		entry.Owner = this;
		if (_current != null) _current.Entries.Add(entry);
		_entries.Add(entry);
		if (Tracking) entry.Apply();
	}

	public void Initialize()
	{
		Tracking = true;
		Update();
	}

	public void Update()
	{
		foreach (Entry entry in _entries.ToArray()) entry.Apply();
	}

	public void StopTracking()
	{
		Tracking = false;
		foreach (Entry entry in _entries) entry.Untrack();
	}

	internal static T To<T>(object value)
	{
		if (value == null) return typeof(T) == typeof(string) ? (T)(object)string.Empty : default(T);
		if (value is T) return (T)value;
		if (typeof(T) == typeof(string))
			return (T)(object)global::System.Convert.ToString(value, global::System.Globalization.CultureInfo.CurrentCulture);
		return (T)global::Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(typeof(T), value);
	}
}
";
	}
}
