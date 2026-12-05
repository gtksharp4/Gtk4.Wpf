using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Windows.Controls.Web.Engines;

// Hand-written COM declarations for the part of WebView2.h (SDK 1.0.3719.77) the engine uses. A vtable slot the
// engine never calls is declared as Unused* so the slots after it keep their position. Methods return HRESULTs
// through exceptions (the default marshalling); strings returned by the browser are freed by the marshaller.
// The CLR does not put the methods of a base ComImport interface into the vtable of a derived one (measured: a
// derived call reached the base's first slot), so no interface here derives from another: a later version of an
// interface (Settings2, ICoreWebView2_3, ...) repeats the slots of everything before it as padding (B1, B2, ...)
// and is reached by casting the object, which queries for its IID.

[ComImport, Guid("b96d755e-0319-4e92-a296-23436f46a1fc"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2Environment
{
	void CreateCoreWebView2Controller(IntPtr parentWindow, ICoreWebView2CreateCoreWebView2ControllerCompletedHandler handler);

	void UnusedCreateWebResourceResponse();

	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_BrowserVersionString();

	void UnusedAddNewBrowserVersionAvailable();

	void UnusedRemoveNewBrowserVersionAvailable();
}

// Environment: 5 slots, then Environment2 to Environment9 add 12 (1+2+1+2+1+1+3+1) before Environment10's own.
[ComImport, Guid("ee0eb9df-6f12-46ce-b53f-3f47b9c928e0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2Environment10
{
	void B1(); void B2(); void B3(); void B4(); void B5();
	void Unused01(); void Unused02(); void Unused03(); void Unused04(); void Unused05(); void Unused06();
	void Unused07(); void Unused08(); void Unused09(); void Unused10(); void Unused11(); void Unused12();

	ICoreWebView2ControllerOptions CreateCoreWebView2ControllerOptions();

	void CreateCoreWebView2ControllerWithOptions(
		IntPtr parentWindow, ICoreWebView2ControllerOptions options,
		ICoreWebView2CreateCoreWebView2ControllerCompletedHandler handler);

	void UnusedCreateCoreWebView2CompositionControllerWithOptions();
}

[ComImport, Guid("12aae616-8ccb-44ec-bcb3-eb1831881635"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2ControllerOptions
{
	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_ProfileName();

	void put_ProfileName([MarshalAs(UnmanagedType.LPWStr)] string value);

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsInPrivateModeEnabled();

	void put_IsInPrivateModeEnabled([MarshalAs(UnmanagedType.Bool)] bool value);
}

[StructLayout(LayoutKind.Sequential)]
struct NativeRect
{
	public int Left, Top, Right, Bottom;
}

[StructLayout(LayoutKind.Sequential)]
struct CoreWebView2Color
{
	public byte A, R, G, B;
}

[ComImport, Guid("4d00c0d1-9434-4eb6-8078-8697a560334f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2Controller
{
	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsVisible();

	void put_IsVisible([MarshalAs(UnmanagedType.Bool)] bool isVisible);

	NativeRect get_Bounds();

	void put_Bounds(NativeRect bounds);

	void Unused05(); void Unused06(); void Unused07(); void Unused08(); void Unused09();

	void MoveFocus(int reason);

	void Unused11(); void Unused12(); void Unused13(); void Unused14(); void Unused15(); void Unused16();
	void Unused17(); void Unused18();

	IntPtr get_ParentWindow();

	void put_ParentWindow(IntPtr parentWindow);

	void NotifyParentWindowPositionChanged();

	void Close();

	ICoreWebView2 get_CoreWebView2();
}

[ComImport, Guid("c979903e-d4ca-4228-92eb-47ee3fa96eab"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2Controller2
{
	void B1(); void B2(); void B3(); void B4(); void B5(); void B6();
	void B7(); void B8(); void B9(); void B10(); void B11(); void B12();
	void B13(); void B14(); void B15(); void B16(); void B17(); void B18();
	void B19(); void B20(); void B21(); void B22(); void B23();
	CoreWebView2Color get_DefaultBackgroundColor();

	void put_DefaultBackgroundColor(CoreWebView2Color value);
}

[ComImport, Guid("76eceacb-0462-4d94-ac83-423a6793775e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2
{
	ICoreWebView2Settings get_Settings();

	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_Source();

	void Navigate([MarshalAs(UnmanagedType.LPWStr)] string uri);

	void NavigateToString([MarshalAs(UnmanagedType.LPWStr)] string htmlContent);

	long add_NavigationStarting(ICoreWebView2NavigationStartingEventHandler handler);

	void remove_NavigationStarting(long token);

	long add_ContentLoading(ICoreWebView2ContentLoadingEventHandler handler);

	void remove_ContentLoading(long token);

	long add_SourceChanged(ICoreWebView2SourceChangedEventHandler handler);

	void remove_SourceChanged(long token);

	long add_HistoryChanged(ICoreWebView2HistoryChangedEventHandler handler);

	void remove_HistoryChanged(long token);

	long add_NavigationCompleted(ICoreWebView2NavigationCompletedEventHandler handler);

	void remove_NavigationCompleted(long token);

	void Unused15(); void Unused16(); void Unused17(); void Unused18(); void Unused19(); void Unused20();
	void Unused21(); void Unused22();

	long add_ProcessFailed(ICoreWebView2ProcessFailedEventHandler handler);

	void remove_ProcessFailed(long token);

	void AddScriptToExecuteOnDocumentCreated(
		[MarshalAs(UnmanagedType.LPWStr)] string javaScript,
		ICoreWebView2AddScriptToExecuteOnDocumentCreatedCompletedHandler handler);

	void RemoveScriptToExecuteOnDocumentCreated([MarshalAs(UnmanagedType.LPWStr)] string id);

	void ExecuteScript(
		[MarshalAs(UnmanagedType.LPWStr)] string javaScript, ICoreWebView2ExecuteScriptCompletedHandler handler);

	void UnusedCapturePreview();

	void Reload();

	void PostWebMessageAsJson([MarshalAs(UnmanagedType.LPWStr)] string webMessageAsJson);

	void PostWebMessageAsString([MarshalAs(UnmanagedType.LPWStr)] string webMessageAsString);

	long add_WebMessageReceived(ICoreWebView2WebMessageReceivedEventHandler handler);

	void remove_WebMessageReceived(long token);

	void UnusedCallDevToolsProtocolMethod();

	uint get_BrowserProcessId();

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_CanGoBack();

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_CanGoForward();

	void GoBack();

	void GoForward();

	void UnusedGetDevToolsProtocolEventReceiver();

	void Stop();

	void UnusedAddNewWindowRequested();

	void UnusedRemoveNewWindowRequested();

	long add_DocumentTitleChanged(ICoreWebView2DocumentTitleChangedEventHandler handler);

	void remove_DocumentTitleChanged(long token);

	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_DocumentTitle();

	void UnusedAddHostObjectToScript();

	void UnusedRemoveHostObjectFromScript();

	void UnusedOpenDevToolsWindow();

	void UnusedAddContainsFullScreenElementChanged();

	void UnusedRemoveContainsFullScreenElementChanged();

	void UnusedGetContainsFullScreenElement();

	void UnusedAddWebResourceRequested();

	void UnusedRemoveWebResourceRequested();

	void UnusedAddWebResourceRequestedFilter();

	void UnusedRemoveWebResourceRequestedFilter();

	void UnusedAddWindowCloseRequested();

	void UnusedRemoveWindowCloseRequested();
}

[ComImport, Guid("9E8F0CF8-E670-4B5E-B2BC-73E061E3184C"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2_2
{
	void B1(); void B2(); void B3(); void B4(); void B5(); void B6();
	void B7(); void B8(); void B9(); void B10(); void B11(); void B12();
	void B13(); void B14(); void B15(); void B16(); void B17(); void B18();
	void B19(); void B20(); void B21(); void B22(); void B23(); void B24();
	void B25(); void B26(); void B27(); void B28(); void B29(); void B30();
	void B31(); void B32(); void B33(); void B34(); void B35(); void B36();
	void B37(); void B38(); void B39(); void B40(); void B41(); void B42();
	void B43(); void B44(); void B45(); void B46(); void B47(); void B48();
	void B49(); void B50(); void B51(); void B52(); void B53(); void B54();
	void B55(); void B56(); void B57(); void B58();
	void UnusedAddWebResourceResponseReceived();

	void UnusedRemoveWebResourceResponseReceived();

	void UnusedNavigateWithWebResourceRequest();

	long add_DOMContentLoaded(ICoreWebView2DOMContentLoadedEventHandler handler);

	void remove_DOMContentLoaded(long token);

	void UnusedGetCookieManager();

	void UnusedGetEnvironment();
}

[ComImport, Guid("A0D6DF20-3B92-416D-AA0C-437A9C727857"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2_3
{
	void B1(); void B2(); void B3(); void B4(); void B5(); void B6();
	void B7(); void B8(); void B9(); void B10(); void B11(); void B12();
	void B13(); void B14(); void B15(); void B16(); void B17(); void B18();
	void B19(); void B20(); void B21(); void B22(); void B23(); void B24();
	void B25(); void B26(); void B27(); void B28(); void B29(); void B30();
	void B31(); void B32(); void B33(); void B34(); void B35(); void B36();
	void B37(); void B38(); void B39(); void B40(); void B41(); void B42();
	void B43(); void B44(); void B45(); void B46(); void B47(); void B48();
	void B49(); void B50(); void B51(); void B52(); void B53(); void B54();
	void B55(); void B56(); void B57(); void B58(); void B59(); void B60();
	void B61(); void B62(); void B63(); void B64(); void B65();
	void UnusedTrySuspend();

	void UnusedResume();

	void UnusedGetIsSuspended();

	void SetVirtualHostNameToFolderMapping(
		[MarshalAs(UnmanagedType.LPWStr)] string hostName, [MarshalAs(UnmanagedType.LPWStr)] string folderPath,
		int accessKind);

	void ClearVirtualHostNameToFolderMapping([MarshalAs(UnmanagedType.LPWStr)] string hostName);
}

[ComImport, Guid("e562e4f0-d7fa-43ac-8d71-c05150499f00"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2Settings
{
	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsScriptEnabled();

	void put_IsScriptEnabled([MarshalAs(UnmanagedType.Bool)] bool value);

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsWebMessageEnabled();

	void put_IsWebMessageEnabled([MarshalAs(UnmanagedType.Bool)] bool value);

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_AreDefaultScriptDialogsEnabled();

	void put_AreDefaultScriptDialogsEnabled([MarshalAs(UnmanagedType.Bool)] bool value);

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsStatusBarEnabled();

	void put_IsStatusBarEnabled([MarshalAs(UnmanagedType.Bool)] bool value);

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_AreDevToolsEnabled();

	void put_AreDevToolsEnabled([MarshalAs(UnmanagedType.Bool)] bool value);

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_AreDefaultContextMenusEnabled();

	void put_AreDefaultContextMenusEnabled([MarshalAs(UnmanagedType.Bool)] bool value);

	void UnusedGetAreHostObjectsAllowed();

	void UnusedPutAreHostObjectsAllowed();

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsZoomControlEnabled();

	void put_IsZoomControlEnabled([MarshalAs(UnmanagedType.Bool)] bool value);

	void UnusedGetIsBuiltInErrorPageEnabled();

	void UnusedPutIsBuiltInErrorPageEnabled();
}

[ComImport, Guid("ee9a0f68-f46c-4e32-ac23-ef8cac224d2a"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2Settings2
{
	void B1(); void B2(); void B3(); void B4(); void B5(); void B6();
	void B7(); void B8(); void B9(); void B10(); void B11(); void B12();
	void B13(); void B14(); void B15(); void B16(); void B17(); void B18();
	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_UserAgent();

	void put_UserAgent([MarshalAs(UnmanagedType.LPWStr)] string value);
}

[ComImport, Guid("5b495469-e119-438a-9b18-7604f25f2e49"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2NavigationStartingEventArgs
{
	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_Uri();

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsUserInitiated();

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsRedirected();

	void UnusedGetRequestHeaders();

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_Cancel();

	void put_Cancel([MarshalAs(UnmanagedType.Bool)] bool cancel);

	ulong get_NavigationId();
}

[ComImport, Guid("30d68b7d-20d9-4752-a9ca-ec8448fbb5c1"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2NavigationCompletedEventArgs
{
	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsSuccess();

	int get_WebErrorStatus();

	ulong get_NavigationId();
}

[ComImport, Guid("fdf8b738-ee1e-4db2-a329-8d7d7b74d792"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2NavigationCompletedEventArgs2
{
	void B1(); void B2(); void B3();
	int get_HttpStatusCode();
}

[ComImport, Guid("0f99a40c-e962-4207-9e92-e3d542eff849"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2WebMessageReceivedEventArgs
{
	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_Source();

	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_WebMessageAsJson();

	[return: MarshalAs(UnmanagedType.LPWStr)]
	string TryGetWebMessageAsString();
}

[ComImport, Guid("0c8a1275-9b6b-4901-87ad-70df25bafa6e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2ContentLoadingEventArgs
{
	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsErrorPage();

	ulong get_NavigationId();
}

[ComImport, Guid("16b1e21a-c503-44f2-84c9-70aba5031283"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2DOMContentLoadedEventArgs
{
	ulong get_NavigationId();
}

[ComImport, Guid("31e0e545-1dba-4266-8914-f63848a1f7d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2SourceChangedEventArgs
{
	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_IsNewDocument();
}

[ComImport, Guid("8155a9a4-1474-4a86-8cae-151b0fa6b8ca"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2ProcessFailedEventArgs
{
	int get_ProcessFailedKind();
}

[ComImport, Guid("4dab9422-46fa-4c3e-a5d2-41d2071d3680"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2ProcessFailedEventArgs2
{
	void B1();
	int get_Reason();

	int get_ExitCode();

	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_ProcessDescription();
}

// The completion and event handlers: implemented by managed classes, called by the browser on the creating thread.

[ComImport, Guid("4e8a3389-c9d8-4bd2-b6b5-124fee6cc14d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2CreateCoreWebView2EnvironmentCompletedHandler
{
	void Invoke(int errorCode, ICoreWebView2Environment? createdEnvironment);
}

[ComImport, Guid("6c4819f3-c9b7-4260-8127-c9f5bde7f68c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2CreateCoreWebView2ControllerCompletedHandler
{
	void Invoke(int errorCode, ICoreWebView2Controller? createdController);
}

[ComImport, Guid("49511172-cc67-4bca-9923-137112f4c4cc"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2ExecuteScriptCompletedHandler
{
	void Invoke(int errorCode, [MarshalAs(UnmanagedType.LPWStr)] string? resultObjectAsJson);
}

[ComImport, Guid("b99369f3-9b11-47b5-bc6f-8e7895fcea17"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2AddScriptToExecuteOnDocumentCreatedCompletedHandler
{
	void Invoke(int errorCode, [MarshalAs(UnmanagedType.LPWStr)] string? id);
}

[ComImport, Guid("9adbe429-f36d-432b-9ddc-f8881fbd76e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2NavigationStartingEventHandler
{
	void Invoke(ICoreWebView2 sender, ICoreWebView2NavigationStartingEventArgs args);
}

[ComImport, Guid("364471e7-f2be-4910-bdba-d72077d51c4b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2ContentLoadingEventHandler
{
	void Invoke(ICoreWebView2 sender, ICoreWebView2ContentLoadingEventArgs args);
}

[ComImport, Guid("3c067f9f-5388-4772-8b48-79f7ef1ab37c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2SourceChangedEventHandler
{
	void Invoke(ICoreWebView2 sender, ICoreWebView2SourceChangedEventArgs args);
}

[ComImport, Guid("c79a420c-efd9-4058-9295-3e8b4bcab645"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2HistoryChangedEventHandler
{
	void Invoke(ICoreWebView2 sender, [MarshalAs(UnmanagedType.IUnknown)] object? args);
}

[ComImport, Guid("d33a35bf-1c49-4f98-93ab-006e0533fe1c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2NavigationCompletedEventHandler
{
	void Invoke(ICoreWebView2 sender, ICoreWebView2NavigationCompletedEventArgs args);
}

[ComImport, Guid("79e0aea4-990b-42d9-aa1d-0fcc2e5bc7f1"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2ProcessFailedEventHandler
{
	void Invoke(ICoreWebView2 sender, ICoreWebView2ProcessFailedEventArgs args);
}

[ComImport, Guid("4bac7e9c-199e-49ed-87ed-249303acf019"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2DOMContentLoadedEventHandler
{
	void Invoke(ICoreWebView2 sender, ICoreWebView2DOMContentLoadedEventArgs args);
}

[ComImport, Guid("57213f19-00e6-49fa-8e07-898ea01ecbd2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2WebMessageReceivedEventHandler
{
	void Invoke(ICoreWebView2 sender, ICoreWebView2WebMessageReceivedEventArgs args);
}

[ComImport, Guid("f5f2b923-953e-4042-9f95-f3a118e1afd4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2DocumentTitleChangedEventHandler
{
	void Invoke(ICoreWebView2 sender, [MarshalAs(UnmanagedType.IUnknown)] object? args);
}

[ComImport, Guid("2fde08a8-1e9a-4766-8c05-95a9ceb9d1c5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SupportedOSPlatform("windows")]
interface ICoreWebView2EnvironmentOptions
{
	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_AdditionalBrowserArguments();

	void put_AdditionalBrowserArguments([MarshalAs(UnmanagedType.LPWStr)] string value);

	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_Language();

	void put_Language([MarshalAs(UnmanagedType.LPWStr)] string value);

	[return: MarshalAs(UnmanagedType.LPWStr)]
	string get_TargetCompatibleBrowserVersion();

	void put_TargetCompatibleBrowserVersion([MarshalAs(UnmanagedType.LPWStr)] string value);

	[return: MarshalAs(UnmanagedType.Bool)]
	bool get_AllowSingleSignOnUsingOSPrimaryAccount();

	void put_AllowSingleSignOnUsingOSPrimaryAccount([MarshalAs(UnmanagedType.Bool)] bool value);
}
