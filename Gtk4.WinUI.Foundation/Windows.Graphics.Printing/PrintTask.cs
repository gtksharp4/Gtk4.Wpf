using System;
using Windows.Foundation;

namespace Windows.Graphics.Printing;

public delegate void PrintTaskSourceRequestedHandler(PrintTaskSourceRequestedArgs args);

public sealed class PrintTaskRequestedDeferral
{
	readonly Action _complete;

	internal PrintTaskRequestedDeferral(Action complete)
	{
		_complete = complete;
	}

	public void Complete() => _complete();
}

public sealed class PrintTaskSourceRequestedDeferral
{
	readonly Action _complete;

	internal PrintTaskSourceRequestedDeferral(Action complete)
	{
		_complete = complete;
	}

	public void Complete() => _complete();
}

/// <summary>The request for a print job: the app answers it by creating a <see cref="PrintTask"/>.</summary>
public sealed class PrintTaskRequest
{
	readonly Action _deferralCompleted;
	readonly PrintTaskOptions _options;

	internal PrintTaskRequest(PrintTaskOptions options, Action deferralCompleted)
	{
		_options = options;
		_deferralCompleted = deferralCompleted;
	}

	public DateTimeOffset Deadline { get; } = DateTimeOffset.Now.AddMinutes(1);

	internal PrintTask? Task { get; private set; }

	internal PrintTaskSourceRequestedHandler? SourceRequested { get; private set; }

	internal bool Deferred { get; private set; }

	/// <exception cref="InvalidOperationException">A task was already created.</exception>
	public PrintTask CreatePrintTask(string title, PrintTaskSourceRequestedHandler handler)
	{
		if (handler == null)
			throw new ArgumentNullException(nameof(handler));
		if (Task != null)
			throw new InvalidOperationException("The request already has a print task.");
		SourceRequested = handler;
		return Task = new PrintTask(title ?? string.Empty, _options);
	}

	public PrintTaskRequestedDeferral GetDeferral()
	{
		Deferred = true;
		return new PrintTaskRequestedDeferral(_deferralCompleted);
	}
}

public sealed class PrintTaskRequestedEventArgs
{
	internal PrintTaskRequestedEventArgs(PrintTaskRequest request)
	{
		Request = request;
	}

	public PrintTaskRequest Request { get; }
}

public sealed class PrintTaskSourceRequestedArgs
{
	readonly Action _deferralCompleted;

	internal PrintTaskSourceRequestedArgs(Action deferralCompleted)
	{
		_deferralCompleted = deferralCompleted;
	}

	public DateTimeOffset Deadline { get; } = DateTimeOffset.Now.AddMinutes(1);

	internal IPrintDocumentSource? Source { get; private set; }

	internal bool Deferred { get; private set; }

	public void SetSource(IPrintDocumentSource source) => Source = source ?? throw new ArgumentNullException(nameof(source));

	public PrintTaskSourceRequestedDeferral GetDeferral()
	{
		Deferred = true;
		return new PrintTaskSourceRequestedDeferral(_deferralCompleted);
	}
}

public sealed class PrintTaskCompletedEventArgs
{
	internal PrintTaskCompletedEventArgs(PrintTaskCompletion completion)
	{
		Completion = completion;
	}

	public PrintTaskCompletion Completion { get; }
}

public sealed class PrintTaskProgressingEventArgs
{
	internal PrintTaskProgressingEventArgs(uint documentPageCount)
	{
		DocumentPageCount = documentPageCount;
	}

	public uint DocumentPageCount { get; }
}

/// <summary>A print job. The layer raises <c>Submitting</c>, <c>Progressing</c> and <c>Completed</c>; <c>Previewing</c> never.</summary>
public sealed class PrintTask
{
	internal PrintTask(string title, PrintTaskOptions options)
	{
		Title = title;
		Options = options;
	}

	internal string Title { get; }

	public PrintTaskOptions Options { get; }

	/// <summary>Set by the print source handler through <c>PrintTaskSourceRequestedArgs.SetSource</c>.</summary>
	public IPrintDocumentSource? Source { get; internal set; }

	public bool IsPreviewEnabled { get; set; } = true;

	public bool IsPrinterTargetEnabled { get; set; } = true;

	public bool Is3DManufacturingTargetEnabled { get; set; }

	public event TypedEventHandler<PrintTask, PrintTaskCompletedEventArgs>? Completed;

	public event TypedEventHandler<PrintTask, object>? Previewing;

	public event TypedEventHandler<PrintTask, PrintTaskProgressingEventArgs>? Progressing;

	public event TypedEventHandler<PrintTask, object>? Submitting;

	internal void RaiseSubmitting() => Submitting?.Invoke(this, new object());

	internal void RaiseProgressing(uint pages) => Progressing?.Invoke(this, new PrintTaskProgressingEventArgs(pages));

	internal void RaiseCompleted(PrintTaskCompletion completion) =>
		Completed?.Invoke(this, new PrintTaskCompletedEventArgs(completion));

	internal void RaisePreviewing() => Previewing?.Invoke(this, new object());
}
