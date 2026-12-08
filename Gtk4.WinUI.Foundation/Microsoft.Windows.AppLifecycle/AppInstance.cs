using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.Core;
using Windows.Foundation;

namespace Microsoft.Windows.AppLifecycle;

/// <summary>
/// One running instance of the app. <see cref="FindOrRegisterForKey"/> makes the first process to register a key
/// the owner of it through a per-user lock file (released by the operating system when the process ends); later
/// processes get an instance with <see cref="IsCurrent"/> false and can forward their activation to the owner with
/// <see cref="RedirectActivationToAsync"/>, which travels over a per-user named pipe and raises
/// <see cref="Activated"/> in the owner. Launch and protocol activations can be redirected; the other kinds
/// throw <see cref="NotSupportedException"/>. <see cref="Restart"/> starts the program again and ends the
/// process (see <c>AppRestart</c>); it returns, with <see cref="AppRestartFailureReason.Other"/>, only when the program
/// could not be started.
/// </summary>
public sealed class AppInstance
{
	static readonly object _gate = new object();
	static AppInstance? _current;

	readonly object _state = new object();
	FileStream? _lock;
	string _pidFile = string.Empty;
	CancellationTokenSource? _server;
	// Redirected activations are raised one after the other, in the order they arrived, off the pipe thread.
	Task _raising = Task.CompletedTask;
	string _key;
	uint _processId;

	internal AppInstance(string key, uint processId, bool isCurrent)
	{
		_key = key;
		_processId = processId;
		IsCurrent = isCurrent;
	}

	public event EventHandler<AppActivationArguments>? Activated;

	public bool IsCurrent { get; }

	public string Key
	{
		get { lock (_state) return _key; }
	}

	public uint ProcessId => _processId;

	public static AppInstance GetCurrent()
	{
		lock (_gate)
		{
			return _current ??= new AppInstance(Guid.NewGuid().ToString("D"), (uint)global::System.Diagnostics.Process.GetCurrentProcess().Id, true);
		}
	}

	/// <summary>The instances this process knows of: the current one.</summary>
	public static IList<AppInstance> GetInstances() => new List<AppInstance> { GetCurrent() };

	public static AppInstance FindOrRegisterForKey(string key)
	{
		if (string.IsNullOrEmpty(key))
			throw new ArgumentException("The key must not be empty.", nameof(key));
		var current = GetCurrent();
		lock (current._state)
		{
			if (current._lock != null && current._key == key)
				return current;
			current.ReleaseLocked();
			var directory = RegistryDirectory();
			Directory.CreateDirectory(directory);
			string name = Hash(key);
			string lockFile = Path.Combine(directory, name + ".lock");
			string pidFile = Path.Combine(directory, name + ".pid");
			try
			{
				current._lock = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
			}
			catch (IOException)
			{
				return new AppInstance(key, ReadPid(pidFile), false);
			}
			File.WriteAllText(pidFile, current._processId.ToString());
			current._pidFile = pidFile;
			current._key = key;
			current.StartServerLocked(PipeName(key));
			return current;
		}
	}

	/// <summary>
	/// Starts this program again with <paramref name="arguments"/> as its command line and ends this process; returns
	/// <see cref="AppRestartFailureReason.Other"/> when the program could not be started.
	/// </summary>
	public static AppRestartFailureReason Restart(string arguments) => AppRestart.Restart(arguments);

	/// <summary>Whether this process owns an instance key at the moment.</summary>
	internal bool IsKeyHeld
	{
		get { lock (_state) return _lock != null; }
	}

	/// <summary>Gives up the key this process registered, so another process can register it.</summary>
	public void UnregisterKey()
	{
		if (!IsCurrent)
			throw new InvalidOperationException("Only the current instance can unregister its key.");
		lock (_state)
		{
			ReleaseLocked();
		}
	}

	/// <summary>
	/// The activation of this process. A process started through a registration of
	/// <see cref="ActivationRegistrationManager"/> sees its kind (<c>Protocol</c>, <c>File</c> or <c>StartupTask</c>) from
	/// the marker in its command line; any other start is a <c>Launch</c> carrying the command line without the
	/// program name.
	/// </summary>
	public AppActivationArguments GetActivatedEventArgs() =>
		ActivationMarkers.Parse(Environment.GetCommandLineArgs().Skip(1).ToList(), Quote);

	public IAsyncAction RedirectActivationToAsync(AppActivationArguments args)
	{
		if (args == null)
			throw new ArgumentNullException(nameof(args));
		var message = Encode(args);
		if (IsCurrent)
			return Async.Run(() => Raise(args));
		string key = Key;
		return Async.Run(() => Send(PipeName(key), message));
	}

	void Raise(AppActivationArguments args) => Activated?.Invoke(this, args);

	void StartServerLocked(string pipe)
	{
		var source = new CancellationTokenSource();
		_server = source;
		Task.Run(() => Serve(pipe, source.Token));
	}

