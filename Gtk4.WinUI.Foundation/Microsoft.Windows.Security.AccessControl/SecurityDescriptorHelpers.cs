using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace Microsoft.Windows.Security.AccessControl;

/// <summary>A package family name (the name of its app container) and the access it is granted.</summary>
public struct AppContainerNameAndAccess
{
	public AppContainerNameAndAccess(string _appContainerName, uint _accessMask)
	{
		appContainerName = _appContainerName;
		accessMask = _accessMask;
	}

	public string appContainerName;

	public uint accessMask;
}

/// <summary>
/// Builds the security descriptor that lets packaged apps share a named object with a Win32 process. The app
/// container SIDs come from the Windows package family names, so both helpers work on Windows only and throw
/// <see cref="PlatformNotSupportedException"/> elsewhere. The descriptor is a DACL with one access-allowed ACE for
/// each container and, when a principal SID is given, one for the principal.
/// </summary>
public static class SecurityDescriptorHelpers
{
	public static string GetSddlForAppContainerNames(AppContainerNameAndAccess[] accessRequests, string principalStringSid,
		uint principalAccessMask)
	{
		if (accessRequests == null)
			throw new ArgumentNullException(nameof(accessRequests));
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			throw new PlatformNotSupportedException("App containers exist on Windows only.");
		var sddl = new StringBuilder("D:");
		foreach (var request in accessRequests)
			sddl.Append(Ace(request.accessMask, ContainerSid(request.appContainerName)));
		if (!string.IsNullOrEmpty(principalStringSid))
			sddl.Append(Ace(principalAccessMask, principalStringSid));
		return sddl.ToString();
	}

	public static byte[] GetSecurityDescriptorBytesFromAppContainerNames(AppContainerNameAndAccess[] accessRequests,
		string principalStringSid, uint principalAccessMask)
	{
		string sddl = GetSddlForAppContainerNames(accessRequests, principalStringSid, principalAccessMask);
		if (!ConvertStringSecurityDescriptorToSecurityDescriptorW(sddl, 1, out IntPtr descriptor, out uint size))
			throw new Win32Exception(Marshal.GetLastWin32Error());
		try
		{
			var bytes = new byte[size];
			Marshal.Copy(descriptor, bytes, 0, (int)size);
			return bytes;
		}
		finally
		{
			LocalFree(descriptor);
		}
	}

	static string Ace(uint mask, string sid) => "(A;;0x" + mask.ToString("x") + ";;;" + sid + ")";

	static string ContainerSid(string appContainerName)
	{
		if (string.IsNullOrEmpty(appContainerName))
			throw new ArgumentException("The app container name must not be empty.", nameof(appContainerName));
		int hr = DeriveAppContainerSidFromAppContainerName(appContainerName, out IntPtr sid);
		if (hr < 0)
			Marshal.ThrowExceptionForHR(hr);
		try
		{
			if (!ConvertSidToStringSidW(sid, out IntPtr text))
				throw new Win32Exception(Marshal.GetLastWin32Error());
			try
			{
				return Marshal.PtrToStringUni(text)!;
			}
			finally
			{
				LocalFree(text);
			}
		}
		finally
		{
			FreeSid(sid);
		}
	}

	[DllImport("userenv.dll", CharSet = CharSet.Unicode)]
	static extern int DeriveAppContainerSidFromAppContainerName(string appContainerName, out IntPtr sid);

	[DllImport("advapi32.dll")]
	static extern IntPtr FreeSid(IntPtr sid);

	[DllImport("advapi32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	static extern bool ConvertSidToStringSidW(IntPtr sid, out IntPtr text);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(string sddl, uint revision,
		out IntPtr descriptor, out uint size);

	[DllImport("kernel32.dll")]
	static extern IntPtr LocalFree(IntPtr memory);
}
