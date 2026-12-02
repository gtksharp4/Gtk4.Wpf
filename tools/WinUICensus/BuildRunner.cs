using System.Diagnostics;

namespace WinUICensus;

public static class BuildRunner
{
	/// <summary>Runs dotnet build with a binary log. Returns the exit code. No window is created.</summary>
	public static int Build(string projectPath, IEnumerable<string> extraArgs, string binlogPath, string textLogPath)
	{
		var info = new ProcessStartInfo("dotnet")
		{
			WorkingDirectory = Path.GetDirectoryName(projectPath)!,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
		};
		info.ArgumentList.Add("build");
		info.ArgumentList.Add(projectPath);
		foreach (var a in extraArgs)
		{
			info.ArgumentList.Add(a);
		}

		info.ArgumentList.Add("-bl:" + binlogPath);
		using var process = Process.Start(info) ?? throw new InvalidOperationException("dotnet did not start");
		var stdout = process.StandardOutput.ReadToEndAsync();
		var stderr = process.StandardError.ReadToEndAsync();
		process.WaitForExit();
		File.WriteAllText(textLogPath, stdout.Result + stderr.Result);
		return process.ExitCode;
	}
}
