using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace System.Windows.Controls.Web.Engines;

/// <summary>A <c>CGRect</c> (four <c>CGFloat</c>, which is <c>double</c> on 64-bit macOS), passed by value.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CGRect
{
	public double X;
	public double Y;
	public double Width;
	public double Height;
}

/// <summary>A <c>CGPoint</c> (two <c>CGFloat</c>), passed and returned in registers on arm64 and x64.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CGPoint
{
	public double X;
	public double Y;
}

// IMPs of the methods added to the Objective-C handler class: (self, _cmd, arguments...).
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void ImpV1(IntPtr self, IntPtr cmd, IntPtr a);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void ImpV2(IntPtr self, IntPtr cmd, IntPtr a, IntPtr b);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void ImpV3(IntPtr self, IntPtr cmd, IntPtr a, IntPtr b, IntPtr c);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void ImpV4(IntPtr self, IntPtr cmd, IntPtr a, IntPtr b, IntPtr c, IntPtr d);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate IntPtr ImpR4(IntPtr self, IntPtr cmd, IntPtr a, IntPtr b, IntPtr c, IntPtr d);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate byte ImpBool(IntPtr self, IntPtr cmd);

// Block invoke functions: the first argument is the block itself.
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void BlockInvoke0(IntPtr block);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void BlockInvokeLong(IntPtr block, long value);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void BlockInvokeByte(IntPtr block, byte value);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void BlockInvoke2(IntPtr block, IntPtr a, IntPtr b);

/// <summary>
/// The slice of the Objective-C runtime the WKWebView engine needs. Signatures follow the runtime headers
/// (<c>objc/runtime.h</c>, <c>objc/message.h</c>); <c>objc_msgSend</c> is declared once per argument shape, which is the
/// supported way to call it (it is not variadic). Only used on macOS.
/// </summary>
static class ObjC
{
	const string LibObjc = "/usr/lib/libobjc.dylib";
	const string LibSystem = "/usr/lib/libSystem.dylib";

	// BLOCK_IS_GLOBAL (Block_private.h): the runtime never copies or frees such a block.
	const int BlockIsGlobal = 1 << 28;
	const int BlockSize = 40;
	const int StateOffset = 32;
	const int InvokeOffset = 16;

	static readonly ConcurrentDictionary<string, IntPtr> s_selectors = new();
	static readonly ConcurrentQueue<(IntPtr Block, long Tick)> s_spent = new();
	static IntPtr s_globalBlockIsa;
	static IntPtr s_descriptor;

	[DllImport(LibObjc)]
	static extern IntPtr objc_getClass(string name);

	[DllImport(LibObjc)]
	static extern IntPtr objc_getProtocol(string name);

	[DllImport(LibObjc)]
	static extern IntPtr sel_registerName(string name);

	[DllImport(LibObjc)]
	static extern IntPtr objc_allocateClassPair(IntPtr superclass, string name, UIntPtr extraBytes);

	[DllImport(LibObjc)]
	static extern void objc_registerClassPair(IntPtr cls);

	[DllImport(LibObjc)]
	[return: MarshalAs(UnmanagedType.U1)]
	static extern bool class_addMethod(IntPtr cls, IntPtr name, IntPtr imp, string types);

