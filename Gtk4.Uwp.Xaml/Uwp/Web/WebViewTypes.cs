using System;
using Windows.UI.Xaml.Navigation;

namespace Windows.Web
{
	/// <summary>The result of a web navigation: transport errors, then the HTTP status codes.</summary>
	public enum WebErrorStatus
	{
		Unknown = 0,
		CertificateCommonNameIsIncorrect = 1,
		CertificateExpired = 2,
		CertificateContainsErrors = 3,
		CertificateRevoked = 4,
		CertificateIsInvalid = 5,
		ServerUnreachable = 6,
		Timeout = 7,
		ErrorHttpInvalidServerResponse = 8,
		ConnectionAborted = 9,
		ConnectionReset = 10,
		Disconnected = 11,
		HttpToHttpsOnRedirection = 12,
		HttpsToHttpOnRedirection = 13,
		CannotConnect = 14,
		HostNameNotResolved = 15,
		OperationCanceled = 16,
		RedirectFailed = 17,
		UnexpectedStatusCode = 18,
		UnexpectedRedirection = 19,
		UnexpectedClientError = 20,
		UnexpectedServerError = 21,
		InsufficientRangeSupport = 22,
		MissingContentLengthSupport = 23,
		MultipleChoices = 300,
		MovedPermanently = 301,
		Found = 302,
		SeeOther = 303,
		NotModified = 304,
		UseProxy = 305,
		TemporaryRedirect = 307,
		BadRequest = 400,
		Unauthorized = 401,
		PaymentRequired = 402,
		Forbidden = 403,
		NotFound = 404,
		MethodNotAllowed = 405,
		NotAcceptable = 406,
		ProxyAuthenticationRequired = 407,
		RequestTimeout = 408,
		Conflict = 409,
		Gone = 410,
		LengthRequired = 411,
		PreconditionFailed = 412,
		RequestEntityTooLarge = 413,
		RequestUriTooLong = 414,
		UnsupportedMediaType = 415,
		RequestedRangeNotSatisfiable = 416,
		ExpectationFailed = 417,
		InternalServerError = 500,
		NotImplemented = 501,
		BadGateway = 502,
		ServiceUnavailable = 503,
		GatewayTimeout = 504,
		HttpVersionNotSupported = 505,
	}
}

namespace Windows.UI.Xaml.Controls
{
	public enum WebViewExecutionMode
	{
		SameThread = 0,
		SeparateThread = 1,
		SeparateProcess = 2,
	}

	public sealed class WebViewNavigationStartingEventArgs
	{
		internal WebViewNavigationStartingEventArgs(Uri? uri)
		{
			Uri = uri!;
		}

		/// <summary>Set to true to stop the navigation; no further event is raised for it.</summary>
		public bool Cancel { get; set; }

		public Uri Uri { get; }
	}

	public sealed class WebViewContentLoadingEventArgs
	{
		internal WebViewContentLoadingEventArgs(Uri? uri)
		{
			Uri = uri!;
		}

		public Uri Uri { get; }
	}

	public sealed class WebViewDOMContentLoadedEventArgs
	{
		internal WebViewDOMContentLoadedEventArgs(Uri? uri)
		{
			Uri = uri!;
		}

		public Uri Uri { get; }
	}

	public sealed class WebViewNavigationCompletedEventArgs
	{
		internal WebViewNavigationCompletedEventArgs(Uri? uri, bool isSuccess, global::Windows.Web.WebErrorStatus status)
		{
			Uri = uri!;
			IsSuccess = isSuccess;
			WebErrorStatus = status;
		}

		public bool IsSuccess { get; }

		public Uri Uri { get; }

		public global::Windows.Web.WebErrorStatus WebErrorStatus { get; }
	}

	public sealed class WebViewNavigationFailedEventArgs
	{
		internal WebViewNavigationFailedEventArgs(Uri? uri, global::Windows.Web.WebErrorStatus status)
		{
			Uri = uri!;
			WebErrorStatus = status;
		}

		public Uri Uri { get; }

		public global::Windows.Web.WebErrorStatus WebErrorStatus { get; }
	}

	/// <summary>A <c>window.external.notify(value)</c> call of the page.</summary>
	public sealed class NotifyEventArgs
	{
		internal NotifyEventArgs(Uri? callingUri, string value)
		{
			CallingUri = callingUri!;
			Value = value;
		}

		public Uri CallingUri { get; }

		public string Value { get; }
	}

	public delegate void NotifyEventHandler(object sender, NotifyEventArgs e);

	public delegate void WebViewNavigationFailedEventHandler(object sender, WebViewNavigationFailedEventArgs e);
}

namespace Windows.UI.Xaml.Navigation
{
	public delegate void LoadCompletedEventHandler(object sender, NavigationEventArgs e);
}
