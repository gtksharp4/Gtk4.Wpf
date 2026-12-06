using System;

namespace Microsoft.Windows.ApplicationModel.DynamicDependency;

public enum PackageDependencyLifetimeArtifactKind
{
	Process = 0,
	FilePath = 1,
	RegistryKey = 2,
}

[Flags]
public enum PackageDependencyProcessorArchitectures
{
	None = 0,
	Neutral = 1,
	X86 = 2,
	X64 = 4,
	Arm = 8,
	Arm64 = 16,
	X86OnArm64 = 32,
}
