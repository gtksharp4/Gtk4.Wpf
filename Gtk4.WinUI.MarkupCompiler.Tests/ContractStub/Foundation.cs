// Contract stub: the phase-1 public API of Gtk4.WinUI.Foundation, just enough to compile generated code.
using System;
using System.Collections.Generic;
using System.Threading;

namespace Windows.Foundation
{
	public struct Point { public Point(double x, double y) { X = x; Y = y; } public double X { get; set; } public double Y { get; set; } }
	public struct Size { public Size(double width, double height) { Width = width; Height = height; } public double Width { get; set; } public double Height { get; set; } }
	public struct Rect { public Rect(double x, double y, double width, double height) { X = x; Y = y; Width = width; Height = height; } public double X { get; set; } public double Y { get; set; } public double Width { get; set; } public double Height { get; set; } }
	public delegate void TypedEventHandler<TSender, TResult>(TSender sender, TResult args);
}

namespace Windows.Foundation.Collections
{
	public enum CollectionChange { Reset = 0, ItemInserted = 1, ItemRemoved = 2, ItemChanged = 3 }
	public interface IVectorChangedEventArgs { CollectionChange CollectionChange { get; } uint Index { get; } }
	public delegate void VectorChangedEventHandler<T>(IObservableVector<T> sender, IVectorChangedEventArgs @event);
	public interface IObservableVector<T> : IList<T> { event VectorChangedEventHandler<T> VectorChanged; }
}

namespace Windows.ApplicationModel
{
	public sealed class Package
	{
		public static Package Current => throw new InvalidOperationException("no package identity");
	}
}

namespace Windows.ApplicationModel.Activation
{
	public enum ActivationKind { Launch = 0 }
	public enum ApplicationExecutionState { NotRunning = 0, Running = 1, Suspended = 2, Terminated = 3, ClosedByUser = 4 }
	public interface IActivatedEventArgs { ActivationKind Kind { get; } ApplicationExecutionState PreviousExecutionState { get; } }
	public sealed class LaunchActivatedEventArgs : IActivatedEventArgs
	{
		public string Arguments { get; } = "";
		public string TileId { get; } = "";
		public bool PrelaunchActivated { get; }
		public ActivationKind Kind => ActivationKind.Launch;
		public ApplicationExecutionState PreviousExecutionState => ApplicationExecutionState.NotRunning;
	}
}

namespace Windows.UI
{
	public struct Color { public byte A { get; set; } public byte R { get; set; } public byte G { get; set; } public byte B { get; set; } }
}

namespace Windows.UI.Text
{
	public struct FontWeight { public ushort Weight; public FontWeight(ushort weight) { Weight = weight; } }
}

namespace Microsoft.UI.Dispatching
{
	public sealed class DispatcherQueue
	{
		DispatcherQueue() { }
		[ThreadStatic] static DispatcherQueue _current;
		public static DispatcherQueue GetForCurrentThread() => _current ??= new DispatcherQueue();
		public bool TryEnqueue(DispatcherQueueHandler callback) { callback(); return true; }
	}
	public delegate void DispatcherQueueHandler();
	public class DispatcherQueueSynchronizationContext : SynchronizationContext
	{
		public DispatcherQueueSynchronizationContext(DispatcherQueue dispatcherQueue) { }
	}
}

namespace Microsoft.UI.Xaml
{
	public delegate void PropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e);

	public sealed class DependencyPropertyChangedEventArgs
	{
		public DependencyProperty Property { get; }
		public object OldValue { get; }
		public object NewValue { get; }
	}

	public class PropertyMetadata
	{
		public PropertyMetadata(object defaultValue) { DefaultValue = defaultValue; }
		public object DefaultValue { get; }
	}

	public sealed class DependencyProperty
	{
		internal DependencyProperty(string name) { Name = name; }
		internal string Name { get; }
		public static DependencyProperty Register(string name, Type propertyType, Type ownerType, PropertyMetadata typeMetadata) => new DependencyProperty(name);
		public static DependencyProperty RegisterAttached(string name, Type propertyType, Type ownerType, PropertyMetadata defaultMetadata) => new DependencyProperty(name);
	}

	public class DependencyObject
	{
		readonly Dictionary<DependencyProperty, object> _values = new Dictionary<DependencyProperty, object>();
		protected DependencyObject() { }
		public object GetValue(DependencyProperty dp) => _values.TryGetValue(dp, out object v) ? v : null;
		public void SetValue(DependencyProperty dp, object value) => _values[dp] = value;
	}

	public struct Thickness
	{
		public Thickness(double uniformLength) : this(uniformLength, uniformLength, uniformLength, uniformLength) { }
		public Thickness(double left, double top, double right, double bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }
		public double Left { get; set; } public double Top { get; set; } public double Right { get; set; } public double Bottom { get; set; }
	}

	public struct CornerRadius
	{
		public CornerRadius(double uniformRadius) : this(uniformRadius, uniformRadius, uniformRadius, uniformRadius) { }
		public CornerRadius(double topLeft, double topRight, double bottomRight, double bottomLeft) { TopLeft = topLeft; TopRight = topRight; BottomRight = bottomRight; BottomLeft = bottomLeft; }
		public double TopLeft { get; set; } public double TopRight { get; set; } public double BottomRight { get; set; } public double BottomLeft { get; set; }
	}

	public enum GridUnitType { Auto = 0, Pixel = 1, Star = 2 }

	public struct GridLength
	{
		public GridLength(double pixels) : this(pixels, GridUnitType.Pixel) { }
		public GridLength(double value, GridUnitType type) { Value = value; GridUnitType = type; }
		public double Value { get; }
		public GridUnitType GridUnitType { get; }
		public static GridLength Auto => new GridLength(1, GridUnitType.Auto);
	}
}
