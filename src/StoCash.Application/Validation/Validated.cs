namespace StoCash.Application.Validation;

/// <summary>
/// The outcome of something the caller typed: either the value, or why the
/// input was refused. A refused input is expected, so it travels as a value
/// instead of an exception the endpoint has to catch.
/// </summary>
public sealed record Validated<T>
{
	private Validated(T? value, string? problem)
	{
		Value = value;
		Problem = problem;
	}

	public T? Value { get; }

	/// <summary>Why the input was refused, in words meant for the person who typed it.</summary>
	public string? Problem { get; }

	public bool IsValid => Problem is null;

	public static Validated<T> Valid(T value) => new(value, null);

	public static Validated<T> Invalid(string problem) => new(default, problem);
}

/// <summary>
/// The one place a domain guard's <see cref="ArgumentException"/> becomes a
/// refused input. The domain keeps throwing from its constructors — an invalid
/// aggregate must not exist — and the use case that takes the caller's words
/// turns that into a result here, once, instead of every endpoint catching it.
/// </summary>
public static class Validated
{
	public static async Task<Validated<T>> RunAsync<T>(Func<Task<T>> work)
	{
		try
		{
			return Validated<T>.Valid(await work());
		}
		catch (ArgumentException ex)
		{
			return Validated<T>.Invalid(ex.Message);
		}
	}

	/// <summary>The domain guard's words when it refused, null when the action went through.</summary>
	public static string? Check(Action work)
	{
		try
		{
			work();
			return null;
		}
		catch (ArgumentException ex)
		{
			return ex.Message;
		}
	}

	public static Validated<T> Run<T>(Func<T> work)
	{
		try
		{
			return Validated<T>.Valid(work());
		}
		catch (ArgumentException ex)
		{
			return Validated<T>.Invalid(ex.Message);
		}
	}
}
