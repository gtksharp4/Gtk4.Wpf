namespace System.Threading.Tasks;

static class TaskMapping
{
	/// <summary>Maps a result; unlike <c>ContinueWith</c> it keeps the original exception and cancellation.</summary>
	public static async Task<TResult> ThenAsync<T, TResult>(this Task<T> task, Func<T, TResult> map) =>
		map(await task.ConfigureAwait(false));
}
