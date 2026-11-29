using System.Reflection;

namespace System.Windows;

public partial class Application
{
	static readonly object ResourceAssemblyGate = new object();
	static Assembly? _resourceAssembly;

	/// <summary>
	/// The assembly that supplies the application's resources (<c>pack://application:,,,/</c>): the entry assembly
	/// unless a host without one sets it first.
	/// </summary>
	/// <exception cref="InvalidOperationException">
	/// The setter is called after the value was read or set, or the process has an entry assembly (as in WPF, the
	/// property is immutable once it has a value).
	/// </exception>
	public static Assembly ResourceAssembly
	{
		get
		{
			lock (ResourceAssemblyGate)
				return _resourceAssembly ??= Assembly.GetEntryAssembly()!;
		}
		set
		{
			lock (ResourceAssemblyGate)
			{
				if (ReferenceEquals(_resourceAssembly, value)) return;
				if (_resourceAssembly != null || Assembly.GetEntryAssembly() != null)
					throw new InvalidOperationException(
						"The ResourceAssembly property of Application cannot be changed once it has a value.");
				_resourceAssembly = value;
			}
		}
	}

	// The set or entry assembly without caching the entry one, for lookups that run before a value is fixed.
	internal static Assembly? ResourceAssemblyIfKnown
	{
		get
		{
			lock (ResourceAssemblyGate)
				return _resourceAssembly ?? Assembly.GetEntryAssembly();
		}
	}
}
