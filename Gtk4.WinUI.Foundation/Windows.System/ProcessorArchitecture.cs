using System.Runtime.InteropServices;

namespace Windows.System;

public enum ProcessorArchitecture
{
	X86 = 0,
	Arm = 5,
	X64 = 9,
	Neutral = 11,
	Arm64 = 12,
	X86OnArm64 = 14,
	Unknown = 65535,
}

static class ProcessorArchitectureInfo
{
	public static ProcessorArchitecture Current => RuntimeInformation.ProcessArchitecture switch
	{
		Architecture.X86 => ProcessorArchitecture.X86,
		Architecture.X64 => ProcessorArchitecture.X64,
		Architecture.Arm => ProcessorArchitecture.Arm,
		Architecture.Arm64 => ProcessorArchitecture.Arm64,
		_ => ProcessorArchitecture.Unknown,
	};
}