	void ReleaseLocked()
	{
		_server?.Cancel();
		_server = null;
		if (_lock != null)
		{
			// The pid file goes before the lock, so a process that takes the lock next never has its file deleted.
			try
			{
				File.Delete(_pidFile);
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				// A reader has it open; the next owner overwrites it.
			}
			_lock.Dispose();
			_lock = null;
		}
	}

	async Task Serve(string pipe, CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			try
			{
				using var server = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
					PipeOptions.Asynchronous);
				await server.WaitForConnectionAsync(token).ConfigureAwait(false);
				AppActivationArguments? args;
				using (var reader = new BinaryReader(server, Encoding.UTF8, true))
					args = Decode(reader);
				server.WriteByte(1);
				server.Flush();
				if (args != null)
					_raising = _raising.ContinueWith(_ => Raise(args), TaskScheduler.Default);
			}
			catch (OperationCanceledException)
			{
				return;
			}
			catch (IOException)
			{
				// A client that left early: wait for the next one.
			}
		}
	}

	static void Send(string pipe, byte[] message)
	{
		using var client = new NamedPipeClientStream(".", pipe, PipeDirection.InOut, PipeOptions.None);
		client.Connect(5000);
		client.Write(message, 0, message.Length);
		client.Flush();
		client.ReadByte();
	}

	static byte[] Encode(AppActivationArguments args)
	{
		string text = args.Data switch
		{
			ILaunchActivatedEventArgs launch when args.Kind == ExtendedActivationKind.Launch => launch.Arguments,
			IProtocolActivatedEventArgs protocol when args.Kind == ExtendedActivationKind.Protocol =>
				protocol.Uri.OriginalString,
			_ => throw new NotSupportedException("Only launch and protocol activations can be redirected."),
		};
		using var stream = new MemoryStream();
		using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
		{
			writer.Write((int)args.Kind);
			writer.Write(text ?? string.Empty);
		}
		return stream.ToArray();
	}

	static AppActivationArguments? Decode(BinaryReader reader)
	{
		var kind = (ExtendedActivationKind)reader.ReadInt32();
		string text = reader.ReadString();
		switch (kind)
		{
			case ExtendedActivationKind.Launch:
				return new AppActivationArguments(kind, new LaunchActivatedEventArgs(text));
			case ExtendedActivationKind.Protocol when Uri.TryCreate(text, UriKind.Absolute, out var uri):
				return new AppActivationArguments(kind, new ProtocolActivatedEventArgs(uri));
			default:
				return null;
		}
	}

	static string Quote(string argument) =>
		argument.Length > 0 && argument.IndexOfAny(new[] { ' ', '\t', '"' }) < 0
			? argument
			: "\"" + argument.Replace("\"", "\\\"") + "\"";

	static string Hash(string key)
	{
		using var sha = SHA256.Create();
		var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Environment.UserName + "\n" + key));
		return string.Concat(bytes.Take(12).Select(b => b.ToString("x2")));
	}

	internal static string RegistryDirectory() => Path.Combine(Path.GetTempPath(), "Gtk4.WinUI.AppInstance");

	internal static string FileStem(string key) => Hash(key);

	// On Unix a pipe is a domain socket whose path is capped at 104 bytes (macOS) or 108 (Linux); the default
	// $TMPDIR/CoreFxPipe_ prefix overflows it under macOS's long temp folder, so pass a short absolute path, which .NET
	// uses as the socket path as is. The hash includes the user name, so the /tmp fallback stays per user.
	static string PipeName(string key)
	{
		var name = "Gtk4.WinUI.AppInstance." + Hash(key);
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			return name;
		var path = Path.Combine(Path.GetTempPath(), name);
		return Encoding.UTF8.GetByteCount(path) <= MaxSocketPath ? path : Path.Combine("/tmp", name);
	}

	const int MaxSocketPath = 103;

	// The owner writes its pid after taking the lock, so wait briefly while the file is missing or names a dead process.
	static uint ReadPid(string pidFile)
	{
		uint pid = 0;
		for (var attempt = 0; attempt < 20; attempt++)
		{
			pid = ReadPidOnce(pidFile);
			if (pid != 0 && IsRunning(pid))
				return pid;
			Thread.Sleep(25);
		}
		return pid;
	}

	static uint ReadPidOnce(string pidFile)
	{
		try
		{
			return uint.TryParse(File.ReadAllText(pidFile).Trim(), out var pid) ? pid : 0;
		}
		catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
		{
			return 0;
		}
	}

	static bool IsRunning(uint pid)
	{
		try
		{
			using var process = global::System.Diagnostics.Process.GetProcessById((int)pid);
			return !process.HasExited;
		}
		catch (Exception e) when (e is ArgumentException || e is InvalidOperationException
			|| e is global::System.ComponentModel.Win32Exception)
		{
			return false;
		}
	}
}
