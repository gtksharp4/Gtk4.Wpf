using System;
using Microsoft.UI.Xaml.Data;
using Windows.Foundation;

namespace Microsoft.UI.Xaml;

public sealed class DataContextChangedEventArgs
{
	internal DataContextChangedEventArgs(object? newValue)
	{
		NewValue = newValue!;
	}

	public object NewValue { get; }

	public bool Handled { get; set; }
}

public partial class FrameworkElement
{
	TypedEventHandler<FrameworkElement, DataContextChangedEventArgs>? _dataContextChanged;
	object? _lastDataContext;

	public event TypedEventHandler<FrameworkElement, DataContextChangedEventArgs> DataContextChanged
	{
		add
		{
			if (_dataContextChanged == null)
				_lastDataContext = ResolveDataContext(this);
			_dataContextChanged += value;
		}
		remove => _dataContextChanged -= value;
	}

	public BindingExpression GetBindingExpression(DependencyProperty dp)
	{
		if (dp == null) throw new ArgumentNullException(nameof(dp));
		return BindingOperations.Get(this, dp)!;
	}

	/// <summary>Raises DataContextChanged here and on every descendant whose effective DataContext changed.</summary>
	void RaiseDataContextChanged()
	{
		RaiseDataContextChangedCore();
	}

	void RaiseDataContextChangedCore()
	{
		object? now = ResolveDataContext(this);
		if (_dataContextChanged != null && !ReferenceEquals(_lastDataContext, now) && !Equals(_lastDataContext, now))
		{
			_lastDataContext = now;
			_dataContextChanged(this, new DataContextChangedEventArgs(now));
		}
		foreach (var child in LogicalChildren)
			if (child is FrameworkElement fe && !fe.HasLocalValue(DataContextProperty))
				fe.RaiseDataContextChangedCore();
	}
}
