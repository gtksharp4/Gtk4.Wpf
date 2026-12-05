namespace Microsoft.Web.WebView2.Core;

public enum CoreWebView2WebErrorStatus
{
	Unknown = 0,
	CertificateCommonNameIsIncorrect = 1,
	CertificateExpired = 2,
	ClientCertificateContainsErrors = 3,
	CertificateRevoked = 4,
	CertificateIsInvalid = 5,
	ServerUnreachable = 6,
	Timeout = 7,
	ErrorHttpInvalidServerResponse = 8,
	ConnectionAborted = 9,
	ConnectionReset = 10,
	Disconnected = 11,
	CannotConnect = 12,
	HostNameNotResolved = 13,
	OperationCanceled = 14,
	RedirectFailed = 15,
	UnexpectedError = 16,
	ValidAuthenticationCredentialsRequired = 17,
	ValidProxyAuthenticationRequired = 18,
}

public enum CoreWebView2HostResourceAccessKind
{
	Deny = 0,
	Allow = 1,
	DenyCors = 2,
}

public enum CoreWebView2ProcessFailedKind
{
	BrowserProcessExited = 0,
	RenderProcessExited = 1,
	RenderProcessUnresponsive = 2,
	FrameRenderProcessExited = 3,
	UtilityProcessExited = 4,
	SandboxHelperProcessExited = 5,
	GpuProcessExited = 6,
	PpapiPluginProcessExited = 7,
	PpapiBrokerProcessExited = 8,
	UnknownProcessExited = 9,
}

public enum CoreWebView2ProcessFailedReason
{
	Unexpected = 0,
	Unresponsive = 1,
	Terminated = 2,
	Crashed = 3,
	LaunchFailed = 4,
	OutOfMemory = 5,
	ProfileDeleted = 6,
}