	[DllImport(LibObjc)]
	[return: MarshalAs(UnmanagedType.U1)]
	static extern bool class_addProtocol(IntPtr cls, IntPtr protocol);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr Send(IntPtr receiver, IntPtr selector);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr a);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr a, IntPtr b);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr a, IntPtr b, IntPtr c);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr SendRect(IntPtr receiver, IntPtr selector, CGRect rect, IntPtr a);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern void SendRectVoid(IntPtr receiver, IntPtr selector, CGRect rect);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern void SendRectVoid(IntPtr receiver, IntPtr selector, CGRect rect, byte flag);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr SendWindowInit(IntPtr receiver, IntPtr selector, CGRect rect, ulong style, ulong backing,
		byte defer);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern CGPoint SendPoint(IntPtr receiver, IntPtr selector, CGPoint point, IntPtr view);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern CGPoint SendPoint(IntPtr receiver, IntPtr selector, CGPoint point);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern double SendDouble(IntPtr receiver, IntPtr selector);

	[DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
	static extern UIntPtr CFGetTypeID(IntPtr cf);

	[DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
	static extern UIntPtr CFBooleanGetTypeID();

	/// <summary>True for the <c>NSNumber</c> that is a CFBoolean (a JavaScript boolean).</summary>
	internal static bool IsBoolean(IntPtr number) => CFGetTypeID(number) == CFBooleanGetTypeID();

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr SendScript(IntPtr receiver, IntPtr selector, IntPtr source, long injectionTime, byte mainOnly);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern void SendObserver(IntPtr receiver, IntPtr selector, IntPtr observer, IntPtr keyPath, ulong options, IntPtr context);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr SendColor(IntPtr receiver, IntPtr selector, double r, double g, double b, double a);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern IntPtr SendChars(IntPtr receiver, IntPtr selector, IntPtr chars, ulong length);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern long SendLong(IntPtr receiver, IntPtr selector);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern byte SendBool(IntPtr receiver, IntPtr selector);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern byte SendBool(IntPtr receiver, IntPtr selector, IntPtr a);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern void SendVoidBool(IntPtr receiver, IntPtr selector, byte value);

	[DllImport(LibObjc, EntryPoint = "objc_msgSend")]
	internal static extern void SendVoidLong(IntPtr receiver, IntPtr selector, long value);

	[DllImport(LibSystem)]
	static extern IntPtr dlopen(string path, int mode);

	[DllImport(LibSystem)]
	static extern IntPtr dlsym(IntPtr handle, string symbol);

	internal static IntPtr Class(string name) => objc_getClass(name);

	internal static IntPtr Sel(string name) => s_selectors.GetOrAdd(name, sel_registerName);

	internal static IntPtr Msg(IntPtr receiver, string selector) => Send(receiver, Sel(selector));

	internal static IntPtr Msg(IntPtr receiver, string selector, IntPtr a) => Send(receiver, Sel(selector), a);

	internal static IntPtr Msg(IntPtr receiver, string selector, IntPtr a, IntPtr b) =>
		Send(receiver, Sel(selector), a, b);

	internal static bool Flag(IntPtr receiver, string selector) => SendBool(receiver, Sel(selector)) != 0;

	internal static bool RespondsTo(IntPtr receiver, string selector) =>
		SendBool(receiver, Sel("respondsToSelector:"), Sel(selector)) != 0;

	internal static bool IsKindOf(IntPtr receiver, string className) =>
		receiver != IntPtr.Zero && SendBool(receiver, Sel("isKindOfClass:"), Class(className)) != 0;

	/// <summary><c>[[cls alloc] init]</c>: an owned (+1) instance.</summary>
	internal static IntPtr New(IntPtr cls) => Msg(Msg(cls, "alloc"), "init");

	internal static void Release(IntPtr obj)
	{
		if (obj != IntPtr.Zero)
			Msg(obj, "release");
	}

	/// <summary>An autoreleased <c>NSString</c> (<c>+stringWithCharacters:length:</c>, so embedded NULs survive).</summary>
	internal static IntPtr NSString(string value)
	{
		var chars = Marshal.StringToHGlobalUni(value);
		try
		{
			return SendChars(Class("NSString"), Sel("stringWithCharacters:length:"), chars, (ulong)value.Length);
		}
		finally
		{
			Marshal.FreeHGlobal(chars);
		}
	}

	/// <summary>The managed text of an <c>NSString</c>; empty for nil.</summary>
	internal static string ToManaged(IntPtr nsString)
	{
		if (nsString == IntPtr.Zero)
			return string.Empty;
		return Marshal.PtrToStringUTF8(Msg(nsString, "UTF8String")) ?? string.Empty;
	}

	internal static IntPtr NSUrl(string uri) => Msg(Class("NSURL"), "URLWithString:", NSString(uri));

	internal static string UrlString(IntPtr nsUrl) =>
		nsUrl == IntPtr.Zero ? string.Empty : ToManaged(Msg(nsUrl, "absoluteString"));

	/// <summary>Registers a subclass of NSObject with <paramref name="protocols"/> and the given methods once.</summary>
	internal static IntPtr RegisterClass(string name, string[] protocols, (string Selector, string Types, Delegate Imp)[] methods,
		string superclass = "NSObject")
	{
		var cls = objc_allocateClassPair(Class(superclass), name, UIntPtr.Zero);
		if (cls == IntPtr.Zero)
			throw new InvalidOperationException("objc_allocateClassPair failed for " + name);
		foreach (var (selector, types, imp) in methods)
		{
			if (!class_addMethod(cls, Sel(selector), Marshal.GetFunctionPointerForDelegate(imp), types))
				throw new InvalidOperationException("class_addMethod failed for " + selector);
		}
		foreach (var protocol in protocols)
		{
			var p = objc_getProtocol(protocol);
			if (p != IntPtr.Zero)
				class_addProtocol(cls, p);
		}
		objc_registerClassPair(cls);
		return cls;
	}

	/// <summary>
	/// Allocates a global-flag block (<c>_NSConcreteGlobalBlock</c>, 64-bit layout of Block_private.h: isa, flags,
	/// reserved, invoke, descriptor) whose invoke function is <paramref name="invoke"/> and whose tail holds
	/// <paramref name="state"/>. A global block is never copied or freed by the runtime, so the engine frees it itself
	/// well after it was invoked (see <see cref="Retire"/>).
	/// </summary>
	internal static IntPtr CreateBlock(Delegate invoke, IntPtr state)
	{
		FreeSpent();
		if (s_globalBlockIsa == IntPtr.Zero)
		{
			var lib = dlopen(LibSystem, 0x2);
			s_globalBlockIsa = dlsym(lib, "_NSConcreteGlobalBlock");
			if (s_globalBlockIsa == IntPtr.Zero)
				throw new InvalidOperationException("_NSConcreteGlobalBlock was not found.");
			s_descriptor = Marshal.AllocHGlobal(16);
			Marshal.WriteInt64(s_descriptor, 0, 0);
			Marshal.WriteInt64(s_descriptor, 8, BlockSize);
		}
		var block = Marshal.AllocHGlobal(BlockSize);
		Marshal.WriteIntPtr(block, 0, s_globalBlockIsa);
		Marshal.WriteInt32(block, 8, BlockIsGlobal);
		Marshal.WriteInt32(block, 12, 0);
		Marshal.WriteIntPtr(block, InvokeOffset, Marshal.GetFunctionPointerForDelegate(invoke));
		Marshal.WriteIntPtr(block, 24, s_descriptor);
		Marshal.WriteIntPtr(block, StateOffset, state);
		return block;
	}

	internal static IntPtr BlockState(IntPtr block) => Marshal.ReadIntPtr(block, StateOffset);

	/// <summary>Marks a block as invoked; its memory is freed on a later block creation, a minute on.</summary>
	internal static void Retire(IntPtr block) => s_spent.Enqueue((block, Environment.TickCount64));

	static void FreeSpent()
	{
		while (s_spent.TryPeek(out var head) && Environment.TickCount64 - head.Tick > 60_000)
		{
			if (s_spent.TryDequeue(out var spent))
				Marshal.FreeHGlobal(spent.Block);
		}
	}

	/// <summary>Calls the invoke function of a block the runtime handed over (a decision or completion handler).</summary>
	internal static T InvokeOf<T>(IntPtr block) where T : Delegate =>
		Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(block, InvokeOffset));
}

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void BlockInvokeLongPtr(IntPtr block, long value, IntPtr pointer);
